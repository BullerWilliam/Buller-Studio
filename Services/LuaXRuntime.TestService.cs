using System.Diagnostics;
using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private sealed record LocalTestSuite(string Name, string[] Tags, double Timeout, Table Value);
    private sealed record LocalTestCase(string Name, string Id, string Suite, string[] Tags, double Timeout, GameScript Owner, DynValue Callback, Table Value);
    private sealed class LocalTestExecution(LocalTestCase test)
    {
        public LocalTestCase Test { get; } = test;
        public List<Table> Failures { get; } = [];
        public int Passed { get; set; }
        public int Failed { get; set; }
        public string Abort { get; } = "local-test-abort-" + Guid.NewGuid().ToString("N");
        public string? Skip { get; set; }
    }

    private readonly List<LocalTestCase> localTests = [];
    private readonly Dictionary<string,LocalTestSuite> localTestSuites = new(StringComparer.Ordinal);
    private LocalTestExecution? localTestExecution;
    private bool localTestRunActive;
    private bool localTestRegistryDirty;
    private readonly Dictionary<string,List<ScriptCallback>> localTestRegistryCallbacks = new(StringComparer.Ordinal);

    private Table CreateLocalTestRegistrySignal()
    {
        var signal = new Table(script);
        runtimeTypeTags.Add(signal,new LuaXTypeTag("RBXScriptSignal"));
        signal.Set("Connect",DynValue.NewCallback((_,args)=>
        {
            var index=GetServiceMethodArgumentIndex(signal,args);
            if(args.Count!=index+1 || args[index].Type!=DataType.Function) return DynValue.Nil;
            return ConnectScriptCallback(localTestRegistryCallbacks,"TestRegistryChanged",args[index],"TestService.TestRegistryChanged");
        }));
        signal.ReadOnly=true;
        return signal;
    }

    private void ResetLocalTestRegistrySignal()
    {
        localTestRegistryDirty=false;
        DisconnectCallbacksInRegistry(localTestRegistryCallbacks);
        localTestRegistryCallbacks.Clear();
    }

    private void FlushLocalTestRegistryChanged()
    {
        if(!localTestRegistryDirty) return;
        localTestRegistryDirty=false;
        if(localTestRegistryCallbacks.TryGetValue("TestRegistryChanged",out var callbacks))
            foreach(var callback in callbacks.ToArray()) StartConnectedInteractionCallback(callback);
    }
    private DynValue localTestEquality = DynValue.Nil;

    private void ClearLocalTestRegistry()
    {
        localTests.Clear();
        localTestSuites.Clear();
        localTestExecution = null;
        localTestRunActive = false;
    }

    private void InstallLocalTestEnums(Table enums)
    {
        foreach (var (name,values) in new[]
        {
            ("TestCaseStatus",new[]{"Pass","Fail","TimedOut","Skipped"}),
            ("TestRunStatus",new[]{"Pass","Fail","NoTests","Skipped"})
        })
        {
            var table=new Table(script);
            foreach(var value in values) table.Set(value,DynValue.NewString(value));
            table.ReadOnly=true;
            enums.Set(name,DynValue.NewTable(table));
        }
    }

    private Table TestObject(string type)
    {
        var table=new Table(script);
        runtimeTypeTags.Add(table,new LuaXTypeTag(type));
        return table;
    }

    private DynValue TestArray(IEnumerable<DynValue> items)
    {
        var table=new Table(script);
        var index=1;
        foreach(var item in items) table.Set(index++,item);
        return DynValue.NewTable(table);
    }

    private void RequireLocalTestEnabled()
    {
        if(!isStudio) throw new ScriptRuntimeException("TestService is available only in the local Studio test session.");
    }

    private Table CreateLocalTestService()
    {
        var service=TestObject("TestService");
        localTestEquality=script.DoString("return function(a,b) return a==b end");
        service.Set("Name",DynValue.NewString("TestService"));
        service.Set("ClassName",DynValue.NewString("TestService"));
        service.Set("Enabled",DynValue.NewBoolean(isStudio));
        service.Set("TestRegistryChanged",DynValue.NewTable(CreateLocalTestRegistrySignal()));
        service.Set("IsA",DynValue.NewCallback((_,args) =>
        {
            var i=GetServiceMethodArgumentIndex(service,args);
            return DynValue.NewBoolean(args.Count==i+1 && args[i].Type==DataType.String && args[i].String is "TestService" or "Instance");
        }));
        service.Set("RegisterTest",DynValue.NewCallback((_,args)=>RegisterLocalTest(service,args,null)));
        service.Set("RegisterSuite",DynValue.NewCallback((_,args)=>
        {
            RequireLocalTestEnabled();
            var i=GetServiceMethodArgumentIndex(service,args);
            if(args.Count<i+1 || args.Count>i+2) throw new ScriptRuntimeException("RegisterSuite expects a name and optional options.");
            var name=LocalTestName(args[i]);
            var options=args.Count>i+1 ? args[i+1]:DynValue.Nil;
            var (tags,timeout)=ReadLocalTestOptions(options,[],30);
            if(localTestSuites.TryGetValue(name,out var existing))
            {
                if(!options.IsNil() && options.Table.Pairs.Any() &&
                    (timeout!=existing.Timeout || !tags.ToHashSet(StringComparer.Ordinal).SetEquals(existing.Tags)))
                    throw new ScriptRuntimeException("Test suite options conflict.");
                return DynValue.NewTable(existing.Value);
            }
            if(localTestSuites.Count>=64) throw new ScriptRuntimeException("Local test suite limit reached.");
            var table=TestObject("TestSuite");
            var suite=new LocalTestSuite(name,tags,timeout,table);
            table.Set("SuiteName",DynValue.NewString(name));
            table.Set("GetTestTags",DynValue.NewCallback((_,_)=>TestArray(tags.Select(DynValue.NewString))));
            table.Set("TimeoutSec",DynValue.NewNumber(timeout));
            table.Set("RegisterTest",DynValue.NewCallback((_,registerArgs)=>RegisterLocalTest(table,registerArgs,suite)));
            table.ReadOnly=true;
            localTestSuites.Add(name,suite);
            localTestRegistryDirty=true;
            return DynValue.NewTable(table);
        }));
        service.Set("ListTests",DynValue.NewCallback((_,args)=>
        {
            RequireLocalTestEnabled();
            if(args.Count!=GetServiceMethodArgumentIndex(service,args)) throw new ScriptRuntimeException("ListTests expects no arguments.");
            return TestArray(localTests.Select(test=>DynValue.NewTable(test.Value)));
        }));
        service.Set("ResetTestRegistry",DynValue.NewCallback((_,args)=>
        {
            RequireLocalTestEnabled();
            if(args.Count!=GetServiceMethodArgumentIndex(service,args) || localTestRunActive)
                throw new ScriptRuntimeException("Cannot reset the local test registry during a run.");
            ClearLocalTestRegistry();
            localTestRegistryDirty=true;
            return DynValue.Nil;
        }));
        service.Set("RunTestsAsync",DynValue.NewCallback((_,args)=>
        {
            RequireLocalTestEnabled();
            var i=GetServiceMethodArgumentIndex(service,args);
            if(args.Count>i+1 || localTestRunActive) throw new ScriptRuntimeException("A local test run is already in progress or arguments are invalid.");
            return RunLocalTests(args.Count>i?args[i]:DynValue.Nil);
        }));
        service.ReadOnly=true;
        return service;
    }

    private static string LocalTestName(DynValue value)
    {
        if(value.Type!=DataType.String || string.IsNullOrEmpty(value.String) || value.String.Length>512)
            throw new ScriptRuntimeException("A local test name must be a nonempty string of at most 512 characters.");
        return value.String;
    }

    private string[] LocalTestTags(DynValue value)
    {
        if(value.Type!=DataType.Table || runtimeTypeTags.TryGetValue(value.Table,out _))
            throw new ScriptRuntimeException("Test tags must be an array of strings.");
        var pairs=value.Table.Pairs.Take(65).ToArray();
        if(pairs.Length>64 || pairs.Any(pair=>pair.Key.Type!=DataType.Number || pair.Key.Number<1 ||
            pair.Key.Number>pairs.Length || Math.Truncate(pair.Key.Number)!=pair.Key.Number ||
            pair.Value.Type!=DataType.String || pair.Value.String.Length>512))
            throw new ScriptRuntimeException("Test tags must be a bounded dense array of strings.");
        return pairs.OrderBy(pair=>pair.Key.Number).Select(pair=>pair.Value.String).Distinct(StringComparer.Ordinal).ToArray();
    }

    private (string[] Tags,double Timeout) ReadLocalTestOptions(DynValue options,string[] inheritedTags,double inheritedTimeout)
    {
        if(options.IsNil()) return (inheritedTags,inheritedTimeout);
        if(options.Type!=DataType.Table || runtimeTypeTags.TryGetValue(options.Table,out _))
            throw new ScriptRuntimeException("Test options must be a dictionary.");
        var tags=inheritedTags;
        var timeout=inheritedTimeout;
        foreach(var pair in options.Table.Pairs)
        {
            if(pair.Key.Type!=DataType.String) throw new ScriptRuntimeException("Invalid test option.");
            if(pair.Key.String=="Tags") tags=inheritedTags.Concat(LocalTestTags(pair.Value)).Distinct(StringComparer.Ordinal).ToArray();
            else if(pair.Key.String=="TimeoutSec" && pair.Value.Type==DataType.Number && double.IsFinite(pair.Value.Number) && pair.Value.Number>=0 && pair.Value.Number<=86400)
                timeout=pair.Value.Number;
            else throw new ScriptRuntimeException("Invalid test option.");
        }
        return(tags,timeout);
    }

    private DynValue RegisterLocalTest(Table receiver,CallbackArguments args,LocalTestSuite? suite)
    {
        RequireLocalTestEnabled();
        var i=GetServiceMethodArgumentIndex(receiver,args);
        if(currentGameScript is not { } owner || !IsTaskOwnerActive(owner) || args.Count<i+2 || args.Count>i+3 || args[i+1].Type!=DataType.Function)
            throw new ScriptRuntimeException("RegisterTest expects a name, callback, and optional options.");
        var name=LocalTestName(args[i]);
        var suiteName=suite?.Name??"Default";
        if(localTests.Count>=256 || localTests.Any(test=>test.Suite==suiteName && test.Name==name))
            throw new ScriptRuntimeException("Duplicate test or local test registry limit reached.");
        var (tags,timeout)=ReadLocalTestOptions(args.Count>i+2?args[i+2]:DynValue.Nil,suite?.Tags??[],suite?.Timeout??30);
        var value=TestObject("TestCase");
        var test=new LocalTestCase(name,Guid.NewGuid().ToString("N"),suiteName,tags,timeout,owner,args[i+1],value);
        SetLocalTestIdentity(value,test);
        value.Set("TimeoutSec",DynValue.NewNumber(timeout));
        foreach(var method in new[]{"Check","Require"})
            value.Set(method,DynValue.NewCallback((context,checkArgs)=>CheckLocalTest(test,context,checkArgs,method=="Require")));
        value.ReadOnly=true;
        localTests.Add(test);
        localTestRegistryDirty=true;
        return DynValue.NewTable(value);
    }

    private void SetLocalTestIdentity(Table value,LocalTestCase test)
    {
        value.Set("TestId",DynValue.NewString(test.Id));
        value.Set("TestName",DynValue.NewString(test.Name));
        value.Set("SuiteName",DynValue.NewString(test.Suite));
        value.Set("GetTestTags",DynValue.NewCallback((_,args)=>
        {
            if(args.Count!=GetServiceMethodArgumentIndex(value,args)) throw new ScriptRuntimeException("GetTestTags expects no arguments.");
            return TestArray(test.Tags.Select(DynValue.NewString));
        }));
    }

    private DynValue CheckLocalTest(LocalTestCase test,ScriptExecutionContext context,CallbackArguments args,bool require)
    {
        if(localTestExecution is not { } execution || !ReferenceEquals(test,execution.Test)) return DynValue.Nil;
        var i=GetServiceMethodArgumentIndex(test.Value,args);
        if(args.Count<i+2 || args.Count>i+3) throw new ScriptRuntimeException("Check and Require expect actual, expected, and optional message.");
        var message=args.Count==i+3?args[i+2]:DynValue.Nil;
        if(!message.IsNil() && message.Type is not (DataType.String or DataType.Number))
            throw new ScriptRuntimeException("Test check message must be a string, number, or nil.");
        var budget=4096;
        if(LocalTestEqual(context,args[i],args[i+1],[],ref budget,0))
        {
            execution.Passed++;
            return DynValue.Nil;
        }
        execution.Failed++;
        if(execution.Failures.Count<1000)
        {
            var failure=TestObject("TestFailure");
            var actual=SnapshotLocalTestValue(args[i]);
            var expected=SnapshotLocalTestValue(args[i+1]);
            failure.Set("Message",DynValue.NewString(message.IsNil()?"Values are not equal":message.CastToString()??"Values are not equal"));
            failure.Set("GetActual",DynValue.NewCallback((_,_)=>actual));
            failure.Set("GetExpected",DynValue.NewCallback((_,_)=>expected));
            failure.ReadOnly=true;
            execution.Failures.Add(failure);
        }
        if(require) throw new ScriptRuntimeException(execution.Abort);
        return DynValue.Nil;
    }

    private bool LocalTestEqual(ScriptExecutionContext context,DynValue left,DynValue right,HashSet<(Table,Table)> seen,ref int budget,int depth)
    {
        if(--budget<0 || depth>32) throw new ScriptRuntimeException("Local test comparison exceeds supported depth or size.");
        if(left.IsNil() || right.IsNil()) return left.IsNil() && right.IsNil();
        if(left.Type!=right.Type) return false;
        if(left.Type!=DataType.Table || runtimeTypeTags.TryGetValue(left.Table,out _) || runtimeTypeTags.TryGetValue(right.Table,out _)
            || left.Table.MetaTable?.Get("__eq").IsNil()==false || right.Table.MetaTable?.Get("__eq").IsNil()==false)
            return context.Call(localTestEquality,left,right).CastToBool();
        if(ReferenceEquals(left.Table,right.Table) || !seen.Add((left.Table,right.Table))) return true;
        var leftPairs=left.Table.Pairs.Take(budget+1).ToArray();
        var rightPairs=right.Table.Pairs.Take(budget+1).ToArray();
        if(leftPairs.Length>budget || rightPairs.Length>budget) throw new ScriptRuntimeException("Local test comparison exceeds supported size.");
        if(leftPairs.Length!=rightPairs.Length) return false;
        foreach(var pair in leftPairs)
            if(!LocalTestEqual(context,pair.Value,right.Table.Get(pair.Key),seen,ref budget,depth+1)) return false;
        return true;
    }

    private DynValue SnapshotLocalTestValue(DynValue value)
    {
        if(value.Type!=DataType.Table || runtimeTypeTags.TryGetValue(value.Table,out _)) return value;
        try
        {
            using var json=System.Text.Json.JsonDocument.Parse(EncodeLocalMemoryValue(value));
            return JsonElementToDynValue(json.RootElement);
        }
        catch(ScriptRuntimeException) { return DynValue.NewString("<table>"); }
    }

    private DynValue RunLocalTests(DynValue filter)
    {
        string? id=null,suite=null,pattern=null;
        string[]? tags=null;
        if(!filter.IsNil())
        {
            if(filter.Type!=DataType.Table || runtimeTypeTags.TryGetValue(filter.Table,out _))
                throw new ScriptRuntimeException("Test filter must be a dictionary.");
            foreach(var pair in filter.Table.Pairs)
            {
                if(pair.Key.Type!=DataType.String) throw new ScriptRuntimeException("Invalid test filter.");
                switch(pair.Key.String)
                {
                    case "TestId": id=LocalTestName(pair.Value); break;
                    case "Suite": suite=LocalTestName(pair.Value); break;
                    case "NamePattern" when pair.Value.Type==DataType.String: pattern=pair.Value.String; break;
                    case "IncludeTags":
                        tags=LocalTestTags(pair.Value);
                        if(tags.Length==0) throw new ScriptRuntimeException("IncludeTags must not be empty.");
                        break;
                    default: throw new ScriptRuntimeException("Invalid local test filter.");
                }
            }
        }
        var selected=localTests.Where(test=>(id is null||id==test.Id)&&(suite is null||suite==test.Suite)
            &&(pattern is null||test.Name.Contains(pattern,StringComparison.Ordinal))
            &&(tags is null||tags.Intersect(test.Tags,StringComparer.Ordinal).Any())).ToArray();
        var results=new List<Table>();
        var diagnostics=new List<string>();
        var passed=0; var failed=0; var skipped=0;
        var stopwatch=Stopwatch.StartNew();
        localTestRunActive=true;
        try
        {
            foreach(var test in selected)
            {
                var (result,status,reason)=ExecuteLocalTest(test);
                results.Add(result);
                if(status=="Pass") passed++;
                else if(status=="Skipped") skipped++;
                else { failed++; diagnostics.Add(test.Id+": "+reason); }
            }
        }
        finally { localTestRunActive=false; localTestExecution=null; }
        var summary=$"{passed} passed, {failed} failed, {skipped} skipped ({results.Count} total) in {stopwatch.ElapsedMilliseconds}ms";
        var value=TestObject("TestRunResult");
        value.Set("Passed",DynValue.NewNumber(passed));
        value.Set("Failed",DynValue.NewNumber(failed));
        value.Set("Skipped",DynValue.NewNumber(skipped));
        value.Set("Total",DynValue.NewNumber(results.Count));
        value.Set("Duration",DynValue.NewNumber(stopwatch.Elapsed.TotalSeconds));
        value.Set("Status",DynValue.NewString(failed>0?"Fail":passed>0?"Pass":skipped>0?"Skipped":"NoTests"));
        value.Set("Summary",DynValue.NewString(summary));
        value.Set("GetTests",DynValue.NewCallback((_,_)=>TestArray(results.Select(DynValue.NewTable))));
        value.ReadOnly=true;
        output?.Invoke(summary);
        foreach(var diagnostic in diagnostics) output?.Invoke(diagnostic);
        return DynValue.NewTable(value);
    }

    private (Table Result,string Status,string Reason) ExecuteLocalTest(LocalTestCase test)
    {
        var execution=new LocalTestExecution(test);
        var stopwatch=Stopwatch.StartNew();
        var status="Pass"; var error="";
        if(!IsTaskOwnerActive(test.Owner)) execution.Skip="Registering script is no longer active.";
        else
        {
            var context=TestObject("TestExecutionContext");
            context.Set("Skip",DynValue.NewCallback((_,args)=>
            {
                if(!ReferenceEquals(localTestExecution,execution)) return DynValue.Nil;
                var i=GetServiceMethodArgumentIndex(context,args);
                if(args.Count>i+1 || args.Count==i+1 && !args[i].IsNil() && args[i].Type!=DataType.String)
                    throw new ScriptRuntimeException("Skip expects an optional reason string.");
                execution.Skip=args.Count==i+1?args[i].CastToString()??"":"";
                throw new ScriptRuntimeException(execution.Abort);
            }));
            context.ReadOnly=true;
            var previous=currentGameScript;
            localTestExecution=execution;
            BindCurrentScript(test.Owner);
            try
            {
                var coroutine=script.CreateCoroutine(test.Callback).Coroutine;
                coroutine.Resume(DynValue.NewTable(test.Value),DynValue.NewTable(context));
                if(coroutine.State!=CoroutineState.Dead)
                    error="Local test callbacks must not yield.";
            }
            catch(Exception exception)
            {
                if(!exception.Message.Contains(execution.Abort,StringComparison.Ordinal)) error=exception.Message;
            }
            finally
            {
                currentGameScript=previous;
                localTestExecution=null;
            }
        }
        stopwatch.Stop();
        if(test.Timeout>0 && stopwatch.Elapsed.TotalSeconds>test.Timeout) status="TimedOut";
        else if(execution.Failed>0 || error.Length>0) status="Fail";
        else if(execution.Skip is not null) status="Skipped";
        var value=TestObject("TestResult");
        SetLocalTestIdentity(value,test);
        value.Set("Status",DynValue.NewString(status));
        value.Set("Duration",DynValue.NewNumber(stopwatch.Elapsed.TotalSeconds));
        value.Set("PassedChecks",DynValue.NewNumber(execution.Passed));
        value.Set("FailedChecks",DynValue.NewNumber(execution.Failed));
        value.Set("SkipReason",DynValue.NewString(status=="Skipped"?execution.Skip??"":""));
        value.Set("UncaughtError",DynValue.NewString(error));
        value.Set("GetFailures",DynValue.NewCallback((_,_)=>TestArray(execution.Failures.Select(DynValue.NewTable))));
        value.ReadOnly=true;
        return(value,status,status=="TimedOut"?"Local test timeout":error.Length>0?error:execution.Failures.FirstOrDefault()?.Get("Message").CastToString()??"Test failed");
    }
}
