using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private sealed class LocalQueryCollection(SceneNode root,Table rootTable,string query,List<List<QueryStep>> selector,Table value)
    {
        public SceneNode Root { get; }=root;
        public Table RootTable { get; }=rootTable;
        public string Query { get; }=query;
        public List<List<QueryStep>> Selector { get; }=selector;
        public Table Value { get; }=value;
        public bool Enabled=true,Destroyed;
        public Dictionary<Table,DynValue> Members { get; }=new(ReferenceEqualityComparer.Instance);
        public ScriptCallback? Added,Removed;
    }
    private readonly List<LocalQueryCollection> localQueryCollections=[];
    private bool refreshingLocalQueryCollections,localQueryCollectionsDirty;

    private void InstallLocalQueryCollections(Table service)
    {
        service.Set("CreateCollection",DynValue.NewCallback((_,args)=>
        {
            var i=GetServiceMethodArgumentIndex(service,args);
            if(args.Count<i+1||args.Count>i+2||args[i].Type!=DataType.String)
                throw new ScriptRuntimeException("CreateCollection expects a selector and optional local root.");
            var query=args[i].String;
            var selector=new LocalDescendantQueryParser(query).Parse();
            var root=args.Count==i+1||args[i+1].IsNil()?project.Workspace:ReadLiveInstance(args[i+1]);
            if(root is null||!instances.TryGetValue(root.Id,out var rootTable))
                throw new ScriptRuntimeException("CreateCollection expects a live local root.");
            if(localQueryCollections.Count>=32)throw new ScriptRuntimeException("Local Collection limit reached.");
            if(!refreshingLocalQueryCollections)SynchronizeInstances();
            EvaluateLocalDescendants(root,selector);
            var value=new Table(script);
            runtimeTypeTags.Add(value,new LuaXTypeTag("Collection"));
            var state=new LocalQueryCollection(root,rootTable,query,selector,value);
            var meta=new Table(script);
            var getCount=DynValue.NewCallback((_,a)=>
            {
                ValidateLocalCollectionCall(state,a,0);
                if(!refreshingLocalQueryCollections)SynchronizeInstances();
                return DynValue.NewNumber(state.Members.Count);
            });
            var forEach=DynValue.NewCallback((_,a)=>
            {
                var j=ValidateLocalCollectionCall(state,a,1);
                if(a[j].Type!=DataType.Function)throw new ScriptRuntimeException("Collection.ForEach expects a function.");
                if(!refreshingLocalQueryCollections)SynchronizeInstances();
                foreach(var member in state.Members.Values.ToArray())
                    CallLocalCollectionFunction(a[j],member);
                return DynValue.Nil;
            });
            var destroy=DynValue.NewCallback((_,a)=>
            {
                ValidateLocalCollectionCall(state,a,0);
                DestroyLocalQueryCollection(state);
                return DynValue.Nil;
            });
            meta.Set("__index",DynValue.NewCallback((_,a)=>a.Count==2&&a[1].Type==DataType.String?a[1].String switch
            {
                "Root"=>DynValue.NewTable(rootTable),"Query"=>DynValue.NewString(query),
                "Enabled"=>DynValue.NewBoolean(state.Enabled&&!state.Destroyed),
                "GetCount"=>getCount,"ForEach"=>forEach,"Destroy"=>destroy,
                "OnAdded"=>state.Added?.Function??DynValue.Nil,"OnRemoved"=>state.Removed?.Function??DynValue.Nil,
                _=>DynValue.Nil
            }:DynValue.Nil));
            meta.Set("__newindex",DynValue.NewCallback((_,a)=>
            {
                if(state.Destroyed||a.Count!=3||a[1].Type!=DataType.String)throw new ScriptRuntimeException("Invalid local Collection assignment.");
                var key=a[1].String;
                if(key=="Enabled")
                {
                    if(a[2].Type!=DataType.Boolean)throw new ScriptRuntimeException("Collection.Enabled requires a boolean.");
                    state.Enabled=a[2].Boolean;
                    RefreshLocalQueryCollections();
                }
                else if(key is "OnAdded" or "OnRemoved")
                {
                    if(a[2].Type!=DataType.Function||currentGameScript is not {} owner||
                       (key=="OnAdded"?state.Added:state.Removed) is not null)
                        throw new ScriptRuntimeException("Collection callbacks may be assigned once.");
                    var callback=new ScriptCallback(owner,a[2],$"Collection.{key}",null);
                    if(key=="OnAdded")
                    {
                        state.Added=callback;
                        state.Members.Clear();
                        RefreshLocalQueryCollections();
                    }
                    else state.Removed=callback;
                }
                else throw new ScriptRuntimeException("Unsupported or read-only local Collection member.");
                return DynValue.Nil;
            }));
            meta.ReadOnly=true;
            value.MetaTable=meta;
            localQueryCollections.Add(state);
            RefreshLocalQueryCollections();
            return DynValue.NewTable(value);
        }));
        service.Set("GetCollections",DynValue.NewCallback((_,args)=>
        {
            var i=GetServiceMethodArgumentIndex(service,args);
            if(args.Count!=i+1||ReadLiveInstance(args[i]) is null)
                throw new ScriptRuntimeException("GetCollections expects a live local Instance.");
            if(!refreshingLocalQueryCollections)SynchronizeInstances();
            var result=new Table(script);
            var j=1;
            foreach(var collection in localQueryCollections)
                if(collection.Members.ContainsKey(args[i].Table))result.Set(j++,DynValue.NewTable(collection.Value));
            return DynValue.NewTable(result);
        }));
    }

    private int ValidateLocalCollectionCall(LocalQueryCollection state,CallbackArguments args,int count)
    {
        var i=GetServiceMethodArgumentIndex(state.Value,args);
        if(state.Destroyed||args.Count!=i+count)throw new ScriptRuntimeException("Invalid or destroyed local Collection.");
        return i;
    }

    private void CallLocalCollectionFunction(DynValue function,DynValue member)
    {
        var coroutine=script.CreateCoroutine(function).Coroutine;
        coroutine.Resume(member);
        if(coroutine.State!=CoroutineState.Dead)
            throw new ScriptRuntimeException("Local Collection callbacks cannot yield.");
    }

    private void NotifyLocalCollectionMember(ScriptCallback? callback,DynValue member)
    {
        if(callback is null||!IsTaskOwnerActive(callback.GameScript))return;
        var previous=currentGameScript;
        BindCurrentScript(callback.GameScript);
        try { CallLocalCollectionFunction(callback.Function,member); }
        catch(Exception ex) { output?.Invoke($"{callback.GameScript.Name} {callback.Name} callback: {ex.Message}"); }
        finally { currentGameScript=previous; }
    }

    private void DestroyLocalQueryCollection(LocalQueryCollection state)
    {
        if(state.Destroyed)return;
        state.Destroyed=true;
        localQueryCollections.Remove(state);
        foreach(var member in state.Members.Values.ToArray())
        {
            state.Members.Remove(member.Table);
            NotifyLocalCollectionMember(state.Removed,member);
        }
        state.Added=null;state.Removed=null;
    }

    private void RefreshLocalQueryCollections()
    {
        if(localQueryCollections.Count==0)return;
        if(refreshingLocalQueryCollections){localQueryCollectionsDirty=true;return;}
        refreshingLocalQueryCollections=true;
        try
        {
            for(var round=0;round<16;round++)
            {
                localQueryCollectionsDirty=false;
                foreach(var state in localQueryCollections.ToArray())
                {
                    if(state.Destroyed)continue;
                    if(!IsLiveInstance(state.Root,state.RootTable)){DestroyLocalQueryCollection(state);continue;}
                    var next=new Dictionary<Table,DynValue>(ReferenceEqualityComparer.Instance);
                    if(state.Enabled)
                    {
                        try
                        {
                            foreach(var pair in EvaluateLocalDescendants(state.Root,state.Selector).Pairs)
                                if(pair.Value.Type==DataType.Table)next.TryAdd(pair.Value.Table,pair.Value);
                        }
                        catch(ScriptRuntimeException ex)
                        {
                            output?.Invoke($"Local Collection stopped: {ex.Message}");
                            DestroyLocalQueryCollection(state);
                            continue;
                        }
                    }
                    foreach(var existing in state.Members.Values.ToArray())
                        if(!next.ContainsKey(existing.Table))
                        {
                            state.Members.Remove(existing.Table);
                            NotifyLocalCollectionMember(state.Removed,existing);
                            if(state.Destroyed||localQueryCollectionsDirty)break;
                        }
                    foreach(var found in next.Values)
                    {
                        if(state.Destroyed||!state.Enabled||localQueryCollectionsDirty)break;
                        if(state.Members.ContainsKey(found.Table)||ReadLiveInstance(found) is null)continue;
                        NotifyLocalCollectionMember(state.Added,found);
                        if(!state.Destroyed&&state.Enabled&&ReadLiveInstance(found) is not null)
                            state.Members.TryAdd(found.Table,found);
                    }
                }
                if(!localQueryCollectionsDirty)break;
            }
        }
        finally{refreshingLocalQueryCollections=false;}
    }

    private void ClearLocalQueryCollections()
    {
        foreach(var state in localQueryCollections)
        {
            state.Destroyed=true;state.Members.Clear();state.Added=null;state.Removed=null;
        }
        localQueryCollections.Clear();
    }
}
