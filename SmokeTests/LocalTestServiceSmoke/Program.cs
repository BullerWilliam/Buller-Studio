using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var lua=new GameScript {Source="""
    local service=game:GetService("TestService")
    assert(service==game.TestService and service==game:FindService("TestService") and service.Enabled)
    assert(typeof(service)=="TestService" and service:IsA("Instance"))
    assert(#service:ListTests()==0)
    local test=service:RegisterTest("passes",function(t)
        t:Check({a=1,b={2,3}},{a=1,b={2,3}})
        t:Require(Vector3.new(1,2,3),Vector3.new(1,2,3))
    end)
    assert(typeof(test)=="TestCase" and test.TestName=="passes" and test.SuiteName=="Default")
    assert(type(test.TestId)=="string" and test.TimeoutSec==30)
    assert(service:ListTests()[1]==test)
    local ranAfter=false
    local broken=service:RegisterTest("fails",function(t)
        t:Check(2,3,"intentional")
        t:Require(false,true,"stop")
        ranAfter=true
    end)
    service:RegisterTest("skips",function(t,context) context:Skip("not applicable") end)
    service:RegisterTest("throws",function(t) error("test error") end)
    service:RegisterTest("yield unsupported",function(t) task.wait(.1) end)
    assert(not pcall(function() service:RegisterTest("passes",function() end) end))
    test:Check(1,2,"ignored outside run")
    local result=service:RunTestsAsync()
    assert(typeof(result)=="TestRunResult" and result.Status==Enum.TestRunStatus.Fail)
    assert(result.Passed==1 and result.Failed==3 and result.Skipped==1 and result.Total==5)
    assert(not ranAfter)
    local tests=result:GetTests()
    assert(tests[1].Status==Enum.TestCaseStatus.Pass and tests[1].PassedChecks==2)
    assert(tests[2].TestId==broken.TestId and tests[2].FailedChecks==2 and tests[2].UncaughtError=="")
    local failures=tests[2]:GetFailures()
    assert(#failures==2 and failures[1].Message=="intentional")
    assert(failures[1]:GetActual()==2 and failures[1]:GetExpected()==3)
    assert(tests[3].Status==Enum.TestCaseStatus.Skipped and tests[3].SkipReason=="not applicable")
    assert(string.find(tests[4].UncaughtError,"test error")~=nil)
    assert(string.find(tests[5].UncaughtError,"yield")~=nil)
    local pass=service:RunTestsAsync({TestId=test.TestId})
    assert(pass.Status==Enum.TestRunStatus.Pass and pass.Total==1 and pass.Passed==1)
    local no=service:RunTestsAsync({TestId="unknown"})
    assert(no.Status==Enum.TestRunStatus.NoTests and no.Total==0)
    local suite=service:RegisterSuite("Inventory",{Tags={"data"},TimeoutSec=10})
    assert(typeof(suite)=="TestSuite" and suite.SuiteName=="Inventory" and suite.TimeoutSec==10)
    assert(suite:GetTestTags()[1]=="data" and service:RegisterSuite("Inventory")==suite)
    assert(not pcall(function() service:RegisterSuite("Inventory",{Tags={"conflicting"}}) end))
    local tagged=suite:RegisterTest("loads inventory",function(t) t:Check(3,3) end,{Tags={"small"}})
    assert(tagged.TimeoutSec==10 and tagged:GetTestTags()[1]=="data" and tagged:GetTestTags()[2]=="small")
    suite:RegisterTest("other",function() end)
    local filtered=service:RunTestsAsync({Suite="Inventory",IncludeTags={"unknown","small"},NamePattern="loads"})
    assert(filtered.Passed==1 and filtered.Total==1 and filtered:GetTests()[1].TestId==tagged.TestId)
    assert(not pcall(function() service:RunTestsAsync({NoSuchFilter=true}) end))
    local timeout=suite:RegisterTest("tiny time budget",function(t)
        local n=0
        for i=1,1000 do n=n+i end
        t:Check(n,500500)
    end,{TimeoutSec=0.000000001})
    local timeoutResult=service:RunTestsAsync({TestId=timeout.TestId})
    assert(timeoutResult.Failed==1 and timeoutResult:GetTests()[1].Status==Enum.TestCaseStatus.TimedOut)
    service:ResetTestRegistry()
    assert(#service:ListTests()==0)
    print("LOCAL_TEST_SERVICE_OK")
    """};
