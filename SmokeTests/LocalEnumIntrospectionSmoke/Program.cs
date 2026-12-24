using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source = """
    local render = Enum.RenderPriority
    assert(typeof(render) == 'Enum', 'RenderPriority group type')
    assert(tostring(render) == 'RenderPriority')
    local priority = render.Camera
    assert(typeof(priority) == 'EnumItem' and priority.Name == 'Camera' and priority.Value == 200 and priority.EnumType == render)
    assert(tostring(priority) == 'Enum.RenderPriority.Camera')
    assert(render:FromName('Camera') == priority and render:FromValue(200) == priority)
    assert(render:FromName('camera') == nil and render:FromValue(201) == nil and render:FromValue(200.5) == nil)
    local list = render:GetEnumItems()
    assert(#list == 5 and list[1] == render.First and list[5] == render.Last)
    list[1] = nil
    assert(render:GetEnumItems()[1] == render.First)
    assert(not pcall(render.FromName, {}, 'Camera') and not pcall(render.FromValue, render, '200'))
    assert(not pcall(render.GetEnumItems, render, 1))
    assert(not pcall(rawset, priority, 'Value', 10) and priority.Value == 200)
    assert(not pcall(rawset, render, 'Camera', {}) and render.Camera == priority)
    assert(not pcall(setmetatable, priority, {}) and getmetatable(priority) == false)
    assert(not pcall(function() render.Camera = {} end) and not pcall(table.insert, render, priority))
    local groups = {Enum.AvatarAssetType, Enum.BundleType, Enum.CatalogSortType, Enum.CatalogSortAggregation, Enum.CatalogCategoryFilter, Enum.SalesTypeFilter, Enum.CreatorTypeFilter, Enum.InitialDockState}
    for _, group in ipairs(groups) do
        assert(typeof(group) == 'Enum')
        local items = group:GetEnumItems()
        assert(#items > 0)
        for _, item in ipairs(items) do
            assert(typeof(item) == 'EnumItem' and item.EnumType == group)
            assert(group:FromName(item.Name) == item and group:FromValue(item.Value) == item)
            assert(tostring(item) == 'Enum.'..tostring(group)..'.'..item.Name)
        end
        assert(group:FromName('NoSuchName') == nil and group:FromValue(-1000) == nil)
        assert(not pcall(rawset, group, 'Bad', 1))
        assert(not pcall(rawset, items[1], 'Name', 'Bad'))
    end
    assert(CatalogSearchParams.new().SortType == Enum.CatalogSortType:FromName('Relevance'))
    assert(DockWidgetPluginGuiInfo.new(Enum.InitialDockState:FromValue(3)).InitialEnabled == false)
    print('LOCAL_ENUM_INTROSPECTION_OK')
    """ };
scene.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.Contains("LOCAL_ENUM_INTROSPECTION_OK")) throw new Exception(string.Join(Environment.NewLine, logs));
Console.WriteLine("LOCAL_ENUM_INTROSPECTION_OK");
