using System.Numerics;
using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private DynValue[] ReadLocalCameraQueryArray(DynValue value)
    {
        if(value.Type!=DataType.Table||runtimeTypeTags.TryGetValue(value.Table,out _))
            throw new ScriptRuntimeException("Camera occlusion expects plain dense arrays.");
        var pairs=value.Table.Pairs.Take(257).ToArray();
        if(pairs.Length>256||pairs.Any(p=>p.Key.Type!=DataType.Number||!double.IsFinite(p.Key.Number)||
            p.Key.Number<1||p.Key.Number>pairs.Length||Math.Truncate(p.Key.Number)!=p.Key.Number))
            throw new ScriptRuntimeException("Camera occlusion expects dense arrays of at most 256 entries.");
        var result=new DynValue[pairs.Length];
        foreach(var pair in pairs)result[(int)pair.Key.Number-1]=pair.Value;
        return result;
    }

    private void RegisterLocalCameraObscuring(SceneNode node,Table instance)
    {
        instance.Set("GetPartsObscuringTarget",DynValue.NewCallback((_,args)=>
        {
            var index=SearchArgumentIndex(instance,args);
            if(args.Count!=index+2||!IsLiveInstance(node,instance)||
                !ReferenceEquals(node,project.Workspace.Children.FirstOrDefault(child=>child.Type=="Camera")))
                throw new ScriptRuntimeException("GetPartsObscuringTarget requires the current local Camera and two arrays.");
            var values=ReadLocalCameraQueryArray(args[index]);var points=new Vector3[values.Length];
            for(int i=0;i<values.Length;i++)
                if(!TryReadVector3(values[i],out points[i]))throw new ScriptRuntimeException("Expected finite Vector3 cast points.");
            var ignoredRoots=ReadLocalCameraQueryArray(args[index+1]).Select(value=>ReadLiveInstance(value)
                ??throw new ScriptRuntimeException("Expected live ignored Instances.")).ToArray();
            SynchronizeInstances();
            if(!IsLiveInstance(node,instance)||!ReferenceEquals(node,project.Workspace.Children.FirstOrDefault(child=>child.Type=="Camera"))||
                localRenderedCameraPose?.Invoke(node) is not {} pose||!IsFinite(pose.Position))
                throw new ScriptRuntimeException("Camera occlusion requires a valid rendered origin.");
            var directions=new List<Vector3>(points.Length);
            foreach(var point in points)
            {
                var direction=point-pose.Position;var length=direction.Length();
                if(!float.IsFinite(length))throw new ScriptRuntimeException("Camera occlusion segment exceeds the local geometry range.");
                if(length>0)directions.Add(direction);
            }
            var result=new Table(script);
            if(directions.Count==0)return DynValue.NewTable(result);
            var ignored=new HashSet<string>(StringComparer.Ordinal);var stack=new Stack<SceneNode>(ignoredRoots);
            while(stack.TryPop(out var item))
                if(ignored.Add(item.Id))foreach(var child in item.Children)stack.Push(child);
            var candidates=GetWorldRootParts(project.Workspace).Where(part=>part.CanQuery&&part.Transparency<1&&!ignored.Contains(part.Id)).ToArray();
            if((long)candidates.Length*directions.Count>1000000)
                throw new ScriptRuntimeException("Camera occlusion exceeds the local geometry query budget.");
            int next=1;var returned=new HashSet<string>(StringComparer.Ordinal);
            foreach(var part in candidates)
            {
                if(!instances.TryGetValue(part.Id,out var partInstance)||!IsLiveInstance(part,partInstance)||!returned.Add(part.Id))continue;
                if(CollisionGeometry.ClosestPointOnSurface(part,pose.Position)==pose.Position||
                    directions.Any(direction=>CollisionGeometry.Raycast(part,pose.Position,direction) is { } hit&&float.IsFinite(hit.Distance)))
                    result.Set(next++,DynValue.NewTable(partInstance));
            }
            return DynValue.NewTable(result);
        }));
    }
}
