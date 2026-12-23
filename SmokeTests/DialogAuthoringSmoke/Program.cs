using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
Run(scene, """
    local npc=Instance.new("Part", workspace); npc.Name="NPC"
    local dialog=Instance.new("Dialog", npc)
    assert(dialog and dialog.Parent==npc, "create and parent dialog")
    local choice=Instance.new("DialogChoice", dialog)
    local followup=Instance.new("DialogChoice", choice)
    assert(choice and followup and choice.Parent==dialog and followup.Parent==choice)
    assert(dialog:IsA("Dialog") and choice:IsA("DialogChoice") and choice:IsA("Instance"))
    assert(dialog.BehaviorType==Enum.DialogBehaviorType.SinglePlayer and dialog.ConversationDistance==25)
    assert(dialog.TriggerDistance==0 and dialog.TriggerOffset.X==0 and dialog.InitialPrompt=="")
    local changes=0
    dialog:GetPropertyChangedSignal("InitialPrompt"):Connect(function() changes=changes+1 end)
    dialog.InitialPrompt="Hello!"
    dialog.InitialPrompt="Hello!"
    assert(changes==1)
    dialog.GoodbyeChoiceActive=false
    dialog.GoodbyeDialog="Bye!"
    dialog.BehaviorType=Enum.DialogBehaviorType.MultiplePlayers
    dialog.Purpose=Enum.DialogPurpose.Shop
    dialog.Tone=Enum.DialogTone.Friendly
    dialog.ConversationDistance=35
    dialog.TriggerDistance=999
    dialog.TriggerOffset=Vector3.new(0,3,-2)
    assert(dialog.TriggerDistance==400 and dialog.TriggerOffset.Y==3 and dialog.TriggerOffset.Z==-2)
    assert(not pcall(function() dialog.InitialPrompt=1 end))
    assert(not pcall(function() dialog.Purpose="Invalid" end))
    assert(not pcall(function() dialog.TriggerOffset={X=1,Y=2,Z=3} end))
    assert(dialog.InitialPrompt=="Hello!" and dialog.Purpose==Enum.DialogPurpose.Shop)
    choice.UserDialog="Buy"
    choice.ResponseDialog="What would you like?"
    choice.GoodbyeChoiceActive=true
    choice.GoodbyeDialog="Never mind"
    followup.UserDialog="Potion"; followup.ResponseDialog="Here you go"
    assert(choice.UserDialog=="Buy" and followup.ResponseDialog=="Here you go")
    local clone=npc:Clone()
    clone.Name="NPCClone"; clone.Parent=workspace
    assert(clone.Dialog.DialogChoice.DialogChoice.UserDialog=="Potion")
    clone.Dialog.DialogChoice.UserDialog="Sell"
    assert(choice.UserDialog=="Buy")
    print("DIALOG_AUTHORING_OK")
    """, "DIALOG_AUTHORING_OK");
var restored = JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene, GameProjectStore.JsonOptions), GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
var npc = restored.Workspace.Children.Single(node => node.Name == "NPC");
var dialogNode = npc.Children.Single(node => node.Type == "Dialog");
var choiceNode = dialogNode.Children.Single(node => node.Type == "DialogChoice");
if (GameProjectStore.CanParentNode(restored, dialogNode, restored.Workspace) ||
    GameProjectStore.CanParentNode(restored, choiceNode, npc) ||
    GameProjectStore.CanParentNode(restored, new SceneNode { Type = "Part" }, dialogNode) ||
    !GameProjectStore.CanParentDetachedNode(new SceneNode { Type = "DialogChoice" }, new SceneNode { Type = "Dialog" }))
    throw new Exception("Dialog tree parenting validation failed.");

Run(restored, """
    local dialog=workspace.NPC.Dialog
    local clone=workspace.NPCClone.Dialog
    assert(dialog.InitialPrompt=="Hello!" and dialog.GoodbyeDialog=="Bye!" and dialog.GoodbyeChoiceActive==false)
    assert(dialog.BehaviorType==Enum.DialogBehaviorType.MultiplePlayers and dialog.Purpose==Enum.DialogPurpose.Shop and dialog.Tone==Enum.DialogTone.Friendly)
    assert(dialog.ConversationDistance==35 and dialog.TriggerDistance==400 and dialog.TriggerOffset.Z==-2)
    assert(dialog.DialogChoice.DialogChoice.ResponseDialog=="Here you go" and clone.DialogChoice.UserDialog=="Sell")
    print("DIALOG_RELOAD_OK")
    """, "DIALOG_RELOAD_OK");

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
