namespace BullerStudio.Services;

internal sealed class HomeProjectOperation
{
    internal bool IsBusy { get; private set; }

    internal async Task<bool> TryRunAsync(Func<Task> operation)
    {
        if (IsBusy) return false;
        IsBusy = true;
        try
        {
            await operation();
            return true;
        }
        finally
        {
            IsBusy = false;
        }
    }
}
