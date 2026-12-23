using System.Text.Json;
using SantaShift.Core.Content;

namespace SantaShift.Core.Persistence;

/// <summary>
/// Saves without making the game wait for the disk, which can take a quarter of a second when an antivirus looks at the file. The record is
/// turned into text at once (so later changes can't leak into it) and written by a worker, in order; if several saves of one record
/// are waiting, only the newest is written. <see cref="Flush"/> before closing.
/// </summary>
public sealed class BackgroundStore(JsonFileStore files) : ISaveStore, IDisposable
{
    private readonly object _lock = new();
    private readonly Dictionary<string, string> _waiting = new();
    private Task _worker = Task.CompletedTask;
    private bool _failed;

    public T? Load<T>(string name) where T : class
    {
        Flush();
        return files.Load<T>(name);
    }

    /// <summary>True unless an earlier save could not be written.</summary>
    public bool Save<T>(string name, T value) where T : class
    {
        string text = JsonSerializer.Serialize(value, JsonDefaults.Options);
        lock (_lock)
        {
            _waiting[name] = text;
            if (_worker.IsCompleted) _worker = Task.Run(Work);
            return !_failed;
        }
    }

    private void Work()
    {
        while (true)
        {
            string name, text;
            lock (_lock)
            {
                if (_waiting.Count == 0) { _worker = Task.CompletedTask; return; }
                (name, text) = _waiting.First();
                _waiting.Remove(name);
            }
            bool written = files.Write(name, text);
            lock (_lock) _failed = !written;
        }
    }

    /// <summary>Waits until everything saved so far is on the disk.</summary>
    public void Flush()
    {
        Task worker;
        lock (_lock) worker = _worker;
        worker.Wait();
    }

    public void Dispose() => Flush();
}
