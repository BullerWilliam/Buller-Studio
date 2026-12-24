using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var lua=new GameScript {Source="""
    assert(type(workspace.QueryDescendants)=="function","QueryDescendants absent")
    local model=Instance.new("Model",workspace); model.Name="Orchard"; model:AddTag("Tree")
    local a=Instance.new("Part",model); a.Name="Apple"; a.Anchored=true; a:AddTag("Red"); a:SetAttribute("Score",4); a:SetAttribute("Flavor","Fuji")
    local folder=Instance.new("Folder",model); folder.Name="Leaves"
    local b=Instance.new("Part",folder); b.Name="Pear"; b.Anchored=false; b:AddTag("Red"); b:SetAttribute("Score",4); b:SetAttribute("Flavor","Green Pear")
    local c=Instance.new("Part",workspace); c.Name="Apple"; c.Anchored=true; c:AddTag("Blue"); c:SetAttribute("Score",4)
    local outside=Instance.new("Part"); outside.Name="Apple"; outside:AddTag("Red")
    local function expect(query, expected, root)
        local found=(root or workspace):QueryDescendants(query)
        assert(#found==#expected,"count for "..query..": "..#found)
        local seen={}
        for _,object in ipairs(found) do seen[object]=(seen[object] or 0)+1 end
        for _,object in ipairs(expected) do assert(seen[object]==1,"missing/duplicate "..object.Name.." for "..query) end
    end
    expect("Model.Tree > BasePart.Red[Anchored = true][$Score = 4]",{a})
    expect("Model.Tree >> Part.Red[$Score]",{a,b})
    expect("> Part#Apple[Anchored=true]",{c})
    expect("Part#Apple, .Red, Part[$Flavor = Fuji]",{a,b,c})
    expect("[$Flavor = 'Green Pear']",{b})
    expect("Part[$Flavor = \"Green Pear\"]",{b})
    expect("[$Score = 4]",{a,b,c})
    expect("[$Score = '4']",{})
    expect("Part",{a,b},model)
    expect("> Part",{a},model)
    expect(".Red",{a,b},model)
    expect("Part[Anchored=false]",{b})
    expect("Folder[Anchored=false]",{})
    expect("#NoSuchName",{})
    a:SetAttribute("Score",nil)
    a:RemoveTag("Red")
    expect("[$Score]",{b,c})
    expect(".Red",{b})
    b.Parent=nil
    expect(".Red",{})
    b.Parent=model
    expect("Model > .Red",{b})
    b:Destroy()
    expect(".Red",{})
    assert(not pcall(workspace.QueryDescendants,workspace,""))
    assert(not pcall(workspace.QueryDescendants,workspace,"Part >"))
    assert(not pcall(workspace.QueryDescendants,workspace,"Part,"))
    assert(not pcall(workspace.QueryDescendants,workspace,"Part:unsupported(.Red)"))
    assert(not pcall(workspace.QueryDescendants,workspace,"[$Score = nil]"))
    print("QUERY_DESCENDANTS_OK")
    """};
scene.Scripts.Add(lua);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene, output: logs.Add);
runtime.Run(lua.Id);
if (!logs.Contains("QUERY_DESCENDANTS_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("QUERY_DESCENDANTS_OK");
