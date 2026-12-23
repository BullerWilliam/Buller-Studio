using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
Run(scene, """
    local context=Instance.new("InputContext",workspace); context.Name="Controls"
    assert(context and context.Parent==workspace,"create InputContext")
    local action=Instance.new("InputAction",context)
    local binding=Instance.new("InputBinding",action)
    assert(action.Parent==context and binding.Parent==action and action:GetState()==false,"action/binding hierarchy")
    assert(not pcall(function() binding:Fire(true) end),"automatic binding rejects Fire")
    binding.Type=Enum.InputBindingType.Scriptable
    binding.DisplayName="Jump"
    action.DisplayName="Jump action"
    context.Priority=5; context.Sink=true
    local pressed,released,changed=0,0,0
    local connection=action.StateChanged:Connect(function(value) changed=changed+1; assert(value==action:GetState()) end)
    action.Pressed:Connect(function() pressed=pressed+1 end)
    action.Released:Connect(function() released=released+1 end)
    binding:Fire(true); binding:Fire(true)
    assert(action:GetState()==true and pressed==1 and changed==1,"bool dedupe")
    context.Enabled=false
    assert(action:GetState()==false and released==1 and changed==2,"context disable reset")
    binding:Fire(true)
    assert(action:GetState()==false and changed==2,"disabled context ignores")
    context.Enabled=true
    binding:Fire(true)
    action.Enabled=false
    assert(pressed==2 and released==2 and changed==4 and not action:GetState(),"action disable reset")
    action.Enabled=true
    action.Type=Enum.InputActionType.Direction2D
    binding:Fire(Vector2.new(.5,-.25)); binding:Fire(Vector2.new(.5,-.25))
    assert(action:GetState()==Vector2.new(.5,-.25) and changed==5,"vector state and dedupe")
    assert(not pcall(function() binding:Fire(true) end),"wrong state type")
    connection:Disconnect()
    binding:Fire(Vector2.new(1,0))
    assert(changed==5 and action:GetState().X==1,"disconnected")
    local clone=context:Clone(); clone.Name="Clone"; clone.Parent=workspace
    assert(clone.InputAction.Type==Enum.InputActionType.Direction2D and clone.InputAction:GetState()==Vector2.zero,"clone neutral state")
    assert(clone.InputAction.InputBinding.Type==Enum.InputBindingType.Scriptable,"clone binding config")
    local extra=Instance.new("InputAction",context); extra.Name="Extra"
    extra.Type=Enum.InputActionType.Direction1D
    extra:Fire(-.4); assert(extra:GetState()==-.4,"Direction1D state")
    extra.Type=Enum.InputActionType.Direction3D
    extra:Fire(Vector3.new(1,2,3)); assert(extra:GetState()==Vector3.new(1,2,3),"Direction3D state")
    extra.Type=Enum.InputActionType.ViewportPosition
    extra:Fire(Vector2.new(120,80)); assert(extra:GetState()==Vector2.new(120,80),"ViewportPosition state")
    extra.Type=Enum.InputActionType.CFrame
    extra:Fire(CFrame.new(5,6,7)); assert(extra:GetState().Position==Vector3.new(5,6,7),"CFrame state")
    extra.Enabled=false; assert(extra:GetState().Position==Vector3.zero,"CFrame neutral")
    print("INPUT_ACTION_LOCAL_OK")
    """, "INPUT_ACTION_LOCAL_OK");
var restored = JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene, GameProjectStore.JsonOptions), GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
Run(restored, """
    local ctx=workspace.Controls
    assert(ctx.Enabled and ctx.Priority==5 and ctx.Sink,"restored context")
    assert(ctx.InputAction.DisplayName=="Jump action" and ctx.InputAction.Type==Enum.InputActionType.Direction2D and ctx.InputAction:GetState()==Vector2.zero,"restored neutral action")
    assert(ctx.InputAction.InputBinding.DisplayName=="Jump","restored binding")
    ctx.InputAction.InputBinding:Fire(Vector2.new(-1,0))
    assert(ctx.InputAction:GetState().X==-1,"restored binding Fire")
    print("INPUT_ACTION_LOCAL_RELOAD_OK")
    """, "INPUT_ACTION_LOCAL_RELOAD_OK");

static void Run(GameProject scene, string source, string sentinel)
{
    scene.Scripts.Clear();
    var script = new GameScript { Source = source };
    scene.Scripts.Add(script);
    var logs = new List<string>();
    new LuaXRuntime(scene, output: logs.Add).Run(script.Id);
    if (!logs.SequenceEqual([sentinel, $"{script.Name} finished."]))
        throw new Exception(string.Join(Environment.NewLine, logs));
    Console.WriteLine(sentinel);
}
