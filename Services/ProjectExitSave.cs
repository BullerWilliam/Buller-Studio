namespace BullerStudio.Services;

internal sealed class ProjectExitSave
{
    internal bool InProgress { get; private set; }
    internal bool CanClose { get; private set; }

    internal async Task<bool> TrySaveAsync(Func<Task> save)
    {
        if (InProgress || CanClose) return false;
        InProgress = true;
        try
        {
            await save();
            CanClose = true;
            return true;
        }
        finally
        {
            InProgress = false;
        }
    }

    internal void Reset()
    {
        InProgress = false;
        CanClose = false;
    }
}
