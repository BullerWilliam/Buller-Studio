using BullerStudio.Services;
using BullerStudio.Models;
using System.Text.Json;
var node=new SceneNode{Type="Part"};
foreach(var type in new[]{"Vector2","UDim","UDim2","NumberRange","CFrame"})
{
    var attribute=new SceneAttributeValue{Type=type,Components=AttributeComponents.Default(type)};
    if(!AttributeComponents.IsValid(type,attribute.Components))throw new Exception(type);
    node.Attributes[type]=attribute;
    if(!AttributeComponents.TryParse(type,AttributeComponents.Format(attribute.Components),out var parsed)||!parsed.SequenceEqual(attribute.Components!))throw new Exception("text round trip "+type);
}
if(AttributeComponents.TryParse("Vector2","1,NaN",out _)||AttributeComponents.TryParse("UDim2","1,2,3",out _)||AttributeComponents.TryParse("NumberRange","5,2",out _)||AttributeComponents.TryParse("CFrame","0,0,0,2,0,0,0,1,0,0,0,1",out _))throw new Exception("invalid");
var legacy=new SceneAttributeValue{Type="String",StringValue="hello"};
if(JsonSerializer.Serialize(legacy).Contains("Components"))throw new Exception("legacy adds extra field");
var copy=JsonSerializer.Deserialize<SceneNode>(JsonSerializer.Serialize(node))!;
foreach(var (type,value) in node.Attributes)if(!copy.Attributes[type].Components!.SequenceEqual(value.Components!))throw new Exception("persist "+type);
Console.WriteLine("ATTRIBUTE_COMPONENTS_MATH_OK");
