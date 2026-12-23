using BullerStudio.Models;
using BullerStudio.Services;

var project = new GameProject();
var input = new GameScript { Source = """
    local character = Instance.new("Model", workspace)
    local humanoid = Instance.new("Humanoid", character)
    local hat = Instance.new("Accessory", character)
    local other = Instance.new("Accessory", character)
    hat:SetProperty("Name", "Hat")
    other:SetProperty("Name", "Other")
    local folder = Instance.new("Folder", character)
    local nested = Instance.new("Accessory", folder)
    local shirt = Instance.new("Shirt", character)
    local handle = Instance.new("Part", hat)
    local collision = humanoid:FindFirstChildOfClass("Animator") or Instance.new("Animator", humanoid)
    collision:SetProperty("Name", "GetAccessories")
    assert(humanoid:FindFirstChild("GetAccessories") == collision)
    local result = humanoid:GetAccessories()
    assert(#result == 2 and result[1] == hat and result[2] == other)
    humanoid:RemoveAccessories()
    assert(#humanoid:GetAccessories() == 0)
    assert(hat.Parent == nil and other.Parent == nil)
    assert(character:FindFirstChild("Hat") == nil and character:FindFirstChild("Other") == nil)
    assert(nested.Parent == folder and shirt.Parent == character)
    assert(#result == 2)
    humanoid:RemoveAccessories()
    assert(#humanoid:GetAccessories() == 0)
    local detached = Instance.new("Humanoid")
    assert(#detached:GetAccessories() == 0)
    detached:RemoveAccessories()
    print("HUMANOID_ACCESSORIES_OK")
    """ };
project.Scripts.Add(input);
var logs = new List<string>();
new LuaXRuntime(project, output: logs.Add).Run(input.Id);
if (!logs.Contains("HUMANOID_ACCESSORIES_OK"))
    throw new Exception(string.Join(Environment.NewLine, logs));
