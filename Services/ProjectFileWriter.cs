using System.IO;
using System.Text;

namespace BullerStudio.Services;

internal static class ProjectFileWriter
{
    private static readonly object Sync = new();
    private static readonly Dictionary<string, Task> Pending = new(
        OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);

    internal static async Task WriteAsync(string file, string content)
    {
        file = Path.GetFullPath(file);
        var finished = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Task previous;
        lock (Sync)
        {
            previous = Pending.GetValueOrDefault(file, Task.CompletedTask);
            Pending[file] = finished.Task;
        }
        await previous.ConfigureAwait(false);
        var temporary = file + "." + Guid.NewGuid().ToString("N") + ".tmp";
        var owned = false;
        try
        {
            await using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None, 4096, useAsync: true))
            {
                owned = true;
                var bytes = Encoding.UTF8.GetBytes(content);
                await stream.WriteAsync(bytes).ConfigureAwait(false);
                await stream.FlushAsync().ConfigureAwait(false);
            }
            File.Move(temporary, file, overwrite: true);
        }
        finally
        {
            try
            {
                if (owned && File.Exists(temporary)) File.Delete(temporary);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            finally
            {
                lock (Sync)
                {
                    if (ReferenceEquals(Pending[file], finished.Task)) Pending.Remove(file);
                    finished.SetResult();
                }
            }
        }
    }
}
