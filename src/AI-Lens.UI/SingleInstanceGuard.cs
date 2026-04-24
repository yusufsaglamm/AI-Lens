using System;
using System.Threading;

namespace AILens.UI;

/// <summary>
/// Prevents multiple instances of the AI-Lens process. Acquires a named
/// <see cref="Mutex"/> on construction; <see cref="IsFirstInstance"/> tells the
/// caller whether it's the first running copy. The mutex is released on dispose
/// — keep this object alive for the entire process lifetime.
/// </summary>
/// <remarks>
/// Why a mutex and not a TCP port / file lock?
/// <list type="bullet">
///   <item>Mutex names live in the kernel namespace and clean up automatically
///         on process death — no leaked lock files after a crash.</item>
///   <item>Local scope ("Local\\…") makes the guard per-user-session, which is
///         the right behaviour for a desktop app (two users on the same
///         machine should each be allowed their own instance).</item>
/// </list>
/// </remarks>
public sealed class SingleInstanceGuard : IDisposable
{
    /// <summary>Name used for the system mutex. Local scope = per-user-session.</summary>
    public const string MutexName = @"Local\AILensDesktop_singleinstance_v1";

    private readonly Mutex _mutex;
    private readonly bool _owned;
    private bool _disposed;

    public SingleInstanceGuard()
    {
        // initiallyOwned: true => attempt to take ownership immediately.
        // createdNew tells us whether we created the mutex (== first instance)
        // or merely opened an existing one (== another instance is running).
        _mutex = new Mutex(initiallyOwned: true, name: MutexName, createdNew: out var createdNew);
        IsFirstInstance = createdNew;
        _owned = createdNew;
    }

    /// <summary>True when this process is the first / only running AI-Lens instance.</summary>
    public bool IsFirstInstance { get; }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        try
        {
            if (_owned) _mutex.ReleaseMutex();
        }
        catch (ApplicationException)
        {
            // Mutex was abandoned (process died). Nothing to release.
        }
        finally
        {
            _mutex.Dispose();
        }
    }
}
