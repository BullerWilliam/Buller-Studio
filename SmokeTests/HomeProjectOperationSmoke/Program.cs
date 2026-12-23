using BullerStudio.Services;

void Check(bool valid, string message)
{
    if (!valid) throw new Exception(message);
}
if (args.Length == 1)
{
    var source = File.ReadAllText(args[0]);
    Check(source.Contains("await OpenProjectPathAsync(path);") &&
        source.Contains("open.Click += async (_, _) => await OpenProjectPathAsync(path);") &&
        source.Contains("await projectOperation.TryRunAsync(") &&
        source.Contains("if (projectOperation.IsBusy && !transitioningToEditor)"),
        "Home project operations bypass exclusive gate");
}
var gate = new HomeProjectOperation();
var pending = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
var calls = 0;
var first = gate.TryRunAsync(async () => { calls++; await pending.Task; });
Check(gate.IsBusy, "Operation not marked busy");
Check(!await gate.TryRunAsync(() => { calls++; return Task.CompletedTask; }), "Duplicate operation started");
Check(calls == 1, "Overlapping operation executed");
pending.SetException(new IOException("build failed"));
try { await first; throw new Exception("Failure was swallowed"); }
catch (IOException) { }
Check(!gate.IsBusy, "Failed operation left gate locked");
Check(await gate.TryRunAsync(() => { calls++; return Task.CompletedTask; }), "Retry not allowed");
Check(calls == 2 && !gate.IsBusy, "Successful operation left gate locked");
Console.WriteLine("Home project operation gate passed.");
