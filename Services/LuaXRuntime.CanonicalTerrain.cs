using System.Numerics;
using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private void InstallCanonicalTerrainApi(SceneNode terrain,Table instance)
    {
        instance.Set("FillRegion",DynValue.NewCallback((_,args)=>
        {
            int i=GetInstanceMethodArgumentIndex(terrain,args);
            if(args.Count!=i+3||!IsTypedValue(args[i],"Region3")||args[i+1].Type!=DataType.Number||args[i+1].Number!=4||
                !TryReadVector3(args[i].Table.Get("Size"),out var size)||!cframeComponents.TryGetValue(args[i].Table.Get("CFrame").Table,out var frame))
                throw new ScriptRuntimeException("FillRegion expects Region3, resolution 4 and material.");
            var material=CanonicalTerrainMaterial(args[i+2]);
            float[] position=frame[..3],dimensions=[size.X,size.Y,size.Z];
            if(!IsValidTerrainRegion(position,dimensions))throw new ScriptRuntimeException("Invalid local terrain region.");
            var minimum=new int[3];var maximum=new int[3];
            for(int axis=0;axis<3;axis++)
            {
                double low=((double)position[axis]-dimensions[axis]/2d)/TerrainCellSize;
                double high=((double)position[axis]+dimensions[axis]/2d)/TerrainCellSize;
                if(low!=Math.Truncate(low)||high!=Math.Truncate(high))throw new ScriptRuntimeException("FillRegion requires voxel-grid-aligned bounds.");
                minimum[axis]=(int)low;maximum[axis]=(int)high-1;
            }
            ApplyCanonicalTerrainVolume(terrain,minimum,maximum,material,null);
            return DynValue.Nil;
        }));
    }

    private static string CanonicalTerrainMaterial(DynValue value)
    {
        if(value.Type!=DataType.String||!SceneNodeTypes.IsTerrainMaterial(value.String))
            throw new ScriptRuntimeException("Expected a supported terrain material.");
        return value.String;
    }

    private DynValue FillCanonicalTerrainShape(SceneNode terrain,CallbackArguments args,int index,string shape)
    {
        bool cylinder=shape=="Cylinder";
        if(args.Count!=index+(cylinder?4:3)||!cframeComponents.TryGetValue(args[index].Table,out var frame)||!CFrameDirection.IsRigid(frame))
            throw new ScriptRuntimeException($"Fill{shape} expects a finite rigid CFrame, dimensions and material.");
        Vector3 size;
        if(cylinder)
        {
            if(args[index+1].Type!=DataType.Number||args[index+2].Type!=DataType.Number||
                !double.IsFinite(args[index+1].Number)||!double.IsFinite(args[index+2].Number))
                throw new ScriptRuntimeException("FillCylinder expects finite height and radius.");
            float diameter=(float)(args[index+2].Number*2);
            size=new(diameter,(float)args[index+1].Number,diameter);
        }
        else if(!TryReadVector3(args[index+1],out size))
            throw new ScriptRuntimeException($"Fill{shape} expects Vector3 dimensions.");
        string material=CanonicalTerrainMaterial(args[index+(cylinder?3:2)]);
        float[] position=frame[..3],dimensions=[size.X,size.Y,size.Z];
        if(!IsValidTerrainRegion(position,dimensions))throw new ScriptRuntimeException("Invalid local terrain dimensions or position.");
        var minimum=new int[3];var maximum=new int[3];var half=size/2;
        for(int axis=0;axis<3;axis++)
        {
            double extent=Math.Abs(frame[3+axis*3])*half.X+Math.Abs(frame[4+axis*3])*half.Y+Math.Abs(frame[5+axis*3])*half.Z;
            minimum[axis]=(int)Math.Ceiling((position[axis]-extent-.0001)/TerrainCellSize);
            maximum[axis]=(int)Math.Floor((position[axis]+extent+.0001)/TerrainCellSize);
        }
        bool Contains(Vector3 point)
        {
            if(!CFrameDirection.TryToObjectRigid(frame,point,true,out var local))return false;
            const float epsilon=.0001f;
            if(Math.Abs(local.X)>half.X+epsilon||Math.Abs(local.Y)>half.Y+epsilon||Math.Abs(local.Z)>half.Z+epsilon)return false;
            if(cylinder)
            {
                double x=(double)local.X/half.X,z=(double)local.Z/half.Z;
                return x*x+z*z<=1+epsilon;
            }
            if(shape=="Wedge")return local.Y/size.Y<=-local.X/size.X+epsilon;
            return true;
        }
        ApplyCanonicalTerrainVolume(terrain,minimum,maximum,material,Contains);
        return DynValue.Nil;
    }

    private void ApplyCanonicalTerrainVolume(SceneNode terrain,int[] min,int[] max,string material,Func<Vector3,bool>? contains)
    {
        if(terrainRegionPasting)throw new ScriptRuntimeException("A local terrain operation is already active.");
        if(Enumerable.Range(0,3).Any(axis=>max[axis]<min[axis]))return;
        if((long)(max[0]-min[0]+1)*(max[1]-min[1]+1)*(max[2]-min[2]+1)>MaxTerrainCells)
            throw new ScriptRuntimeException("The local terrain operation exceeds the cell limit.");
        var cells=TerrainRegionCells(terrain);
        var target=new Dictionary<(int X,int Y,int Z),string>();
        var removals=new List<SceneNode>();
        for(int x=min[0];x<=max[0];x++)
        for(int y=min[1];y<=max[1];y++)
        for(int z=min[2];z<=max[2];z++)
        {
            if(contains is not null&&!contains(new(x*TerrainCellSize,y*TerrainCellSize,z*TerrainCellSize)))continue;
            if(material!="Air")target[(x,y,z)]=material;
            else if(cells.TryGetValue((x,y,z),out var cell))removals.Add(cell);
        }
        terrainRegionPasting=true;
        try{ApplyLocalTerrainCells(terrain,cells,target,removals.ToArray());}
        finally{terrainRegionPasting=false;}
    }
}
