using BullerStudio.Models;

namespace BullerStudio.Services;

public static class LocalGuiDragResponse
{
    public sealed record Translation(float[] Scale,float[] Offset,double PixelX,double PixelY,bool MovesParent);
    public static bool ValidStyle(string style)=>style is "Offset" or "Scale" or "CustomOffset" or "CustomScale";
    public static bool MovesParent(string style)=>style is "Offset" or "Scale";
    public static bool ValidTranslation(float[]? value)=>value is {Length:2}&&value.All(float.IsFinite);

    public static Translation Translate(string style,float[] startScale,float[] startOffset,double x,double y,double width,double height)
    {
        if(!ValidStyle(style)||!ValidTranslation(startScale)||!ValidTranslation(startOffset)||!double.IsFinite(x)||!double.IsFinite(y))
            return new(ValidTranslation(startScale)?startScale.ToArray():[0,0],ValidTranslation(startOffset)?startOffset.ToArray():[0,0],0,0,false);
        var scale=startScale.ToArray();
        var offset=startOffset.ToArray();
        if(style is "Scale" or "CustomScale")
        {
            if(double.IsFinite(width)&&width>0)scale[0]=(float)(scale[0]+x/width);else x=0;
            if(double.IsFinite(height)&&height>0)scale[1]=(float)(scale[1]+y/height);else y=0;
        }
        else
        {
            offset[0]=(float)(offset[0]+x);
            offset[1]=(float)(offset[1]+y);
        }
        if(!ValidTranslation(scale)||!ValidTranslation(offset))return new(startScale.ToArray(),startOffset.ToArray(),0,0,false);
        var move=MovesParent(style);
        return new(scale,offset,move?x:0,move?y:0,move);
    }

    public static Translation TranslateBounded(SceneNode detector,float[] startScale,float[] startOffset,double x,double y,double width,double height)
    {
        var response=Translate(detector.GuiDragResponseStyle,startScale,startOffset,x,y,width,height);
        if(!ValidTranslation(startScale)||!ValidTranslation(startOffset)||!ValidStyle(detector.GuiDragResponseStyle)||!double.IsFinite(x)||!double.IsFinite(y))return response;
        var scaled=detector.GuiDragResponseStyle is "Scale" or "CustomScale";
        var min=scaled?detector.GuiDragMinScale:detector.GuiDragMinOffset;
        var max=scaled?detector.GuiDragMaxScale:detector.GuiDragMaxOffset;
        if(!ValidTranslation(min)||!ValidTranslation(max)||min[0]>=max[0]||min[1]>=max[1])return response;
        var start=scaled?startScale:startOffset;
        var proposal=scaled?response.Scale:response.Offset;
        var next=new float[2];
        for(int i=0;i<2;i++)next[i]=Math.Clamp(proposal[i],Math.Min(start[i],min[i]),Math.Max(start[i],max[i]));
        if(detector.GuiDragStyle=="TranslateLine")
        {
            var fraction=1d;
            for(int i=0;i<2;i++)
            {
                var delta=(double)proposal[i]-start[i];
                if(delta!=0)fraction=Math.Min(fraction,Math.Clamp(((double)next[i]-start[i])/delta,0,1));
            }
            for(int i=0;i<2;i++)next[i]=Math.Clamp((float)(start[i]+((double)proposal[i]-start[i])*fraction),Math.Min(start[i],min[i]),Math.Max(start[i],max[i]));
        }
        var moves=response.MovesParent;
        var px=moves?((double)next[0]-start[0])*(scaled?(double.IsFinite(width)&&width>0?width:0):1):0;
        var py=moves?((double)next[1]-start[1])*(scaled?(double.IsFinite(height)&&height>0?height:0):1):0;
        if(!double.IsFinite(px)||!double.IsFinite(py))return new(startScale.ToArray(),startOffset.ToArray(),0,0,false);
        return new(scaled?next:response.Scale,scaled?response.Offset:next,px,py,moves);
    }

    public static bool TryMoveParent(SceneNode parent,float[] initialScale,float[] initialOffset,float[] oldScale,float[] oldOffset,float[] nextScale,float[] nextOffset)
    {
        if(!ValidTranslation(initialScale)||initialOffset is not {Length:>=2}||!initialOffset.Take(2).All(float.IsFinite)
            ||!ValidTranslation(oldScale)||!ValidTranslation(oldOffset)||!ValidTranslation(nextScale)||!ValidTranslation(nextOffset)
            ||parent.Position is not {Length:>=3})return false;
        var scale=new[]{(float)((double)initialScale[0]+nextScale[0]-oldScale[0]),(float)((double)initialScale[1]+nextScale[1]-oldScale[1])};
        var offset=new[]{(float)((double)initialOffset[0]+nextOffset[0]-oldOffset[0]),(float)((double)initialOffset[1]+nextOffset[1]-oldOffset[1])};
        if(!ValidTranslation(scale)||!ValidTranslation(offset))return false;
        parent.PositionScale=scale;
        parent.Position=[offset[0],offset[1],parent.Position[2]];
        return true;
    }
}
