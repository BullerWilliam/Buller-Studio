using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source = """
    local function vec(v,x,y,z) assert(math.abs(v.X-x)<.001 and math.abs(v.Y-y)<.001 and math.abs(v.Z-z)<.001) end
    local model = Instance.new("Model", workspace)
    local main = Instance.new("Part", model)
    main:SetProperty("Position",Vector3.new(10,20,30))
    main:SetProperty("Rotation",Vector3.new(0,90,0))
    model:SetProperty("PrimaryPart",main)
    local nested = Instance.new("Model",model)
    local second = Instance.new("Part",nested)
    second:SetProperty("Position",Vector3.new(10,20,24))
    local named = Instance.new("Folder",model)
    named:SetProperty("Name","TranslateBy")
    assert(model:FindFirstChild("TranslateBy")==named)
    model:TranslateBy(Vector3.new(2,-4,8))
    vec(main:GetProperty("Position"),12,16,38)
    vec(second:GetProperty("Position"),12,16,32)
    vec(model:GetPivot().Position,12,16,38)
    vec(main:GetProperty("Rotation"),0,90,0)
    model:TranslateBy(Vector3.new(-2,4,-8))
    vec(main:GetProperty("Position"),10,20,30)
    vec(second:GetProperty("Position"),10,20,24)
    second.Position = Vector3.new(10,20,20)
    model:TranslateBy(Vector3.new(1,0,0))
    vec(second:GetProperty("Position"),11,20,20)
    model:TranslateBy(Vector3.new(-1,0,0))
    model:TranslateBy(Vector2.new(1,2))
    vec(main:GetProperty("Position"),10,20,30)
    print("MODEL_TRANSLATE_OK")
    """ };
scene.Scripts.Add(lua);
var logs=new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.Contains("MODEL_TRANSLATE_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
