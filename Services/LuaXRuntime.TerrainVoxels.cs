using System.Numerics;
using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private readonly record struct LocalVoxelBounds(int X,int Y,int Z,int Width,int Height,int Depth)
    {
        public (int X,int Y,int Z) Coordinate(int x,int y,int z)=>(X+x,Y+y,Z+z);
        public Vector3 Size=>new(Width,Height,Depth);
    }

    private LocalVoxelBounds ReadLocalVoxelBounds(DynValue region,DynValue resolution)
    {
        if(!IsTypedValue(region,"Region3")||resolution.Type!=DataType.Number||resolution.Number!=4||
            !TryReadVector3(region.Table.Get("Size"),out var size)||region.Table.Get("CFrame").Type!=DataType.Table||
            !cframeComponents.TryGetValue(region.Table.Get("CFrame").Table,out var frame))
            throw new ScriptRuntimeException("Expected Region3 and terrain resolution 4.");
        float[] position=frame[..3],dimensions=[size.X,size.Y,size.Z];
        if(!IsValidTerrainRegion(position,dimensions))throw new ScriptRuntimeException("Invalid local voxel region.");
        var minimum=new int[3];var length=new int[3];
        for(int axis=0;axis<3;axis++)
        {
            double low=((double)position[axis]-dimensions[axis]/2d)/TerrainCellSize;
            double high=((double)position[axis]+dimensions[axis]/2d)/TerrainCellSize;
            if(low!=Math.Truncate(low)||high!=Math.Truncate(high))throw new ScriptRuntimeException("Voxel region must be grid-aligned.");
            minimum[axis]=(int)low;length[axis]=(int)(high-low);
        }
        if(length.Any(n=>n<=0)||(long)length[0]*length[1]*length[2]>MaxTerrainCells)
            throw new ScriptRuntimeException("The local voxel region exceeds the cell limit.");
        return new(minimum[0],minimum[1],minimum[2],length[0],length[1],length[2]);
    }

    private string LocalVoxelMaterialAt(Dictionary<(int X,int Y,int Z),SceneNode> cells,(int X,int Y,int Z) coordinate)
    {
        if(!cells.TryGetValue(coordinate,out var cell))return "Air";
        if(!SceneNodeTypes.IsTerrainMaterial(cell.Material))throw new ScriptRuntimeException("Invalid material in local terrain cell.");
        return cell.Material;
    }

    private DynValue MakeLocalVoxelArray(LocalVoxelBounds bounds,Func<int,int,int,DynValue> at)
    {
        var result=new Table(script);
        result.Set("Size",VectorValue(VectorArray(bounds.Size)));
        for(int x=0;x<bounds.Width;x++)
        {
            var column=new Table(script);result.Set(x+1,DynValue.NewTable(column));
            for(int y=0;y<bounds.Height;y++)
            {
                var row=new Table(script);column.Set(y+1,DynValue.NewTable(row));
                for(int z=0;z<bounds.Depth;z++)row.Set(z+1,at(x,y,z));
            }
        }
        return DynValue.NewTable(result);
    }

    private Table ReadLocalVoxelArrayLevel(DynValue value,int count,Vector3? size=null)
    {
        if(value.Type!=DataType.Table)throw new ScriptRuntimeException("Expected dense three-dimensional voxel arrays.");
        var table=value.Table;
        int found=0;
        foreach(var pair in table.Pairs)
        {
            if(size.HasValue&&pair.Key.Type==DataType.String&&pair.Key.String=="Size")
            {
                if(!TryReadVector3(pair.Value,out var given)||given!=size.Value)throw new ScriptRuntimeException("Voxel array Size does not match the region.");
                continue;
            }
            if(pair.Key.Type!=DataType.Number||pair.Key.Number<1||pair.Key.Number>count||pair.Key.Number!=Math.Truncate(pair.Key.Number)||++found>count)
                throw new ScriptRuntimeException("Voxel array dimensions do not match the region.");
        }
        if(found!=count)throw new ScriptRuntimeException("Voxel array dimensions do not match the region.");
        return table;
    }

    private void ApplyLocalVoxelWrite(SceneNode terrain,LocalVoxelBounds bounds,DynValue materials,DynValue occupancy)
    {
        var materialColumns=ReadLocalVoxelArrayLevel(materials,bounds.Width,bounds.Size);
        var occupancyColumns=ReadLocalVoxelArrayLevel(occupancy,bounds.Width,bounds.Size);
        var cells=TerrainRegionCells(terrain);
        var additions=new Dictionary<(int X,int Y,int Z),string>();var removals=new List<SceneNode>();
        for(int x=0;x<bounds.Width;x++)
        {
            var materialRows=ReadLocalVoxelArrayLevel(materialColumns.Get(x+1),bounds.Height);
            var occupancyRows=ReadLocalVoxelArrayLevel(occupancyColumns.Get(x+1),bounds.Height);
            for(int y=0;y<bounds.Height;y++)
            {
                var materialRow=ReadLocalVoxelArrayLevel(materialRows.Get(y+1),bounds.Depth);
                var occupancyRow=ReadLocalVoxelArrayLevel(occupancyRows.Get(y+1),bounds.Depth);
                for(int z=0;z<bounds.Depth;z++)
                {
                    var material=CanonicalTerrainMaterial(materialRow.Get(z+1));var amount=occupancyRow.Get(z+1);
                    if(amount.Type!=DataType.Number||amount.Number is not (0 or 1)||material=="Air"&&amount.Number!=0)
                        throw new ScriptRuntimeException("Local block terrain supports occupancy 0 or 1; Air requires 0.");
                    var coordinate=bounds.Coordinate(x,y,z);
                    if(amount.Number==1)additions[coordinate]=material;
                    else if(cells.TryGetValue(coordinate,out var cell))removals.Add(cell);
                }
            }
        }
        ApplyLocalTerrainCells(terrain,cells,additions,removals.ToArray());
    }

    private void ReplaceLocalVoxelMaterial(SceneNode terrain,LocalVoxelBounds bounds,string source,string target)
    {
        if(source==target)return;
        var cells=TerrainRegionCells(terrain);
        var additions=new Dictionary<(int X,int Y,int Z),string>();var removals=new List<SceneNode>();
        for(int x=0;x<bounds.Width;x++)for(int y=0;y<bounds.Height;y++)for(int z=0;z<bounds.Depth;z++)
        {
            var coordinate=bounds.Coordinate(x,y,z);
            if(LocalVoxelMaterialAt(cells,coordinate)!=source)continue;
            if(target!="Air")additions[coordinate]=target;
            else if(cells.TryGetValue(coordinate,out var cell))removals.Add(cell);
        }
        ApplyLocalTerrainCells(terrain,cells,additions,removals.ToArray());
    }

    private void InstallLocalTerrainVoxelApi(SceneNode terrain,Table instance)
    {
        instance.Set("ReadVoxels",DynValue.NewCallback((_,args)=>
        {
            int i=GetInstanceMethodArgumentIndex(terrain,args);
            if(!IsLiveInstance(terrain,instance)||args.Count!=i+2)throw new ScriptRuntimeException("ReadVoxels expects Region3 and resolution.");
            if(terrainRegionPasting)throw new ScriptRuntimeException("A local terrain operation is already active.");
            var bounds=ReadLocalVoxelBounds(args[i],args[i+1]);var cells=TerrainRegionCells(terrain);
            var materials=MakeLocalVoxelArray(bounds,(x,y,z)=>DynValue.NewString(LocalVoxelMaterialAt(cells,bounds.Coordinate(x,y,z))));
            var occupancy=MakeLocalVoxelArray(bounds,(x,y,z)=>DynValue.NewNumber(LocalVoxelMaterialAt(cells,bounds.Coordinate(x,y,z))=="Air"?0:1));
            return DynValue.NewTuple(materials,occupancy);
        }));
        instance.Set("WriteVoxels",DynValue.NewCallback((_,args)=>
        {
            int i=GetInstanceMethodArgumentIndex(terrain,args);
            if(!IsLiveInstance(terrain,instance)||args.Count!=i+4)throw new ScriptRuntimeException("WriteVoxels expects Region3, resolution, materials and occupancy.");
            if(terrainRegionPasting)throw new ScriptRuntimeException("A local terrain operation is already active.");
            var bounds=ReadLocalVoxelBounds(args[i],args[i+1]);
            terrainRegionPasting=true;
            try{ApplyLocalVoxelWrite(terrain,bounds,args[i+2],args[i+3]);}
            finally{terrainRegionPasting=false;}
            return DynValue.Nil;
        }));
        instance.Set("ReplaceMaterial",DynValue.NewCallback((_,args)=>
        {
            int i=GetInstanceMethodArgumentIndex(terrain,args);
            if(!IsLiveInstance(terrain,instance)||args.Count!=i+4)throw new ScriptRuntimeException("ReplaceMaterial expects Region3, resolution and two materials.");
            if(terrainRegionPasting)throw new ScriptRuntimeException("A local terrain operation is already active.");
            var bounds=ReadLocalVoxelBounds(args[i],args[i+1]);
            string source=CanonicalTerrainMaterial(args[i+2]),target=CanonicalTerrainMaterial(args[i+3]);
            terrainRegionPasting=true;
            try{ReplaceLocalVoxelMaterial(terrain,bounds,source,target);}
            finally{terrainRegionPasting=false;}
            return DynValue.Nil;
        }));
    }
}
