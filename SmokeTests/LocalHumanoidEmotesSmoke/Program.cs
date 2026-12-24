using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
Run(scene,"""
    local d=Instance.new("HumanoidDescription",game.ServerStorage);d.Name="Description"
    local n,e=0,0
    local c=d.EmotesChanged:Connect(function(value)
        n=n+1
        if value.Wave then value.Wave[1]=1 end
    end)
    local observer=d.EmotesChanged:Connect(function(value)
        if value.Wave then assert(value.Wave[1]==9007199254740991,"independent signal snapshot") end
    end)
    local ec=d.EquippedEmotesChanged:Connect(function(value)
        e=e+1
        if value[1] then value[1].Name="not stored" end
    end)
    assert(typeof(c)=="RBXScriptConnection" and c.Connected)
    d:AddEmote("Wave",9007199254740991)
    d:AddEmote("Wave",9007199254740991)
    d:AddEmote("Wave",34)
    assert(n==3 and #d:GetEmotes().Wave==2,"duplicate AddEmote still signals")
    local map=d:GetEmotes();map.Wave[1]=7
    assert(d:GetEmotes().Wave[1]==9007199254740991)
    local input={Wave={9007199254740991,34},Dance={56},["Danish ø"]={78}}
    d:SetEmotes(input)
    input.Dance[1]=7
    assert(d:GetEmotes().Dance[1]==56 and n==4)
    d:SetEquippedEmotes({"Wave","Dance"})
    local slots=d:GetEquippedEmotes()
    assert(#slots==2 and slots[1].Slot==1 and slots[1].Name=="Wave" and slots[2].Slot==2 and e==1)
    slots[1].Name="no";assert(d:GetEquippedEmotes()[1].Name=="Wave")
    d:SetEquippedEmotes({{Name="Dance",Slot=8,Id=56},{Name="Wave",Slot=3,Id=34}})
    slots=d:GetEquippedEmotes()
    assert(slots[1].Slot==8 and slots[2].Slot==3 and slots[2].Id==34 and e==2)
    assert(not pcall(function() d:SetEquippedEmotes({{Name="Wave",Slot=1,Id=999}}) end))
    assert(not pcall(function() d:SetEquippedEmotes({{Name="Wave",Slot=1},{Name="Dance",Slot=1}}) end))
    assert(not pcall(function() d:SetEquippedEmotes({"missing"}) end))
    assert(not pcall(function() d:SetEmotes({Wave={}}) end))
    assert(not pcall(function() d:SetEmotes({Wave={1.5}}) end))
    assert(not pcall(function() d:SetEmotes({Wave={[1]=2,[3]=4}}) end))
    assert(not pcall(function() d:AddEmote("bad",9007199254740992) end))
    assert(n==4 and e==2 and #d:GetEquippedEmotes()==2 and d:GetEmotes().Dance[1]==56,"invalid changes atomic")
    d:RemoveEmote("missing");assert(n==4)
    d:RemoveEmote("Dance");assert(n==5 and e==3 and #d:GetEquippedEmotes()==1 and d:GetEmotes().Dance==nil)
    local copy=d:Clone();copy.Name="Copy";copy:SetProperty("Parent",game.ServerStorage)
    copy:RemoveEmote("Wave")
    assert(#copy:GetEquippedEmotes()==0 and #d:GetEquippedEmotes()==1 and d:GetEmotes().Wave[2]==34)
    observer:Disconnect();c:Disconnect()
    d:SetEmotes(d:GetEmotes());assert(n==5)
    d:SetEquippedEmotes(d:GetEquippedEmotes());assert(e==4)
    local temp=d:Clone();local stale=temp.EmotesChanged:Connect(function() error("destroyed signal") end);temp:Destroy()
    assert(not stale.Connected and temp.EmotesChanged:Connect(function() end)==nil)
    print("LOCAL_HUMANOID_EMOTES_OK")
    ""","LOCAL_HUMANOID_EMOTES_OK");
var restored=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;GameProjectStore.EnsureProject(restored);
Run(restored,"""
    local d=game.ServerStorage.Description
    assert(d:GetEmotes().Wave[1]==9007199254740991 and d:GetEmotes()["Danish ø"][1]==78)
    local slot=d:GetEquippedEmotes()[1]
    assert(slot.Name=="Wave" and slot.Slot==3 and slot.Id==34)
    assert(game.ServerStorage.Copy:GetEmotes().Wave==nil and #game.ServerStorage.Copy:GetEquippedEmotes()==0)
    d:SetEmotes({});assert(next(d:GetEmotes())==nil and #d:GetEquippedEmotes()==0)
    print("LOCAL_HUMANOID_EMOTES_RELOAD_OK")
    ""","LOCAL_HUMANOID_EMOTES_RELOAD_OK");
Run(new GameProject(),"""
    local d=Instance.new("HumanoidDescription")
    local called=0
    d.EmotesChanged:Connect(function()
        called=called+1
        assert(not pcall(function() d:AddEmote("Reentrant",1) end))
    end)
    local ids={}
    for i=1,32 do ids[i]=i end
    d:SetEmotes({Bounded=ids})
    assert(#d:GetEmotes().Bounded==32 and called==1)
    assert(not pcall(function() d:AddEmote("Bounded",33) end))
    local oversized={}
    for i=1,129 do oversized["Emote"..i]={i} end
    assert(not pcall(function() d:SetEmotes(oversized) end))
    local tooMany={}
    for i=1,9 do tooMany[i]="Bounded" end
    assert(not pcall(function() d:SetEquippedEmotes(tooMany) end))
    assert(called==1 and #d:GetEmotes().Bounded==32 and #d:GetEquippedEmotes()==0)
    print("LOCAL_HUMANOID_EMOTES_LIMITS_OK")
    ""","LOCAL_HUMANOID_EMOTES_LIMITS_OK");
var malformed=new GameProject();
malformed.ServerStorage.Children.Add(new SceneNode{Type="HumanoidDescription",Name="Malformed",HumanoidDescription=new HumanoidDescriptionData
{
    Emotes=new(){{"Good",[1,1,-1,long.MaxValue,2]},{"Invalid",[0]}},
    EquippedEmotes=[new(2,"Good",2),new(2,"Good",1),new(3,"Missing",1),new(9,"Good",1)]
}});
GameProjectStore.EnsureProject(malformed);
Run(malformed,"""
    local d=game.ServerStorage.Malformed
    local emotes=d:GetEmotes();assert(#emotes.Good==2 and emotes.Good[1]==1 and emotes.Good[2]==2 and emotes.Invalid==nil)
    local slots=d:GetEquippedEmotes();assert(#slots==1 and slots[1].Slot==2 and slots[1].Id==2)
    print("LOCAL_HUMANOID_EMOTES_NORMALIZE_OK")
    ""","LOCAL_HUMANOID_EMOTES_NORMALIZE_OK");
static void Run(GameProject scene,string source,string sentinel)
{
    scene.Scripts.Clear();var script=new GameScript{Source=source};scene.Scripts.Add(script);var logs=new List<string>();
    new LuaXRuntime(scene,output:logs.Add).Run(script.Id);
    if(!logs.SequenceEqual([sentinel,$"{script.Name} finished."]))throw new Exception(string.Join(Environment.NewLine,logs));
    Console.WriteLine(sentinel);
}
