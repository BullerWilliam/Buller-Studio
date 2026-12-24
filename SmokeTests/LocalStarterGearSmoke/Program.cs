using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var one=new SceneNode{Type="Player",Name="LocalPlayer"};
var two=new SceneNode{Type="Player",Name="OtherPlayer"};
scene.Players.Children.AddRange([one,two]);
var shared=new SceneNode{Type="Tool",Name="SharedTool"};
var scriptNode=new SceneNode{Type="LocalScript",Name="Boot"};
var sharedTarget=new SceneNode{Type="Tool",Name="SharedTarget"};
shared.Children.Add(new SceneNode{Type="ObjectValue",Name="CrossRef",ObjectValueId=sharedTarget.Id});
shared.Children.Add(scriptNode);scene.StarterPack.Children.AddRange([shared,sharedTarget]);
scene.Scripts.Add(new GameScript{Id=scriptNode.Id,Name=scriptNode.Name,Source="print('INVENTORY_TEMPLATE_SCRIPT_OK')"});
var author=new GameScript{Name="InventoryAuthor",Source="""
    local p=game.Players.LocalPlayer
    local q=game.Players.OtherPlayer
    assert(p.StarterGear and p.StarterGear:IsA("StarterGear") and p.StarterGear.Loaded,"automatic StarterGear")
    assert(p.Backpack and p.Backpack:IsA("Backpack") and q.StarterGear and q.Backpack and p.StarterGear~=q.StarterGear)
    local blank=Instance.new("StarterGear"); assert(blank and not blank.Loaded); blank:SetProperty("Parent",p); assert(blank.Parent==nil)
    local bag=Instance.new("Backpack"); assert(bag and bag:IsA("Backpack")); bag:SetProperty("Parent",p); assert(bag.Parent==nil)
    assert(not pcall(function() p.StarterGear.Loaded=false end))
    local special=Instance.new("Tool",p.StarterGear);special.Name="Personal"
    local handle=Instance.new("Part",special);handle.Name="Handle"
    local ref=Instance.new("ObjectValue",special);ref.Name="Reference";ref.Value=handle
    local other=Instance.new("Tool",q.StarterGear);other.Name="OtherOnly"
    local excluded=Instance.new("Tool",p.StarterGear);excluded.Name="Excluded";excluded.Archivable=false
    local transient=Instance.new("Tool",p.Backpack);transient.Name="Transient"
    local oldBag=p.Backpack
    assert(p.StarterGear.Personal==special and p.Backpack.Personal==nil,"templates not immediate inventory")
    print("LOCAL_STARTER_GEAR_AUTHORING_OK")
    task.wait()
    assert(p.Backpack~=oldBag and oldBag.Parent==nil and p.Backpack.Transient==nil)
    assert(p.Backpack.SharedTool and p.Backpack.Personal and p.Backpack.Personal~=special and p.Backpack.Excluded==nil)
    assert(p.Backpack.Personal.Reference.Value==p.Backpack.Personal.Handle and special.Reference.Value==handle)
    assert(p.Backpack.SharedTool.CrossRef.Value==p.Backpack.SharedTarget and q.Backpack.SharedTool.CrossRef.Value==q.Backpack.SharedTarget and p.Backpack.SharedTarget~=q.Backpack.SharedTarget)

    assert(q.Backpack.OtherOnly and q.Backpack.SharedTool and q.Backpack.Personal==nil and p.Backpack.OtherOnly==nil)
    p.Backpack.Personal.Name="Changed";assert(p.StarterGear.Personal==special)
    print("LOCAL_STARTER_GEAR_RESPAWN_OK")
    """};
