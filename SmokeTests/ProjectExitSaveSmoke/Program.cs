using BullerStudio.Services;

void Check(bool valid, string message)
{
    if (!valid) throw new Exception(message);
}
if (args.Length == 1)
{
    var source = File.ReadAllText(args[0]);
    Check(source.Contains("protected override void OnClosing(") && source.Contains("SaveAndExitAsync(false)") &&
        source.Contains("await projectExitSave.TrySaveAsync("), "Editor close path bypasses guarded project saving");
}
var exit = new ProjectExitSave();
var calls = 0;
var pending = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
var first = exit.TrySaveAsync(async () => { calls++; await pending.Task; });
Check(exit.InProgress && !exit.CanClose, "Close permitted before save completion");
Check(!await exit.TrySaveAsync(() => { calls++; return Task.CompletedTask; }), "Duplicate close started a second save");
Check(calls == 1, "Save ran more than once");
pending.SetException(new IOException("disk full"));
try
{
    await first;
    throw new Exception("Save failure ignored");
}
catch (IOException) { }
Check(!exit.InProgress && !exit.CanClose, "Failed save should keep the window open");
Check(await exit.TrySaveAsync(() => { calls++; return Task.CompletedTask; }), "Retry did not complete");
Check(exit.CanClose && !exit.InProgress && calls == 2, "Successful save did not permit closing");
Check(!await exit.TrySaveAsync(() => { calls++; return Task.CompletedTask; }), "Completed save ran twice");
exit.Reset();
Check(!exit.CanClose && !exit.InProgress, "Close cancellation should allow another attempt");
Console.WriteLine("Project exit save guard passed.");
