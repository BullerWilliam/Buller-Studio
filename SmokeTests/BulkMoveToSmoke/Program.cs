using BullerStudio.Models;
using BullerStudio.Services;
var scene=new GameProject();
var lua=new GameScript{Source="""
local a=Instance.new("Part",workspace);local b=Instance.new("Part",workspace)
local seen=0;local cframeSeen=0;local rotationSeen=0;local expectedA,expectedB=10,20;local callbackFailure=false
for _,p in ipairs({a,b}) do
 p:GetPropertyChangedSignal("Position"):Connect(function()
  seen=seen+1;if a.Position.X~=expectedA or b.Position.X~=expectedB then callbackFailure=true end
 end)
 p:GetPropertyChangedSignal("CFrame"):Connect(function() cframeSeen=cframeSeen+1;if a.CFrame.Position.X~=expectedA or b.CFrame.Position.X~=expectedB then callbackFailure=true end end)
 p:GetPropertyChangedSignal("Rotation"):Connect(function() rotationSeen=rotationSeen+1 end)
end
workspace:BulkMoveTo({a,b},{CFrame.new(10,0,0),CFrame.new(20,0,0)},Enum.BulkMoveMode.FireAllEvents)
assert(a.Position.X==10 and b.Position.X==20 and seen==2 and cframeSeen==2 and rotationSeen==2 and not callbackFailure,"all events "..seen.."/"..cframeSeen)
seen=0;cframeSeen=0;rotationSeen=0;expectedA=30;expectedB=40
workspace:BulkMoveTo({a,b},{CFrame.new(30,0,0),CFrame.new(40,0,0)},Enum.BulkMoveMode.FireCFrameChanged)
assert(seen==0 and cframeSeen==2 and rotationSeen==0 and not callbackFailure and a.Position.X==30 and b.Position.X==40,"cframe only "..seen.."/"..cframeSeen)
local ok=pcall(function() workspace:BulkMoveTo({a,b},{CFrame.new(50,0,0)}) end);assert(not ok and a.Position.X==30 and b.Position.X==40,"invalid no partial")
local function unchanged(f)
 assert(not pcall(f) and a.Position.X==30 and b.Position.X==40 and cframeSeen==2 and seen==0)
end
unchanged(function() workspace:BulkMoveTo({[1]=a,[3]=b},{[1]=CFrame.new(5,0,0),[3]=CFrame.new(9,0,0)}) end)
unchanged(function() workspace:BulkMoveTo({a,b,extra=a},{CFrame.new(),CFrame.new()}) end)
unchanged(function() workspace:BulkMoveTo({a,a},{CFrame.new(),CFrame.new()}) end)
unchanged(function() workspace:BulkMoveTo({a,b},{CFrame.new(),Vector3.zero}) end)
unchanged(function() workspace:BulkMoveTo({a,b},{CFrame.new(),CFrame.new(1000001,0,0)}) end)
unchanged(function() workspace:BulkMoveTo({a,b},{CFrame.new(),CFrame.new()},"wrong") end)
local viewport=Instance.new("ViewportFrame",game.StarterGui.ScreenGui)
local world=Instance.new("WorldModel",viewport)
local w=Instance.new("Part",world)
unchanged(function() workspace:BulkMoveTo({a,w},{CFrame.new(),CFrame.new()}) end)
unchanged(function() world:BulkMoveTo({w,a},{CFrame.new(),CFrame.new()}) end)
world:BulkMoveTo({w},{CFrame.new(4,5,6)})
assert(w.CFrame.Position==Vector3.new(4,5,6))
local stale=Instance.new("Part",workspace);stale:Destroy()
unchanged(function() workspace:BulkMoveTo({a,stale},{CFrame.new(),CFrame.new()}) end)
workspace:BulkMoveTo({}, {})
assert(cframeSeen==2 and not callbackFailure)
print("BULK_MOVE_TO_EXACT_OK")
"""};scene.Scripts.Add(lua);var logs=new List<string>();var runtime=new LuaXRuntime(scene,output:logs.Add);runtime.Run(lua.Id);runtime.Update();if(!logs.Contains("BULK_MOVE_TO_EXACT_OK"))throw new Exception(string.Join("\n",logs));Console.WriteLine("BULK_MOVE_TO_EXACT_OK");