scene.Scripts.Add(author);
var logs=new List<string>();var runtime=new LuaXRuntime(scene,output:logs.Add);runtime.Run(author.Id);
if(!logs.Contains("LOCAL_STARTER_GEAR_AUTHORING_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_STARTER_GEAR_AUTHORING_OK");
var first=runtime.ResetLocalPlayerBackpack(one);var second=runtime.ResetLocalPlayerBackpack(two);
if(first is null||second is null||ReferenceEquals(first,second))throw new Exception("Managed reset did not produce separate inventories.");
for(int i=0;i<8;i++)runtime.Update(.025f);
if(!logs.Contains("LOCAL_STARTER_GEAR_RESPAWN_OK")||logs.Count(s=>s=="INVENTORY_TEMPLATE_SCRIPT_OK")!=2)throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_STARTER_GEAR_RESPAWN_OK");
var scriptsCount=scene.Scripts.Count;
var previous=first.Id;
logs.Clear();
var newer=runtime.ResetLocalPlayerBackpack(one);
for(int i=0;i<6;i++)runtime.Update(.025f);
if(newer is null||newer.Id==previous||newer.Children.All(n=>n.Name!="Personal")||newer.Children.Any(n=>n.Name is "Changed" or "Transient" or "Excluded")||
    one.Children.Count(n=>n.Type=="Backpack")!=1||scene.Scripts.Count!=scriptsCount||logs.Count(s=>s=="INVENTORY_TEMPLATE_SCRIPT_OK")!=1)
    throw new Exception("Repeated respawn preserves templates and does not leak scripts.");
Console.WriteLine("LOCAL_STARTER_GEAR_REPEAT_OK");
var initial=new GameProject();
var initialCharacter=new SceneNode{Type="Model",Name="SpawnedCharacter"};initial.Workspace.Children.Add(initialCharacter);
var initialPlayer=new SceneNode{Type="Player",Name="LocalPlayer",Character=initialCharacter.Id};
var ownGear=new SceneNode{Type="StarterGear",Name="StarterGear",Children=[new SceneNode{Type="Tool",Name="InitialPersonal"}]};
initialPlayer.Children.Add(ownGear);initial.Players.Children.Add(initialPlayer);
initial.StarterPack.Children.Add(new SceneNode{Type="Tool",Name="InitialShared"});
var initialCheck=new GameScript{Name="InitialInventory",Source="""
    local p=game.Players.LocalPlayer
    assert(p.Character==workspace.SpawnedCharacter and p.StarterGear.Loaded and p.Backpack.InitialShared and p.Backpack.InitialPersonal)
    assert(p.Backpack.InitialPersonal~=p.StarterGear.InitialPersonal)
    print("LOCAL_STARTER_GEAR_INITIAL_OK")
    """};
initial.Scripts.Add(initialCheck);logs.Clear();var bootRuntime=new LuaXRuntime(initial,output:logs.Add);bootRuntime.Run(initialCheck.Id);
if(!logs.SequenceEqual(["LOCAL_STARTER_GEAR_INITIAL_OK","InitialInventory finished."]))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_STARTER_GEAR_INITIAL_OK");
var externalCharacter=new SceneNode{Type="Model",Name="ExternalCharacter"};initial.Workspace.Children.Add(externalCharacter);bootRuntime.RegisterExternalSubtree(externalCharacter);
var external=new SceneNode{Type="Player",Name="ExternalPlayer",Character=externalCharacter.Id,Children=[new SceneNode{Type="StarterGear",Name="StarterGear",Children=[new SceneNode{Type="Tool",Name="ExternalPersonal"}]}]};
initial.Players.Children.Add(external);bootRuntime.RegisterExternalSubtree(external);
var assertExternal=new GameScript{Name="ExternalInventory",Source="""
    local p=game.Players.ExternalPlayer
    assert(p.Character==workspace.ExternalCharacter and p.StarterGear.Loaded and p.Backpack.InitialShared and p.Backpack.ExternalPersonal)
    assert(p.Backpack.InitialPersonal==nil and game.Players.LocalPlayer.Backpack.ExternalPersonal==nil)
    print("LOCAL_STARTER_GEAR_EXTERNAL_OK")
    """};
initial.Scripts.Add(assertExternal);logs.Clear();bootRuntime.Run(assertExternal.Id);
if(!logs.SequenceEqual(["LOCAL_STARTER_GEAR_EXTERNAL_OK","ExternalInventory finished."]))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_STARTER_GEAR_EXTERNAL_OK");
