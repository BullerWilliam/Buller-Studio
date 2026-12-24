using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var lua=new GameScript{Source="""
local service=game:GetService("CollectionService")
local folder=Instance.new("Folder",workspace)
folder.Name="Target"
local a=Instance.new("Part",folder)
a:AddTag("LocalTag")
local b=Instance.new("Part",folder)
local outside=Instance.new("Part",workspace)
outside:AddTag("LocalTag")
local collection=service:CreateCollection("Part.LocalTag",folder)
assert(typeof(collection)=="Collection" and collection.Root==folder and collection.Query=="Part.LocalTag" and collection.Enabled)
assert(collection:GetCount()==1 and #service:GetCollections(a)==1 and service:GetCollections(a)[1]==collection)
assert(#service:GetCollections(outside)==0)
local added,removed=0,0
collection.OnAdded=function(part)
    assert(part==a or part==b)
    added=added+1
end
collection.OnRemoved=function(part)
    assert(part==a or part==b)
    removed=removed+1
end
assert(added==1)
b:AddTag("LocalTag")
assert(added==2)
assert(collection:GetCount()==2)
local visited=0
collection:ForEach(function(part)
    visited=visited+1
    if part==a then part:RemoveTag("LocalTag") end
end)
assert(visited==2 and collection:GetCount()==1 and removed==1)
assert(#service:GetCollections(a)==0 and #service:GetCollections(b)==1)
collection.Enabled=false
assert(not collection.Enabled and collection:GetCount()==0 and removed==2)
collection.Enabled=true
assert(collection:GetCount()==1 and added==3)
b:SetProperty("Parent",workspace)
assert(removed==3 and collection:GetCount()==0)
b:SetProperty("Parent",folder)
assert(added==4 and collection:GetCount()==1)
assert(not pcall(function() collection.Query="*" end))
assert(not pcall(function() collection.Root=workspace end))
assert(not pcall(function() collection.Enabled=1 end))
assert(not pcall(function() collection.OnAdded=function() end end))
assert(not pcall(function() service:CreateCollection(":unknown",folder) end))
collection:Destroy()
assert(removed==4 and #service:GetCollections(b)==0)
assert(not pcall(function() collection:ForEach(function() end) end))
local second=service:CreateCollection("Part.LocalTag")
assert(second.Root==workspace and second:GetCount()==2)
folder:Destroy()
assert(second:GetCount()==1 and #service:GetCollections(outside)==1)
local attr=service:CreateCollection("Part[$Active = true]")
local aCount,rCount=0,0
attr.OnAdded=function(part) aCount=aCount+1 end
attr.OnRemoved=function(part) rCount=rCount+1 end
outside:SetAttribute("Active",true)
assert(aCount==1 and #service:GetCollections(outside)==2)
outside:SetAttribute("Active",false)
assert(rCount==1 and attr:GetCount()==0)
outside:SetAttribute("Active",true)
assert(aCount==2)
outside:Destroy()
assert(rCount==2 and attr:GetCount()==0 and second:GetCount()==0)
attr:Destroy()
second:Destroy()
local root=Instance.new("Folder",workspace)
local p=Instance.new("Part",root)
local rooted=service:CreateCollection("Part",root)
local removedRoot=0
rooted.OnRemoved=function(member) assert(member==p);removedRoot=removedRoot+1 end
root:Destroy()
assert(removedRoot==1 and not pcall(function() rooted:GetCount() end))
local reentrant=service:CreateCollection("Part.Reentrant")
local member=Instance.new("Part",workspace)
local enters,leaves=0,0
reentrant.OnAdded=function(part)
    assert(reentrant:GetCount()==0 and part==member)
    enters=enters+1
    part:RemoveTag("Reentrant")
end
reentrant.OnRemoved=function(part) assert(part==member);leaves=leaves+1 end
member:AddTag("Reentrant")
assert(enters==1 and leaves==1 and reentrant:GetCount()==0)
assert(not member:HasTag("Reentrant"))
reentrant:Destroy()
member:Destroy()
print("LOCAL_COLLECTION_QUERY_OK")
"""};
scene.Scripts.Add(lua);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene,output:logs.Add);
runtime.Run(lua.Id);
if(!logs.Contains("LOCAL_COLLECTION_QUERY_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_COLLECTION_QUERY_OK");
