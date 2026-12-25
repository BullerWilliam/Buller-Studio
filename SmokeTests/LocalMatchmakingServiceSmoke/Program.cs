using BullerStudio.Models; using BullerStudio.Services;
var scene=new GameProject();var script=new GameScript{Source="""
local m=game:GetService("MatchmakingService");assert(m==game:GetService("MatchmakingService") and m==game.MatchmakingService and m==game:FindService("MatchmakingService") and typeof(m)=="MatchmakingService")
local ok,err=m:InitializeServerAttributesForStudio({Level="Advanced",Elo=123.456,TrainingMode=true});assert(ok and err==nil)
local level,e=m:GetServerAttribute("Level");assert(level=="Advanced" and e==nil)
local elo,e2=m:GetServerAttribute("Elo");assert(elo==123.456 and e2==nil)
local missing,e3=m:GetServerAttribute("Missing");assert(missing==nil and type(e3)=="string")
local setOk,setErr=m:SetServerAttribute("Level", "Expert"); assert(setOk==true and setErr==nil)
local updated,e4=m:GetServerAttribute("Level");assert(updated=="Expert" and e4==nil)
local bad,be=m:InitializeServerAttributesForStudio({A=1,B=2,C=3,D=4,E=5,F=6});assert(bad==false and type(be)=="string")
local still=m:GetServerAttribute("Level");assert(still=="Expert","invalid init changed attributes")
local newKey,ne=m:SetServerAttribute("NewKey",1);assert(newKey==false and type(ne)=="string")
local wrongType,we=m:SetServerAttribute("Level",123);assert(wrongType==false and type(we)=="string")
local wrongArity,ae=m:SetServerAttribute("Level","X","extra");assert(not wrongArity and type(ae)=="string")
local invalid,ie=m:SetServerAttribute("Elo",math.huge);assert(invalid==false and type(ie)=="string")
assert(select("#",m:SetServerAttribute("TrainingMode",false))==2)
local disabled,noErr=m:GetServerAttribute("TrainingMode");assert(disabled==false and noErr==nil)
assert(select("#",m:GetServerAttribute("Level"))==2)
print("LOCAL_MATCHMAKING_SERVICE_OK")
"""};scene.Scripts.Add(script);var logs=new List<string>();new LuaXRuntime(scene,output:logs.Add).Run(script.Id);if(!logs.Contains("LOCAL_MATCHMAKING_SERVICE_OK"))throw new Exception(string.Join("\n",logs));Console.WriteLine("LOCAL_MATCHMAKING_SERVICE_OK");
var clientNode = new SceneNode { Type = "LocalScript", Name = "MatchClient" };
scene.ReplicatedFirst.Children.Add(clientNode);
var clientScript = new GameScript { Id = clientNode.Id, Name = clientNode.Name, Source = "local m=game:GetService(\"MatchmakingService\");local ok,err=m:InitializeServerAttributesForStudio({A=1});assert(not ok and type(err)==\"string\");print(\"LOCAL_MATCHMAKING_CLIENT_REJECTED\")" };
scene.Scripts.Add(clientScript);
var clientLogs = new List<string>();
new LuaXRuntime(scene, output: clientLogs.Add).Run(clientScript.Id);
if (!clientLogs.Contains("LOCAL_MATCHMAKING_CLIENT_REJECTED")) throw new Exception(string.Join("\n", clientLogs));

var freshScript = new GameScript {Source="local m=game:GetService(\"MatchmakingService\"); local value,err=m:GetServerAttribute(\"Level\"); assert(value==nil and type(err)==\"string\"); print(\"MATCHMAKING_ISOLATED_OK\")"};
scene.Scripts.Add(freshScript);
var freshLogs=new List<string>();new LuaXRuntime(scene,output:freshLogs.Add).Run(freshScript.Id);
if (!freshLogs.Contains("MATCHMAKING_ISOLATED_OK")) throw new Exception(string.Join("\n",freshLogs));
var outsideScript = new GameScript {Source="local m=game:GetService(\"MatchmakingService\");local success,err=m:InitializeServerAttributesForStudio({A=1});assert(success==false and type(err)==\"string\");local val,err2=m:GetServerAttribute(\"A\");assert(val==nil and type(err2)==\"string\");print(\"MATCHMAKING_OUTSIDE_OK\")"};
scene.Scripts.Add(outsideScript);
var outsideLogs=new List<string>();new LuaXRuntime(scene,output:outsideLogs.Add,isStudio:false).Run(outsideScript.Id);
if (!outsideLogs.Contains("MATCHMAKING_OUTSIDE_OK")) throw new Exception(string.Join("\n",outsideLogs));
Console.WriteLine("LOCAL_MATCHMAKING_STUDIO_CONTEXT_OK");
