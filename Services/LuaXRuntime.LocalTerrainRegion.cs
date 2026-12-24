using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private bool terrainRegionPasting;
    private static bool IsLocalTerrainRegionProperty(SceneNode node,string name)=>node.Type=="TerrainRegion"
        &&(name.Equals("SizeInCells",StringComparison.OrdinalIgnoreCase)||name.Equals("IsSmooth",StringComparison.OrdinalIgnoreCase));
    private DynValue GetLocalTerrainRegionProperty(SceneNode node,string name)
    {
        if(name.Equals("IsSmooth",StringComparison.OrdinalIgnoreCase))return DynValue.False;
        var data=node.LocalTerrainRegion??new();
        return VectorValue([data.X,data.Y,data.Z]);
    }
    private void InstallLocalTerrainRegionInstance(SceneNode node,Table instance)
    {
        if(node.LocalTerrainRegion is {Valid:false})node.LocalTerrainRegion=null;
    }
    private bool CanAllocateLocalTerrainSnapshot(long volume)=>volume>=0&&KnownNodes().Where(n=>n.Type=="TerrainRegion").Sum(n=>n.LocalTerrainRegion?.Volume??0)+volume<=LocalTerrainRegionData.MaxSnapshotVolume;
    private static Dictionary<(int X,int Y,int Z),SceneNode> TerrainRegionCells(SceneNode terrain,bool strict=true)
    {
        var result=new Dictionary<(int,int,int),SceneNode>();
        foreach(var cell in terrain.Children)
            if(LocalTerrainRegionData.TryCell(cell,out var coordinate)&&!result.TryAdd(coordinate,cell)&&strict)throw new ScriptRuntimeException("Duplicate local terrain cell coordinates.");
        return result;
    }
    private void InstallLocalTerrainRegionApi(SceneNode terrain,Table instance)
    {
        instance.Set("CountCells",DynValue.NewCallback((_,args)=>
        {
            int i=GetInstanceMethodArgumentIndex(terrain,args);
            if(args.Count!=i)throw new ScriptRuntimeException("CountCells takes no arguments.");
            return DynValue.NewNumber(TerrainRegionCells(terrain,false).Values.Count(c=>c.Material!="Air"&&SceneNodeTypes.IsTerrainMaterial(c.Material)));
        }));
        instance.Set("CopyRegion",DynValue.NewCallback((_,args)=>
        {
            int i=GetInstanceMethodArgumentIndex(terrain,args);
            if(args.Count!=i+1||args[i].Type!=DataType.Table||!int16Regions.TryGetValue(args[i].Table,out var region))
                throw new ScriptRuntimeException("CopyRegion expects Region3int16.");
            if(terrainRegionPasting)throw new ScriptRuntimeException("A local terrain paste is active.");
            var min=region.Min;var max=region.Max;
            var data=new LocalTerrainRegionData{X=max.X-min.X,Y=max.Y-min.Y,Z=max.Z-min.Z};
            if(data.Volume<=0||!data.Valid||!CanAllocateLocalTerrainSnapshot(data.Volume))throw new ScriptRuntimeException("Invalid or oversized local terrain snapshot.");
            foreach(var (position,cell) in TerrainRegionCells(terrain))
            {
                int x=position.X-min.X,y=position.Y-min.Y,z=position.Z-min.Z;
                if(data.Contains(x,y,z)&&cell.Material!="Air"&&SceneNodeTypes.IsTerrainMaterial(cell.Material))
                    data.Materials[data.Index(x,y,z)]=cell.Material;
            }
            var snapshot=new SceneNode{Type="TerrainRegion",Name="TerrainRegion",LocalTerrainRegion=data};
            createdNodes[snapshot.Id]=snapshot;var table=CreateInstance(snapshot);instances[snapshot.Id]=table;
            return DynValue.NewTable(table);
        }));
        instance.Set("PasteRegion",DynValue.NewCallback((_,args)=>
        {
            int i=GetInstanceMethodArgumentIndex(terrain,args);
            if(args.Count!=i+3||ReadLiveInstance(args[i]) is not {Type:"TerrainRegion",LocalTerrainRegion:{Valid:true} data}||
                !TryGetInt16Vector(args[i+1],3,out var corner)||args[i+2].Type!=DataType.Boolean||
                data.Volume<=0||corner.X+data.X-1>short.MaxValue||corner.Y+data.Y-1>short.MaxValue||corner.Z+data.Z-1>short.MaxValue)
                throw new ScriptRuntimeException("PasteRegion expects a live bounded TerrainRegion, Vector3int16 corner and boolean pasteEmptyCells.");
            if(terrainRegionPasting)throw new ScriptRuntimeException("A local terrain paste is already active.");
            terrainRegionPasting=true;
            try{PasteLocalTerrainRegion(terrain,data,corner,args[i+2].Boolean);}
            finally{terrainRegionPasting=false;}
            return DynValue.Nil;
        }));
    }
    private void PasteLocalTerrainRegion(SceneNode terrain,LocalTerrainRegionData data,Int16VectorData corner,bool pasteEmpty)
    {
        var cells=TerrainRegionCells(terrain);
        var target=new Dictionary<(int X,int Y,int Z),string>();
        foreach(var (index,material) in data.Materials)
        {
            var (x,y,z)=data.Coordinates(index);
            target[(x+corner.X,y+corner.Y,z+corner.Z)]=material;
        }
        var removals=pasteEmpty?cells.Where(pair=>data.Contains(pair.Key.X-corner.X,pair.Key.Y-corner.Y,pair.Key.Z-corner.Z)&&!target.ContainsKey(pair.Key)).Select(pair=>pair.Value).ToArray():[];
        ApplyLocalTerrainCells(terrain,cells,target,removals);
    }
    private void ApplyLocalTerrainCells(SceneNode terrain,Dictionary<(int X,int Y,int Z),SceneNode> cells,
        Dictionary<(int X,int Y,int Z),string> target,SceneNode[] removals)
    {
        int additions=target.Keys.Count(k=>!cells.ContainsKey(k));
        if(cells.Count-removals.Length+additions>MaxTerrainCells)throw new ScriptRuntimeException("The local terrain cell limit would be exceeded.");
        foreach(var removed in removals)DestroyInstance(removed,notifyParentChange:false,refreshParent:false);
        SceneNode? lastChange=null;
        foreach(var (position,material) in target)
        {
            if(!cells.TryGetValue(position,out var cell))
            {
                cell=new SceneNode{Type="Part",Name=LocalTerrainRegionData.CellName(position.X,position.Y,position.Z),
                    Position=[position.X*TerrainCellSize,position.Y*TerrainCellSize,position.Z*TerrainCellSize],
                    Size=[TerrainCellSize,TerrainCellSize,TerrainCellSize], Anchored=true,CanCollide=true,IsExplorerVisible=false,
                    Material=material,Color=SceneNodeTypes.TerrainColor(material)};
                terrain.Children.Add(cell);createdNodes[cell.Id]=cell;instances[cell.Id]=CreateInstance(cell);
                instances[cell.Id].Set("Parent",DynValue.NewTable(instances[terrain.Id]));
            }
            else
            {
                if(cell.Material==material&&cell.Color==SceneNodeTypes.TerrainColor(material))continue;
                cell.Material=material;cell.Color=SceneNodeTypes.TerrainColor(material);
                if(instances.TryGetValue(cell.Id,out var table))
                {table.Set("Material",DynValue.NewString(material));table.Set("Color",ColorValue(cell.Color));}
            }
            lastChange=cell;
        }
        if(lastChange is null&&removals.Length==0)return;
        RefreshParentChildren(terrain);
        if(lastChange is not null)NotifyPropertyChanged(lastChange,"Parent",DynValue.NewTable(instances[terrain.Id]));
        else NotifyPropertyChanged(removals[0],"Parent",DynValue.Nil);
    }
}
