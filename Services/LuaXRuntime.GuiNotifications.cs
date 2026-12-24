using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed record LocalGuiNotificationButton(string Text,string ButtonType);
public sealed record LocalGuiNotificationPresentation(string Id,string Title,string Text,IReadOnlyList<LocalGuiNotificationButton> Buttons);

public sealed partial class LuaXRuntime
{
    private sealed class LocalGuiNotification(GameScript owner,LocalGuiNotificationPresentation presentation,
        DynValue onDisplay,DynValue onDismiss,DynValue[] buttonCallbacks)
    {
        public GameScript Owner { get; }=owner;
        public LocalGuiNotificationPresentation Presentation { get; }=presentation;
        public DynValue OnDisplay { get; }=onDisplay;
        public DynValue OnDismiss { get; }=onDismiss;
        public DynValue[] ButtonCallbacks { get; }=buttonCallbacks;
        public bool Displayed { get; set; }
    }

    private const int LocalGuiNotificationLimit=16;
    private readonly List<LocalGuiNotification> localGuiNotifications=[];

    private void ClearLocalGuiNotifications()=>localGuiNotifications.Clear();

    private void PruneLocalGuiNotifications()=>
        localGuiNotifications.RemoveAll(item=>!IsTaskOwnerActive(item.Owner));

    private void InstallLocalNotificationButtonType(Table enums)
    {
        var items=new Table(script);
        foreach(var name in new[]{"Primary","Secondary"}) items.Set(name,DynValue.NewString(name));
        items.ReadOnly=true;
        enums.Set("NotificationButtonType",DynValue.NewTable(items));
    }

    private GameScript RequireLocalNotificationClient()
    {
        if(currentGameScript is not { } owner || !IsTaskOwnerActive(owner) || !IsClientScriptContext(FindScriptNode(owner.Id)))
            throw new ScriptRuntimeException("GuiService notifications require a local client script.");
        return owner;
    }

    private void InstallLocalGuiNotificationMethods(Table service)
    {
        service.Set("SendNotification",DynValue.NewCallback((_,args)=>
        {
            var owner=RequireLocalNotificationClient();
            var index=GetServiceMethodArgumentIndex(service,args);
            if(args.Count!=index+1)
                throw new ScriptRuntimeException("SendNotification expects one notification dictionary.");
            var info=ReadNotificationDictionary(args[index],["Title","Text","Icon","Buttons","OnDisplay","OnDismiss"]);
            var title=ReadNotificationText(info.Get("Title"),128);
            var text=ReadNotificationText(info.Get("Text"),2048);
            if(title.Length==0 && text.Length==0) throw new ScriptRuntimeException("Notification title or text is required.");
            if(ReadNotificationText(info.Get("Icon"),1024).Length!=0)
                throw new ScriptRuntimeException("Local notification images are not supported.");
            var onDisplay=ReadNotificationCallback(info.Get("OnDisplay"),optional:true);
            var onDismiss=ReadNotificationCallback(info.Get("OnDismiss"),optional:true);
            var buttons=new List<LocalGuiNotificationButton>();
            var callbacks=new List<DynValue>();
            var value=info.Get("Buttons");
            if(!value.IsNil())
            {
                if(value.Type!=DataType.Table || runtimeTypeTags.TryGetValue(value.Table,out var tagged))
                    throw new ScriptRuntimeException("Notification Buttons must be an array.");
                var pairs=value.Table.Pairs.Take(5).ToArray();
                if(pairs.Length>4 || pairs.Any(pair=>pair.Key.Type!=DataType.Number ||
                    pair.Key.Number<1 || pair.Key.Number>pairs.Length || Math.Truncate(pair.Key.Number)!=pair.Key.Number))
                    throw new ScriptRuntimeException("Notification Buttons must be a dense array of up to four buttons.");
                foreach(var pair in pairs.OrderBy(pair=>pair.Key.Number))
                {
                    var button=ReadNotificationDictionary(pair.Value,["Text","ButtonType","OnActivated"]);
                    var label=ReadNotificationText(button.Get("Text"),64);
                    var buttonType=button.Get("ButtonType");
                    if(label.Length==0 || buttonType.Type!=DataType.String || buttonType.String is not ("Primary" or "Secondary"))
                        throw new ScriptRuntimeException("Notification button text and type are required.");
                    buttons.Add(new(label,buttonType.String));
                    callbacks.Add(ReadNotificationCallback(button.Get("OnActivated"),optional:false));
                }
            }
            PruneLocalGuiNotifications();
            if(localGuiNotifications.Count>=LocalGuiNotificationLimit) return DynValue.NewString(string.Empty);
            var id=Guid.NewGuid().ToString("N");
            localGuiNotifications.Add(new LocalGuiNotification(owner,new(id,title,text,Array.AsReadOnly(buttons.ToArray())),onDisplay,onDismiss,callbacks.ToArray()));
            return DynValue.NewString(id);
        }));
        service.Set("DismissNotification",DynValue.NewCallback((_,args)=>
        {
            RequireLocalNotificationClient();
            var index=GetServiceMethodArgumentIndex(service,args);
            if(args.Count!=index+1 || args[index].Type!=DataType.String)
                throw new ScriptRuntimeException("DismissNotification expects one notification identifier.");
            return DynValue.NewBoolean(DismissLocalGuiNotification(args[index].String));
        }));
    }

