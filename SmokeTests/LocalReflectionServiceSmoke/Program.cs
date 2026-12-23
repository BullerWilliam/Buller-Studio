using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var lua=new GameScript {Source="""
    local service=game:GetService("ReflectionService")
    assert(service==game.ReflectionService and service==game:FindService("ReflectionService"))
    assert(typeof(service)=="ReflectionService" and service:IsA("Instance"))
    local part=service:GetClass("Part")
    assert(part.Name=="Part" and part.Serialized and part.Superclass=="FormFactorPart")
    assert(part.Display.Category=="General")
    assert(service:GetClass("Part",{ExcludeDisplay=true}).Display==nil)
    local classes=service:GetClasses()
    local names={}
    for _,class in ipairs(classes) do
        assert(not names[class.Name],"duplicate")
        names[class.Name]=class
    end
    assert(names.Part and names.BasePart and names.Model and names.ReflectionService and names.StarterGui and names.DataModel)
    assert(not names.Gui and not names.MarketplaceService)
    assert(service:GetClass("MarketplaceService")==nil and service:GetClass("UnknownClass")==nil)
    assert(service:GetClass("TextLabel",{IsA="BasePart"})==nil)
    local allParts=service:GetClasses({IsA="BasePart",ExcludeDisplay=true})
    local filtered={}
    for _,entry in ipairs(allParts) do filtered[entry.Name]=true; assert(entry.Display==nil) end
    assert(filtered.Part and filtered.MeshPart and filtered.BasePart and not filtered.TextLabel)
    assert(service:GetClass("Object").Superclass==nil)
    local parent=service:GetClass(part.Superclass)
    assert(table.find(parent.Subclasses,"Part"))
    assert(not pcall(function() service:GetClasses({Security={}}) end))
    assert(not pcall(function() service:GetClasses({ExcludeDisplay=5}) end))
    assert(not pcall(function() service:GetClass("Part",{Unknown=true}) end))
    assert(not pcall(function() part.Name="wrong" end))
    assert(service:GetClass("Part").Name=="Part")
    print("LOCAL_REFLECTION_SERVICE_OK")
    """};
var expected=string.Join(",",LuaXRuntime.CreatableClassNames.Select(name=>System.Text.Json.JsonSerializer.Serialize(name)));
lua.Source=lua.Source.Replace("""print("LOCAL_REFLECTION_SERVICE_OK")""",
    "for _,name in ipairs({"+expected+"""}) do assert(service:GetClass(name)~=nil, name) end; print("LOCAL_REFLECTION_SERVICE_OK")""");
scene.Scripts.Add(lua);
var logs=new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.SequenceEqual(["LOCAL_REFLECTION_SERVICE_OK",$"{lua.Name} finished."])) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_REFLECTION_SERVICE_OK");