scene.Scripts.Add(lua);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene, output: logs.Add);
runtime.Run(lua.Id);
if (!logs.Contains("LOCAL_TEST_SERVICE_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
if(logs.Count(x=>x.Contains("1 passed, 3 failed, 1 skipped (5 total)"))!=1) throw new Exception(string.Join(Environment.NewLine,logs));
lua.Source="""
    local s=game:GetService("TestService")
    assert(not s.Enabled)
    assert(not pcall(function() s:RegisterTest("no",function() end) end))
    assert(not pcall(function() s:RunTestsAsync() end))
    assert(not pcall(function() s:ListTests() end))
    assert(not pcall(function() s:ResetTestRegistry() end))
    print("LOCAL_TEST_SERVICE_DISABLED_OK")
    """;
logs.Clear();
new LuaXRuntime(scene,output:logs.Add,isStudio:false).Run(lua.Id);
if(!logs.SequenceEqual(["LOCAL_TEST_SERVICE_DISABLED_OK",$"{lua.Name} finished."])) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_TEST_SERVICE_OK");
Console.WriteLine("LOCAL_TEST_SERVICE_DISABLED_OK");

var eventProject = new GameProject();
var eventScript = new GameScript { Source = """
    local s=game:GetService("TestService")
    assert(typeof(s.TestRegistryChanged)=="RBXScriptSignal")
    local count=0
    local connection=s.TestRegistryChanged:Connect(function(...)
        assert(select("#",...)==0)
        count=count+1
        print("registry-change",count,#s:ListTests())
        if count==1 then s:RegisterTest("inside event",function() end) end
    end)
    local suite=s:RegisterSuite("fixture")
    suite:RegisterTest("first",function() end)
    s:RegisterTest("second",function() end)
    assert(not pcall(function() s:RegisterTest("second",function() end) end))
    assert(count==0)
    task.wait(.035)
    assert(count==1)
    task.wait(.01)
    assert(count==2)
    assert(s:RegisterSuite("fixture")==suite)
    assert(not pcall(function() s:RegisterSuite("fixture",{TimeoutSec=1}) end))
    task.wait(.01)
    assert(count==2)
    s:ResetTestRegistry()
    s:ResetTestRegistry()
    task.wait(.01)
    assert(count==3 and #s:ListTests()==0)
    connection:Disconnect()
    s:RegisterTest("after disconnect",function() end)
    task.wait(.01)
    assert(count==3)
    print("LOCAL_TEST_REGISTRY_EVENT_OK")
    """ };
eventProject.Scripts.Add(eventScript);
var events=new List<string>();
var eventRuntime=new LuaXRuntime(eventProject,output:events.Add);
eventRuntime.Run(eventScript.Id);
if(events.Any(x=>x.StartsWith("registry-change"))) throw new Exception("Premature dispatch.");
eventRuntime.SetSimulationPaused(true);
eventRuntime.Update(.02f);
if(events.Any(x=>x.StartsWith("registry-change"))) throw new Exception("Paused dispatch.");
eventRuntime.SetSimulationPaused(false);
for(var frame=0;frame<9;frame++) eventRuntime.Update(.02f);
if(!events.Contains("LOCAL_TEST_REGISTRY_EVENT_OK") ||
   !events.Where(x=>x.StartsWith("registry-change")).SequenceEqual(["registry-change\t1\t2","registry-change\t2\t3","registry-change\t3\t0"]))
    throw new Exception(string.Join(Environment.NewLine,events));
Console.WriteLine("LOCAL_TEST_REGISTRY_EVENT_OK");

var restartProject=new GameProject();
restartProject.Scripts.Add(new GameScript {Source="""
    local s=game:GetService("TestService")
    s.TestRegistryChanged:Connect(function()
        print("registry-suite-change",#s:ListTests())
    end)
    if s.Enabled then s:RegisterSuite("suite only")
    else assert(not pcall(function() s:RegisterSuite("disabled") end)) end
    """});
var restartEvents=new List<string>();
var restartRuntime=new LuaXRuntime(restartProject,output:restartEvents.Add);
for(var run=0;run<2;run++)
{
    restartRuntime.RunAll();
    restartRuntime.Update();
    restartRuntime.Update();
    if(restartEvents.Count(x=>x=="registry-suite-change\t0")!=run+1)
        throw new Exception("Registry signal restart/empty-suite lifecycle failed: "+string.Join(" | ",restartEvents));
}
restartEvents.Clear();
var disabledRegistryRuntime=new LuaXRuntime(restartProject,output:restartEvents.Add,isStudio:false);
disabledRegistryRuntime.RunAll();
disabledRegistryRuntime.Update();
if(restartEvents.Any(x=>x.StartsWith("registry-suite-change")))
    throw new Exception("Disabled registry dispatched.");
