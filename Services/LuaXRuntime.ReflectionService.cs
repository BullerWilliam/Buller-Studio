using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private void CaptureLocalReflectionCatalog(Table game,Dictionary<string,bool> catalog)
    {
        foreach(var name in CreatableClasses) catalog[name]=true;
        foreach(var pair in game.Pairs)
        {
            if(pair.Value.Type!=DataType.Table) continue;
            var type=pair.Value.Table.Get("ClassName");
            if(type.Type==DataType.String)
                catalog[type.String]=ReadLiveInstance(pair.Value) is not null;
        }
        foreach(var name in new[]{"DataModel","Player","PlayerGui","PlayerScripts","Backpack","AnimationTrack"})
            catalog.TryAdd(name,false);
        catalog.TryAdd("Terrain",true);
        void RuntimeClasses(string service,params string[] classes)
        {
            if(!catalog.ContainsKey(service)) return;
            foreach(var name in classes) catalog.TryAdd(name,false);
        }
        RuntimeClasses("TweenService","Tween");
        RuntimeClasses("PathfindingService","Path");
        RuntimeClasses("AssetService","EditableImage","EditableMesh");
        RuntimeClasses("UserInputService","InputObject");
        RuntimeClasses("LocalizationService","Translator");
        RuntimeClasses("MemoryStoreService","MemoryStoreQueue","MemoryStoreHashMap","MemoryStoreHashMapPages");
        RuntimeClasses("TestService","TestCase","TestSuite","TestExecutionContext","TestRunResult","TestResult","TestFailure");
        RuntimeClasses("DataStoreService","DataStore","DataStoreKeyInfo");
        foreach(var name in catalog.Keys.ToArray())
        {
            var seen=new HashSet<string>(StringComparer.Ordinal);
            for(var parent=LocalReflectionHierarchy.ParentOf(name);parent is not null && seen.Add(parent);parent=LocalReflectionHierarchy.ParentOf(parent))
                catalog.TryAdd(parent,false);
        }
    }

    private Table CreateLocalReflectionService(Dictionary<string,bool> catalog)
    {
        var service=new Table(script);
        runtimeTypeTags.Add(service,new LuaXTypeTag("ReflectionService"));
        service.Set("Name",DynValue.NewString("ReflectionService"));
        service.Set("ClassName",DynValue.NewString("ReflectionService"));
        service.Set("IsA",DynValue.NewCallback((_,args)=>
        {
            var i=GetServiceMethodArgumentIndex(service,args);
            return DynValue.NewBoolean(args.Count==i+1 && args[i].Type==DataType.String
                && args[i].String is "Object" or "Instance" or "ReflectionService");
        }));
        service.Set("GetClass",DynValue.NewCallback((_,args)=>
        {
            var i=GetServiceMethodArgumentIndex(service,args);
            if(args.Count<i+1 || args.Count>i+2 || args[i].Type!=DataType.String)
                throw new ScriptRuntimeException("GetClass expects a class name and optional class filter.");
            var name=args[i].String;
            var (isA,excludeDisplay)=ReadLocalReflectionFilter(args.Count>i+1?args[i+1]:DynValue.Nil);
            return catalog.ContainsKey(name) && (isA is null || LocalReflectionHierarchy.IsA(name,isA))
                ? MakeLocalReflectedClass(name,catalog,excludeDisplay):DynValue.Nil;
        }));
        service.Set("GetClasses",DynValue.NewCallback((_,args)=>
        {
            var i=GetServiceMethodArgumentIndex(service,args);
            if(args.Count>i+1) throw new ScriptRuntimeException("GetClasses expects an optional class filter.");
            var (isA,excludeDisplay)=ReadLocalReflectionFilter(args.Count>i?args[i]:DynValue.Nil);
            var results=new Table(script);
            var index=1;
            foreach(var name in catalog.Keys.OrderBy(name=>name,StringComparer.Ordinal))
                if(isA is null || LocalReflectionHierarchy.IsA(name,isA))
                    results.Set(index++,MakeLocalReflectedClass(name,catalog,excludeDisplay));
            results.ReadOnly=true;
            return DynValue.NewTable(results);
        }));
        service.ReadOnly=true;
        return service;
    }

    private (string? IsA,bool ExcludeDisplay) ReadLocalReflectionFilter(DynValue value)
    {
        string? isA=null;
        var excludeDisplay=false;
        if(value.IsNil()) return(isA,excludeDisplay);
        if(value.Type!=DataType.Table || runtimeTypeTags.TryGetValue(value.Table,out _))
            throw new ScriptRuntimeException("Reflection class filter must be a dictionary.");
        foreach(var pair in value.Table.Pairs)
        {
            if(pair.Key.Type!=DataType.String) throw new ScriptRuntimeException("Invalid reflection filter.");
            switch(pair.Key.String)
            {
                case "IsA" when pair.Value.Type==DataType.String: isA=pair.Value.String; break;
                case "ExcludeDisplay" when pair.Value.Type==DataType.Boolean: excludeDisplay=pair.Value.Boolean; break;
                case "Security": throw new ScriptRuntimeException("Local reflection does not model Roblox security capabilities.");
                default: throw new ScriptRuntimeException("Invalid local reflection filter.");
            }
        }
        return(isA,excludeDisplay);
    }

    private DynValue MakeLocalReflectedClass(string name,Dictionary<string,bool> catalog,bool excludeDisplay)
    {
        var result=new Table(script);
        result.Set("Name",DynValue.NewString(name));
        result.Set("Serialized",DynValue.NewBoolean(catalog[name]));
        var parent=LocalReflectionHierarchy.ParentOf(name);
        if(parent is not null) result.Set("Superclass",DynValue.NewString(parent));
        var subclasses=new Table(script);
        var index=1;
        foreach(var child in catalog.Keys.Where(child=>LocalReflectionHierarchy.ParentOf(child)==name).OrderBy(child=>child,StringComparer.Ordinal))
            subclasses.Set(index++,DynValue.NewString(child));
        subclasses.ReadOnly=true;
        result.Set("Subclasses",DynValue.NewTable(subclasses));
        if(!excludeDisplay)
        {
            var display=new Table(script);
            display.Set("Category",DynValue.NewString("General"));
            display.ReadOnly=true;
            result.Set("Display",DynValue.NewTable(display));
        }
        result.ReadOnly=true;
        return DynValue.NewTable(result);
    }
}
