using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var script = new GameScript { Source = """
    local function close(a,b) return math.abs(a-b) < .001 end
    local function vec(v,x,y,z) assert(close(v.X,x) and close(v.Y,y) and close(v.Z,z)) end
    local model = Instance.new("Model", workspace)
    local main = Instance.new("Part", model)
    main:SetProperty("Size",Vector3.new(2,4,6))
    main:SetProperty("Position",Vector3.new(10,20,30))
    main:SetProperty("Rotation",Vector3.new(0,90,0))
    local pivot = main:GetPivot()
    vec(pivot.Position,10,20,30)
    vec(pivot.RightVector,0,0,-1)
    local second = Instance.new("Part",model)
    second:SetProperty("Size",Vector3.new(2,4,6))
    second:SetProperty("Position",Vector3.new(10,20,24))
    second:SetProperty("Rotation",Vector3.new(0,90,0))
    pivot = model:GetPivot()
    vec(pivot.Position,10,20,27)
    vec(pivot.RightVector,1,0,0)
    model:SetProperty("PrimaryPart",main)
    pivot = model:GetPivot()
    vec(pivot.Position,10,20,30)
    vec(pivot.RightVector,0,0,-1)
    main:SetProperty("Position",Vector3.new(15,20,30))
    vec(model:GetPivot().Position,15,20,30)
    local named = Instance.new("Folder",model)
    named:SetProperty("Name","GetPivot")
    assert(model:FindFirstChild("GetPivot") == named)
    vec(model:GetPivot().Position,15,20,30)
    local empty = Instance.new("Model",workspace)
    empty:MoveTo(Vector3.new(5,6,7))
    vec(empty:GetPivot().Position,5,6,7)
    print("INSTANCE_PIVOT_OK")
    """ };
scene.Scripts.Add(script);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(script.Id);
if (!logs.Contains("INSTANCE_PIVOT_OK"))
    throw new Exception(string.Join(Environment.NewLine, logs));
