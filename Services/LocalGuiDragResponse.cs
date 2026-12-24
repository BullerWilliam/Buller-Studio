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
