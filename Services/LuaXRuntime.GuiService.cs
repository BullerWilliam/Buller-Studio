using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private float localGuiWidth=1280;
    private float localGuiHeight=800;
    private bool localReducedMotion;
    private readonly Dictionary<string,List<BindableConnection>> localGuiSignals=new(StringComparer.Ordinal);

    private string LocalViewportDisplaySize()
    {
        var shortEdge=Math.Min(localGuiWidth,localGuiHeight);
        var longEdge=Math.Max(localGuiWidth,localGuiHeight);
        return shortEdge<600 || longEdge<900?"Small":shortEdge>=1080 && longEdge>=1920?"Large":"Medium";
    }

    public void SetLocalGuiViewport(double width,double height)
    {
        if(!double.IsFinite(width) || !double.IsFinite(height) || width<=0 || height<=0) return;
        var nextWidth=(float)Math.Min(width,1000000);
        var nextHeight=(float)Math.Min(height,1000000);
        if(nextWidth<=0 || nextHeight<=0 || nextWidth==localGuiWidth && nextHeight==localGuiHeight) return;
        var previousCategory=LocalViewportDisplaySize();
        var topbarChanged=nextWidth!=localGuiWidth;
        localGuiWidth=nextWidth;
        localGuiHeight=nextHeight;
        if(topbarChanged) QueueLocalGuiProperty("TopbarInset");
        if(LocalViewportDisplaySize()!=previousCategory) QueueLocalGuiProperty("ViewportDisplaySize");
    }

    public void SetLocalReducedMotion(bool enabled)
    {
        if(localReducedMotion==enabled) return;
        localReducedMotion=enabled;
        QueueLocalGuiProperty("ReducedMotionEnabled");
    }

    private void InstallLocalGuiEnums(Table enums)
    {
        foreach(var (name,values) in new[]
        {
            ("DisplaySize",new[]{"Small","Medium","Large"}),
            ("ScreenInsets",new[]{"None","DeviceSafeInsets","CoreUISafeInsets","TopbarSafeInsets"}),
            ("GuiNavigationDirection",new[]{"None","Up","Down","Left","Right","Forward","Backward"}),
            ("SelectionBehavior",new[]{"Escape","Stop"}),
            ("UIBlurStrength",new[]{"Light","Medium","Heavy"})
        })
        {
            var table=new Table(script);
            foreach(var value in values) table.Set(value,DynValue.NewString(value));
            table.ReadOnly=true;
            enums.Set(name,DynValue.NewTable(table));
        }
    }

    private DynValue LocalTopbarInset()=>RectValue([0,0,localGuiWidth,0]);

    private Table CreateLocalGuiService()
    {
        var service=new Table(script);
        runtimeTypeTags.Add(service,new LuaXTypeTag("GuiService"));
        service.Set("Name",DynValue.NewString("GuiService"));
        service.Set("ClassName",DynValue.NewString("GuiService"));
        service.Set("IsA",DynValue.NewCallback((_,args)=>
        {
            var i=GetServiceMethodArgumentIndex(service,args);
            return DynValue.NewBoolean(args.Count==i+1 && args[i].Type==DataType.String&&args[i].String is "Object" or "Instance" or "GuiService");
        }));
        service.Set("GetGuiInset",DynValue.NewCallback((_,args)=>
        {
            if(args.Count!=GetServiceMethodArgumentIndex(service,args))
                throw new ScriptRuntimeException("GetGuiInset expects no arguments.");
            return DynValue.NewTuple(Vector2Value([0,0]),Vector2Value([0,0]));
        }));
        service.Set("GetInsetArea",DynValue.NewCallback((_,args)=>
        {
            var i=GetServiceMethodArgumentIndex(service,args);
            if(args.Count!=i+1 || args[i].Type!=DataType.String)
                throw new ScriptRuntimeException("GetInsetArea expects an Enum.ScreenInsets value.");
            return args[i].String switch
            {
                "None" or "DeviceSafeInsets" or "CoreUISafeInsets"=>RectValue([0,0,localGuiWidth,localGuiHeight]),
                "TopbarSafeInsets"=>LocalTopbarInset(),
                _=>throw new ScriptRuntimeException("Invalid ScreenInsets value.")
            };
        }));
        service.Set("Changed",DynValue.NewTable(CreateLocalGuiSignal("Changed")));
        var signals=new Dictionary<string,Table>(StringComparer.Ordinal)
        {
            ["TopbarInset"]=CreateLocalGuiSignal("TopbarInset"),
            ["ViewportDisplaySize"]=CreateLocalGuiSignal("ViewportDisplaySize"),
            ["ReducedMotionEnabled"]=CreateLocalGuiSignal("ReducedMotionEnabled"),
            ["SelectedObject"]=CreateLocalGuiSignal("SelectedObject"),
            ["GuiNavigationEnabled"]=CreateLocalGuiSignal("GuiNavigationEnabled"),
            ["AutoSelectGuiEnabled"]=CreateLocalGuiSignal("AutoSelectGuiEnabled")
        };
        service.Set("GetPropertyChangedSignal",DynValue.NewCallback((_,args)=>
        {
            var i=GetServiceMethodArgumentIndex(service,args);
            if(args.Count!=i+1 || args[i].Type!=DataType.String || !signals.TryGetValue(args[i].String,out var signal))
                throw new ScriptRuntimeException("Unknown local GuiService property.");
            return DynValue.NewTable(signal);
        }));
        service.Set("Select",DynValue.NewCallback((_,args)=>SelectLocalGui(service,args)));
        InstallLocalGuiNotificationMethods(service);
        var members=new Table(script);
        foreach(var pair in service.Pairs.ToArray()){members.Set(pair.Key,pair.Value);service.Set(pair.Key,DynValue.Nil);}
        members.ReadOnly=true;
        var meta=new Table(script);
        meta.Set("__index",DynValue.NewCallback((_,args)=>args.Count==2 && args[1].Type==DataType.String?args[1].String switch
        {
            "TopbarInset"=>LocalTopbarInset(),
            "ViewportDisplaySize"=>DynValue.NewString(LocalViewportDisplaySize()),
            "ReducedMotionEnabled"=>DynValue.NewBoolean(localReducedMotion),
            "SelectedObject"=>GetLocalSelectedGui(),
            "GuiNavigationEnabled"=>DynValue.NewBoolean(localGuiNavigationEnabled),
            "AutoSelectGuiEnabled"=>DynValue.NewBoolean(localAutoSelectGuiEnabled),
            _=>members.Get(args[1])
        }:DynValue.Nil));
        meta.Set("__newindex",DynValue.NewCallback((_,args)=>args.Count==3&&args[1].Type==DataType.String?SetLocalGuiSelectionServiceProperty(args[1].String,args[2]):throw new ScriptRuntimeException("Invalid local GuiService property.")));
        meta.Set("__metatable",DynValue.False);
        meta.ReadOnly=true;
        service.MetaTable=meta;
        return service;
    }

    private Table CreateLocalGuiSignal(string name)
    {
        var signal=new Table(script);
        runtimeTypeTags.Add(signal,new LuaXTypeTag("RBXScriptSignal"));
        signal.Set("Connect",DynValue.NewCallback((_,args)=>
        {
            var i=GetServiceMethodArgumentIndex(signal,args);
            if(currentGameScript is not { } owner || !IsTaskOwnerActive(owner) || args.Count!=i+1 || args[i].Type!=DataType.Function)
                throw new ScriptRuntimeException("GuiService signal requires a callback.");
            var table=new Table(script);
            runtimeTypeTags.Add(table,new LuaXTypeTag("RBXScriptConnection"));
            var connection=new BindableConnection(owner,args[i],table);
            table.Set("Connected",DynValue.True);
            table.Set("Disconnect",DynValue.NewCallback((_,_)=>
            {
                connection.Disconnect();
                if(localGuiSignals.TryGetValue(name,out var active)) active.Remove(connection);
                return DynValue.Nil;
            }));
            if(!localGuiSignals.TryGetValue(name,out var listeners)) localGuiSignals[name]=listeners=[];
            listeners.Add(connection);
            return DynValue.NewTable(table);
        }));
        signal.ReadOnly=true;
        return signal;
    }

    private void QueueLocalGuiProperty(string name)
    {
        QueueLocalGuiSignal(name,[]);
        QueueLocalGuiSignal("Changed",[DynValue.NewString(name)]);
    }

    private void QueueLocalGuiSignal(string name,DynValue[] arguments)
    {
        if(!localGuiSignals.TryGetValue(name,out var listeners)) return;
        foreach(var listener in listeners.ToArray())
            if(listener.Connected && IsTaskOwnerActive(listener.Owner))
                scheduledTasks.Add(new ScheduledTask(listener.Owner,script.CreateCoroutine(listener.Function),arguments,0,true)
                {SourceConnection=listener});
    }

    private void ClearLocalGuiSignals()
    {
        foreach(var listeners in localGuiSignals.Values)
            foreach(var listener in listeners) listener.Disconnect();
        localGuiSignals.Clear();
    }

    private void RemoveLocalGuiSignalsOwnedBy(HashSet<string> owners)
    {
        foreach(var listeners in localGuiSignals.Values)
            foreach(var listener in listeners.Where(listener=>owners.Contains(listener.Owner.Id)).ToArray())
            {
                listener.Disconnect();
                listeners.Remove(listener);
            }
    }
}
