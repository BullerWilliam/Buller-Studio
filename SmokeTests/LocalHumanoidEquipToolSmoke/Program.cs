using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var one=new SceneNode{Type="Model",Name="One"};
var two=new SceneNode{Type="Model",Name="Two"};
var npc=new SceneNode{Type="Model",Name="Npc"};
one.Children.Add(new SceneNode{Type="Humanoid",Name="Humanoid"});
two.Children.Add(new SceneNode{Type="Humanoid",Name="Humanoid"});
npc.Children.Add(new SceneNode{Type="Humanoid",Name="Humanoid"});
scene.Workspace.Children.AddRange([one,two,npc]);
var player=new SceneNode{Type="Player",Name="LocalPlayer",Character=one.Id};
var player2=new SceneNode{Type="Player",Name="OtherPlayer",Character=two.Id};
scene.Players.Children.AddRange([player,player2]);
var author=new GameScript{Name="Equip",Source="""
    local p=game.Players.LocalPlayer
    local q=game.Players.OtherPlayer
    local h=workspace.One.Humanoid
    local h2=workspace.Two.Humanoid
    local a=Instance.new("Tool",p.Backpack); a.Name="A"; a.RequiresHandle=false
    local b=Instance.new("Tool",p.Backpack); b.Name="B"; b:SetProperty("RequiresHandle",false)
    local broken=Instance.new("Tool",p.Backpack); broken.Name="Broken"
    local other=Instance.new("Tool",q.Backpack); other:SetProperty("RequiresHandle",false)
    local events={}
    local function on(tool,id)
        tool.Equipped:Connect(function() table.insert(events,id.."E") end)
        tool.Unequipped:Connect(function() table.insert(events,id.."U") end)
        tool.Activated:Connect(function() table.insert(events,id.."A") end)
        tool.Deactivated:Connect(function() table.insert(events,id.."D") end)
    end
    on(a,"a");on(b,"b");on(broken,"x");on(other,"o")
    h:EquipTool(a)
    assert(a.Parent==workspace.One and #events==1 and events[1]=="aE","equip and event")
    a:Activate();a:Activate()
    assert(table.concat(events,",")=="aE,aA")
    h:EquipTool(b)
    assert(a.Parent==p.Backpack and b.Parent==workspace.One and table.concat(events,",")=="aE,aA,aD,aU,bE","switch and deactivation")
    h:EquipTool(b)
    assert(#events==5,"same tool idempotent")
    h2:EquipTool(other)
    assert(other.Parent==workspace.Two and b.Parent==workspace.One and events[6]=="oE")
    h:EquipTool(broken)
    broken:Activate()
    assert(broken.Parent==workspace.One and b.Parent==p.Backpack and #events==7 and events[7]=="bU","handleless requires handle not functional")
    h:UnequipTools()
    h:UnequipTools()
    assert(broken.Parent==p.Backpack and #events==7)
    h2:UnequipTools()
    assert(other.Parent==q.Backpack and events[8]=="oU")
    assert(not pcall(function() h:EquipTool(Instance.new("Part")) end))
    b:Destroy()
    assert(not pcall(function() h:EquipTool(b) end))
    local npcTool=Instance.new("Tool",workspace);npcTool:SetProperty("RequiresHandle",false)
    workspace.Npc.Humanoid:EquipTool(npcTool)
    assert(npcTool.Parent==workspace.Npc)
    workspace.Npc.Humanoid:UnequipTools()
    assert(npcTool.Parent==workspace.Npc,"NPC has no backpack")
    local handled=Instance.new("Tool",p.Backpack)
    local handle=Instance.new("Part",handled);handle.Name="Handle"
    local ec,ac,dc,uc,parents=0,0,0,0,0
    handled.Equipped:Connect(function() ec=ec+1 end)
    handled.Activated:Connect(function() ac=ac+1 end)
    handled.Deactivated:Connect(function() dc=dc+1 end)
    handled.Unequipped:Connect(function() uc=uc+1 end)
    handled:GetPropertyChangedSignal("Parent"):Connect(function() parents=parents+1 end)
    h:EquipTool(handled);handled:Activate()
    assert(ec==1 and ac==1 and parents==1,"ordinary handle name and parent signal")
    handled:SetProperty("Parent",p.Backpack); handled:Activate()
    assert(ac==1 and dc==1 and uc==1,"stale activation rejected")
    h:EquipTool(handled);handled:Activate();handle:Destroy();handled:Activate()
    assert(ec==2 and ac==2 and dc==2 and uc==2,"destroyed handle no activation")
    h:UnequipTools()
    assert(handled.Parent==p.Backpack)
    local nestedCalls=0
    a.Equipped:Connect(function()
        h:UnequipTools()
        nestedCalls=nestedCalls+1
    end)
    h:EquipTool(a)
    assert(a.Parent==workspace.One and nestedCalls==1,"reentrant self-unequip guarded")
    print("LOCAL_HUMANOID_EQUIP_OK")
    task.wait()
    assert(a.Parent==p.Backpack and events[#events]=="aU")
    print("LOCAL_HUMANOID_HOST_UNEQUIP_OK")
    """};
scene.Scripts.Add(author);
var logs=new List<string>();var runtime=new LuaXRuntime(scene,output:logs.Add);runtime.Run(author.Id);
if(!logs.SequenceEqual(["LOCAL_HUMANOID_EQUIP_OK"]))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_HUMANOID_EQUIP_OK");
var a=one.Children.Single(n=>n.Type=="Tool"&&n.Name=="A");
if(!ReferenceEquals(runtime.GetEquippedHumanoidTool(one),a)||!runtime.UnequipHumanoidTools(one.Children.Single(n=>n.Type=="Humanoid")))
    throw new Exception("Host runtime cannot reconcile actual equipped tool.");
for(int i=0;i<4;i++)runtime.Update(.025f);
if(!logs.Contains("LOCAL_HUMANOID_HOST_UNEQUIP_OK")||runtime.GetEquippedHumanoidTool(one) is not null)throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_HUMANOID_HOST_UNEQUIP_OK");
