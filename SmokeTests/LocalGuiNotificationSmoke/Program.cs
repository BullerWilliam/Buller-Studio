using BullerStudio.Models;
using BullerStudio.Services;
var scene=new GameProject();
var client=new SceneNode {Type="Script",Name="NotificationClient",RunContext="Client"};
scene.Workspace.Children.Add(client);
var lua=new GameScript {Id=client.Id,Name=client.Name,Source="""
    local g=game:GetService("GuiService")
    assert(type(g.SendNotification)=="function","SendNotification missing")
    assert(type(g.DismissNotification)=="function","DismissNotification missing")
    local first=g:SendNotification({Title="First title",Text="First text",Buttons={
        {Text="Proceed",ButtonType=Enum.NotificationButtonType.Primary,OnActivated=function(...)
            assert(select("#",...)==0)
            print("NOTIFICATION_ACTIVATED")
        end},
        {Text="Later",ButtonType=Enum.NotificationButtonType.Secondary,OnActivated=function() error("wrong button") end}
    },OnDisplay=function(...) assert(select("#",...)==0) print("NOTIFICATION_FIRST_DISPLAY") end,
    OnDismiss=function(...) assert(select("#",...)==0) print("NOTIFICATION_FIRST_DISMISS") end})
    local second=g.SendNotification({Title="Second",Text="Next",OnDisplay=function() print("NOTIFICATION_SECOND_DISPLAY") end,
        OnDismiss=function() print("NOTIFICATION_SECOND_DISMISS") end})
    local cancelled=g:SendNotification({Title="Cancelled",OnDisplay=function() error("cancelled displayed") end,
        OnDismiss=function() print("NOTIFICATION_CANCELLED_DISMISS") end})
    assert(type(first)=="string" and #first>0 and first~=second and second~=cancelled)
    assert(not g:DismissNotification("nonexistent"))
    assert(g:DismissNotification(cancelled) and not g:DismissNotification(cancelled))
    assert(not pcall(function() g:SendNotification({Title=42}) end))
    assert(not pcall(function() g:SendNotification({Title="Test",Icon="https://example.invalid/icon.png"}) end))
    assert(not pcall(function() g:SendNotification({Title="Test",Buttons={{Text="OK",ButtonType="invalid",OnActivated=function() end}}}) end))
    print("NOTIFICATION_READY")
    """};
scene.Scripts.Add(lua);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene,output:logs.Add);
runtime.Run(lua.Id);
if(!logs.Contains("NOTIFICATION_READY")) throw new Exception(string.Join(Environment.NewLine,logs));
var first=runtime.GetLocalGuiNotification()??throw new Exception("Missing queued notification");
if(first.Title!="First title" || first.Text!="First text" || first.Buttons.Count!=2 ||
    first.Buttons[0]!=new LocalGuiNotificationButton("Proceed","Primary") ||
    first.Buttons[1]!=new LocalGuiNotificationButton("Later","Secondary"))
    throw new Exception("Host presentation differs from registered content.");
if(logs.Contains("NOTIFICATION_FIRST_DISPLAY") || runtime.ActivateLocalGuiNotificationButton(first.Id,0))
    throw new Exception("Notification displayed before host acknowledgement.");
runtime.SetSimulationPaused(true);
if(runtime.MarkLocalGuiNotificationDisplayed(first.Id)) throw new Exception("Paused display accepted.");
runtime.SetSimulationPaused(false);
if(runtime.MarkLocalGuiNotificationDisplayed("wrong id") || !runtime.MarkLocalGuiNotificationDisplayed(first.Id)
    || runtime.MarkLocalGuiNotificationDisplayed(first.Id)) throw new Exception("Display acknowledgement dedupe failed.");
runtime.Update();
if(logs.Count(x=>x=="NOTIFICATION_FIRST_DISPLAY")!=1) throw new Exception(string.Join(" | ",logs));
if(runtime.ActivateLocalGuiNotificationButton(first.Id,-1) || runtime.ActivateLocalGuiNotificationButton(first.Id,2)
    || !runtime.ActivateLocalGuiNotificationButton(first.Id,0) || runtime.ActivateLocalGuiNotificationButton(first.Id,0))
    throw new Exception("Button activation identity or range failed.");
runtime.Update();
var second=runtime.GetLocalGuiNotification()??throw new Exception("Missing second queued notification");
if(second.Title!="Second" || second.Id==first.Id || !runtime.MarkLocalGuiNotificationDisplayed(second.Id))
    throw new Exception("Queue order failed.");
runtime.Update();
if(!runtime.DismissLocalGuiNotification(second.Id) || runtime.DismissLocalGuiNotification(second.Id) || runtime.GetLocalGuiNotification()!=null)
    throw new Exception("Dismissal or empty queue failed.");
runtime.Update();
var expected=new[]{"NOTIFICATION_CANCELLED_DISMISS","NOTIFICATION_FIRST_DISPLAY","NOTIFICATION_ACTIVATED",
    "NOTIFICATION_FIRST_DISMISS","NOTIFICATION_SECOND_DISPLAY","NOTIFICATION_SECOND_DISMISS"};
if(!logs.Where(x=>expected.Contains(x)).SequenceEqual(expected) || logs.Any(x=>x.Contains("callback:") || x.Contains("wrong button")))
    throw new Exception(string.Join(" | ",logs));
var server=new GameScript {Source="""
    local g=game:GetService("GuiService")
    assert(not pcall(function() g:SendNotification({Title="server"}) end))
    assert(not pcall(function() g:DismissNotification("abc") end))
    print("NOTIFICATION_SERVER_GUARD_OK")
    """};
scene.Scripts.Add(server);
runtime.Run(server.Id);
if(!logs.Contains("NOTIFICATION_SERVER_GUARD_OK") || runtime.GetLocalGuiNotification()!=null) throw new Exception(string.Join(" | ",logs));
lua.Source="""
    local g=game:GetService("GuiService")
    local ids={}
    for i=1,16 do
        ids[i]=g:SendNotification({Title=tostring(i)})
        assert(#ids[i]>0)
    end
    assert(g:SendNotification({Title="overflow"})=="")
    assert(g:DismissNotification(ids[1]))
    assert(#g:SendNotification({Title="replacement"})>0)
    print("NOTIFICATION_LIMIT_OK")
    """;
runtime.Run(lua.Id);
var queued=runtime.GetLocalGuiNotification();
if(!logs.Contains("NOTIFICATION_LIMIT_OK") || queued?.Title!="2")
    throw new Exception("Queue limit or replacement failed: "+string.Join(" | ",logs));
lua.Source="print('NOTIFICATION_RESTARTED')";
runtime.RunAll();
if(runtime.GetLocalGuiNotification()!=null || runtime.MarkLocalGuiNotificationDisplayed(queued!.Id))
    throw new Exception("Old notification survived a runtime reset.");
lua.Source="""
    game:GetService("GuiService"):SendNotification({Title="disposed owner",OnDisplay=function() error("stale owner") end})
    """;
runtime.Run(lua.Id);
var stale=runtime.GetLocalGuiNotification()??throw new Exception("Missing owner-bound notification");
client.Enabled=false;
if(runtime.GetLocalGuiNotification()!=null || runtime.MarkLocalGuiNotificationDisplayed(stale.Id))
    throw new Exception("Disabled owner notification was retained.");
runtime.Update();
if(logs.Any(x=>x.Contains("stale owner"))) throw new Exception(string.Join(" | ",logs));
Console.WriteLine("LOCAL_GUI_NOTIFICATION_OK");