    private Table ReadNotificationDictionary(DynValue value,string[] keys)
    {
        if(value.Type!=DataType.Table || runtimeTypeTags.TryGetValue(value.Table,out var tag) ||
            value.Table.Pairs.Take(keys.Length+1).Any(pair=>pair.Key.Type!=DataType.String || !keys.Contains(pair.Key.String,StringComparer.Ordinal)))
            throw new ScriptRuntimeException("Invalid local notification dictionary.");
        return value.Table;
    }

    private static string ReadNotificationText(DynValue value,int limit)
    {
        if(value.IsNil()) return string.Empty;
        if(value.Type!=DataType.String || value.String.Length>limit)
            throw new ScriptRuntimeException("Invalid local notification text.");
        return value.String;
    }

    private static DynValue ReadNotificationCallback(DynValue value,bool optional)
    {
        if(optional && value.IsNil() || value.Type==DataType.Function) return value;
        throw new ScriptRuntimeException("Notification callbacks must be Lua functions.");
    }

    private void QueueLocalNotificationCallback(LocalGuiNotification notification,DynValue callback)
    {
        if(callback.Type==DataType.Function && IsTaskOwnerActive(notification.Owner))
            scheduledTasks.Add(new ScheduledTask(notification.Owner,script.CreateCoroutine(callback),[],0,true));
    }

    public LocalGuiNotificationPresentation? GetLocalGuiNotification()
    {
        PruneLocalGuiNotifications();
        return localGuiNotifications.FirstOrDefault()?.Presentation;
    }

    public bool MarkLocalGuiNotificationDisplayed(string id)
    {
        PruneLocalGuiNotifications();
        if(simulationPaused || localGuiNotifications.FirstOrDefault() is not { } current
            || current.Presentation.Id!=id || current.Displayed) return false;
        current.Displayed=true;
        QueueLocalNotificationCallback(current,current.OnDisplay);
        return true;
    }

    public bool ActivateLocalGuiNotificationButton(string id,int index)
    {
        PruneLocalGuiNotifications();
        if(simulationPaused || localGuiNotifications.FirstOrDefault() is not { } current
            || current.Presentation.Id!=id || !current.Displayed || index<0 || index>=current.ButtonCallbacks.Length) return false;
        localGuiNotifications.RemoveAt(0);
        QueueLocalNotificationCallback(current,current.ButtonCallbacks[index]);
        QueueLocalNotificationCallback(current,current.OnDismiss);
        return true;
    }

    public bool DismissLocalGuiNotification(string id)
    {
        PruneLocalGuiNotifications();
        var index=localGuiNotifications.FindIndex(item=>item.Presentation.Id==id);
        if(index<0) return false;
        var current=localGuiNotifications[index];
        localGuiNotifications.RemoveAt(index);
        QueueLocalNotificationCallback(current,current.OnDismiss);
        return true;
    }
}
