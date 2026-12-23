using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var script = new GameScript { Source = """
    local function close(a,b) return math.abs(a-b) < .001 end
    local function vec(v,x,y,z) assert(close(v.X,x) and close(v.Y,y) and close(v.Z,z)) end
    local model = Instance.new("Model", workspace)
    local empty, emptySize = model:GetBoundingBox()
    vec(emptySize,0,0,0)
    local main = Instance.new("Part", model)
    main:SetProperty("Size",Vector3.new(2,4,6))
    main:SetProperty("Position",Vector3.new(10,20,30))
    main:SetProperty("Rotation",Vector3.new(0,90,0))
    local box,size = model:GetBoundingBox()
    vec(box.Position,10,20,30)
    vec(size,6,4,2)
    model:SetProperty("PrimaryPart",main)
    box,size = model:GetBoundingBox()
    vec(size,2,4,6)
    vec(box.RightVector,0,0,-1)
    local sub = Instance.new("Model", model)
    local second = Instance.new("Part", sub)
    second:SetProperty("Size",Vector3.new(2,4,6))
    second:SetProperty("Position",Vector3.new(10,20,24))
    second:SetProperty("Rotation",Vector3.new(0,90,0))
    box,size = model:GetBoundingBox()
    vec(box.Position,10,20,27)
    vec(size,8,4,6)
    vec(model:GetExtentsSize(),8,4,6)
    local named = Instance.new("Folder",model)
    named:SetProperty("Name","GetBoundingBox")
    assert(model:FindFirstChild("GetBoundingBox") == named)
    box,size = model:GetBoundingBox()
    vec(size,8,4,6)
    print("MODEL_BOUNDING_BOX_OK")
    """ };
scene.Scripts.Add(script);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(script.Id);
if (!logs.Contains("MODEL_BOUNDING_BOX_OK"))
    throw new Exception(string.Join(Environment.NewLine, logs));
