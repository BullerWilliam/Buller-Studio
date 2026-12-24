using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private bool changingTerrainAppearance;
    private static bool IsLocalTerrainAppearanceProperty(SceneNode node,string name)=>node.Type=="Terrain"&&name.ToLowerInvariant() is "watercolor" or "watertransparency";
    private DynValue GetLocalTerrainAppearanceProperty(SceneNode node,string name)
    {
        if(name.Equals("WaterTransparency",StringComparison.OrdinalIgnoreCase))return DynValue.NewNumber(LocalTerrainAppearanceData.TransparencyFor(node));
        var color=LocalTerrainAppearanceData.MaterialColor(node,"Water");return CreateColor(color[0],color[1],color[2]);
    }
    private DynValue SetLocalTerrainAppearanceProperty(SceneNode node,string name,DynValue value)
    {
        if(changingTerrainAppearance||terrainRegionPasting)throw new ScriptRuntimeException("A local terrain operation is active.");
        var data=node.LocalTerrainAppearance??new();
        string property;
        if(name.Equals("WaterTransparency",StringComparison.OrdinalIgnoreCase))
        {
            if(value.Type!=DataType.Number||!double.IsFinite(value.Number))throw new ScriptRuntimeException("WaterTransparency requires a finite number.");
            float next=(float)Math.Clamp(value.Number,0,1);
            if(data.WaterTransparency==next)return DynValue.Nil;
            data.WaterTransparency=next;property="WaterTransparency";
        }
        else
        {
            if(!TryReadContrastColor(value,out var color))throw new ScriptRuntimeException("WaterColor requires a finite Color3.");
            if(data.WaterColor.SequenceEqual(color))return DynValue.Nil;
            data.WaterColor=color;property="WaterColor";
        }
        node.LocalTerrainAppearance=data;
        changingTerrainAppearance=true;
        try
        {
            RecolorLocalTerrain(node,"Water");
            NotifyPropertyChanged(node,property,GetLocalTerrainAppearanceProperty(node,property));
        }
        finally{changingTerrainAppearance=false;}
        return DynValue.Nil;
    }
    private void InstallLocalTerrainAppearance(SceneNode terrain,Table instance)
    {
        terrain.LocalTerrainAppearance?.Normalize();
        instance.Set("GetMaterialColor",DynValue.NewCallback((_,args)=>
        {
            int i=GetInstanceMethodArgumentIndex(terrain,args);
            if(args.Count!=i+1||args[i].Type!=DataType.String||!LocalTerrainAppearanceData.IsTintMaterial(args[i].String))
                throw new ScriptRuntimeException("GetMaterialColor expects a solid terrain material.");
            var c=LocalTerrainAppearanceData.MaterialColor(terrain,args[i].String);
            return CreateColor(c[0],c[1],c[2]);
        }));
        instance.Set("SetMaterialColor",DynValue.NewCallback((_,args)=>
        {
            int i=GetInstanceMethodArgumentIndex(terrain,args);
            if(args.Count!=i+2||args[i].Type!=DataType.String||!LocalTerrainAppearanceData.IsTintMaterial(args[i].String)||!TryReadContrastColor(args[i+1],out var color))
                throw new ScriptRuntimeException("SetMaterialColor expects a solid terrain material and finite Color3.");
            if(changingTerrainAppearance||terrainRegionPasting)throw new ScriptRuntimeException("A local terrain operation is active.");
            if(LocalTerrainAppearanceData.MaterialColor(terrain,args[i].String).SequenceEqual(color))return DynValue.Nil;
            (terrain.LocalTerrainAppearance??=new()).MaterialColors[args[i].String]=color;
            changingTerrainAppearance=true;
            try{RecolorLocalTerrain(terrain,args[i].String);}
            finally{changingTerrainAppearance=false;}
            return DynValue.Nil;
        }));
    }
    private void PublishTerrainCellAppearance(SceneNode cell)
    {
        if(!instances.TryGetValue(cell.Id,out var table))return;
        table.Set("Material",DynValue.NewString(cell.Material));table.Set("Color",ColorValue(cell.Color));
        table.Set("Transparency",DynValue.NewNumber(cell.Transparency));
        table.Set("CanCollide",DynValue.NewBoolean(cell.CanCollide));table.Set("CanTouch",DynValue.NewBoolean(cell.CanTouch));
    }
    private void RecolorLocalTerrain(SceneNode terrain,string material)
    {
        var changed=new List<(SceneNode Node,bool Color,bool Transparency)>();
        foreach(var cell in terrain.Children.Where(n=>LocalTerrainRegionData.TryCell(n,out _)&&n.Material==material).ToArray())
        {
            var priorColor=cell.Color;var priorTransparency=cell.Transparency;
            LocalTerrainAppearanceData.ApplyCellMaterial(terrain,cell,material);PublishTerrainCellAppearance(cell);
            bool color=cell.Color!=priorColor,transparency=cell.Transparency!=priorTransparency;
            if(color||transparency)changed.Add((cell,color,transparency));
        }
        if(changed.Count>0)propertyChanged?.Invoke(terrain,"LocalTerrainAppearance",DynValue.Nil);
        foreach(var entry in changed)
        {
            if(entry.Color&&instances.ContainsKey(entry.Node.Id))
            {FirePropertyChangedSignal(entry.Node,"Color");FireValueChanged(entry.Node,DynValue.NewString("Color"));}
            if(entry.Transparency&&instances.ContainsKey(entry.Node.Id))
            {FirePropertyChangedSignal(entry.Node,"Transparency");FireValueChanged(entry.Node,DynValue.NewString("Transparency"));}
        }
    }
}
