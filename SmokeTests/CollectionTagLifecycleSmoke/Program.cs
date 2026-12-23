using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var tagProject = new GameProject();
var taggedPart = new SceneNode { Type = "Part", Name = "TaggedPart", Tags = ["Enemy", "Enemy", " "] };
tagProject.Workspace.Children.Add(taggedPart);
GameProjectStore.EnsureProject(tagProject);
if (!taggedPart.Tags.SequenceEqual(["Enemy"])) throw new Exception("Duplicate or blank tags were not normalized.");
var clonedTaggedPart = GameProjectStore.CloneSubtree(taggedPart, out _)
    ?? throw new Exception("Tagged part did not clone.");
if (!clonedTaggedPart.Tags.SequenceEqual(["Enemy"])) throw new Exception("Cloning lost tags.");
var tagJson = JsonSerializer.Serialize(tagProject, GameProjectStore.JsonOptions);
var restoredTagProject = JsonSerializer.Deserialize<GameProject>(tagJson, GameProjectStore.JsonOptions)
    ?? throw new Exception("Tag project did not deserialize.");
GameProjectStore.EnsureProject(restoredTagProject);
if (!restoredTagProject.Workspace.Children.Single(node => node.Id == taggedPart.Id).Tags.SequenceEqual(["Enemy"]))
    throw new Exception("Tags did not persist.");
var tagOutput = new List<string>();
var tagRuntime = new LuaXRuntime(tagProject, output: tagOutput.Add);
var tagScript = new GameScript
{
    Source = """
        local tags = game:GetService('CollectionService')
        local part = workspace.TaggedPart
        print('tag-service', tags == game.CollectionService, typeof(tags), tags.ClassName)
        print('tag-initial', #tags:GetTagged('Enemy'), #tags:GetTags(part), tags:HasTag(part, 'Enemy'), part:HasTag('Enemy'))
        print('tag-signal-identity', tags:GetInstanceAddedSignal('Enemy') == tags:GetInstanceAddedSignal('Enemy'))
        tags:GetInstanceAddedSignal('Enemy'):Connect(function(instance) print('tag-added', instance.Name) end)
        tags:GetInstanceRemovedSignal('Enemy'):Connect(function(instance) print('tag-removed', instance.Name) end)
        part:AddTag('Enemy')
        tags:RemoveTag(part, 'Enemy')
        tags:AddTag(part, 'Enemy')
        local model = Instance.new('Model')
        model.Name = 'TaggedModel'
        local child = Instance.new('Part', model)
        child.Name = 'TaggedChild'
        child:AddTag('Enemy')
        print('tag-detached', #tags:GetTagged('Enemy'), #child:GetTags())
        model:SetProperty('Parent', workspace)
        print('tag-attached', #tags:GetTagged('Enemy'))
        model:SetProperty('Parent', nil)
        print('tag-detached-again', #tags:GetTagged('Enemy'))
        part:Destroy()
        print('tag-final', #tags:GetTagged('Enemy'), #tags:GetAllTags())
        """
};
tagProject.Scripts.Add(tagScript);
tagRuntime.Run(tagScript.Id);
if (!tagOutput.Contains("tag-service\ttrue\tCollectionService\tCollectionService")
    || !tagOutput.Contains("tag-initial\t1\t1\ttrue\ttrue")
    || !tagOutput.Contains("tag-signal-identity\ttrue")
    || !tagOutput.Contains("tag-detached\t1\t1")
    || !tagOutput.Contains("tag-attached\t2")
    || !tagOutput.Contains("tag-detached-again\t1")
    || !tagOutput.Contains("tag-final\t0\t0")
    || tagOutput.Count(line => line == "tag-added\tTaggedPart") != 1
    || tagOutput.Count(line => line == "tag-added\tTaggedChild") != 1
    || tagOutput.Count(line => line == "tag-removed\tTaggedPart") != 2
    || tagOutput.Count(line => line == "tag-removed\tTaggedChild") != 1)
    throw new Exception("Tag queries or lifecycle signals failed: " + string.Join(" | ", tagOutput));

Console.WriteLine("Collection tag lifecycle passed.");
