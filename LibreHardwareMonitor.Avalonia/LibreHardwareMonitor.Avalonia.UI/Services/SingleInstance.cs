// SPDX-License-Identifier: MPL-2.0

using System.Diagnostics;
using System.IO.Pipes;
using System.Runtime.InteropServices;

namespace LibreHardwareMonitor.Avalonia.UI.Services;

/// <summary>
/// Allows only one running copy of the application per user. A second copy asks the first one to show its window.
/// </summary>
public sealed class SingleInstance : IDisposable
{
    private const string Name = "LibreHardwareMonitor.Avalonia";
    private const int AnyProcess = -1;

    // A copy that is closing needs some seconds to release the sensors.
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan Attempt = TimeSpan.FromMilliseconds(200);

    private readonly Mutex _mutex;
    private CancellationTokenSource _cancellation = new();

    private SingleInstance(Mutex mutex)
    {
        _mutex = mutex;
    }

    /// <summary>
    /// Gets the name of the connection between two copies. Each signed-in user has their own.
    /// </summary>
    private static string PipeName => $"{Name}.{Environment.UserName}.{Process.GetCurrentProcess().SessionId}";

    /// <summary>
    /// Becomes the only copy, or shows the window of the copy that already runs.
    /// </summary>
    /// <returns>The claim to be the only copy. Returns null if this copy has to end.</returns>
    public static SingleInstance Claim()
    {
        long start = Stopwatch.GetTimestamp();

        do
        {
            if (TryLock() is { } mutex)
                return new SingleInstance(mutex);

            if (TryShowOther())
                return null;
        }
        while (Stopwatch.GetElapsedTime(start) < Patience);

        return null;
    }

    /// <summary>
    /// Calls back on another thread whenever a second copy was started.
    /// </summary>
    /// <param name="requested">The callback.</param>
    public void Listen(Action requested)
    {
        if (_cancellation.IsCancellationRequested)
            _cancellation = new CancellationTokenSource();

        CancellationToken cancellationToken = _cancellation.Token;
        _ = Task.Run(() => ListenAsync(requested, cancellationToken));
    }

    /// <summary>
    /// Stops answering other copies, because this one is closing.
    /// </summary>
    public void StopListening() => _cancellation.Cancel();

    /// <inheritdoc/>
    public void Dispose()
    {
        StopListening();
        _mutex.ReleaseMutex();
        _mutex.Dispose();
    }

    private static Mutex TryLock()
    {
        Mutex mutex = null;

        try
        {
            mutex = new Mutex(false, Name);

            if (mutex.WaitOne(0))
                return mutex;
        }
        catch (AbandonedMutexException)
        {
            // The other copy crashed. The lock belongs to this copy now.
            return mutex;
        }
        catch (UnauthorizedAccessException)
        {
            // The other copy runs as administrator.
        }

        mutex?.Dispose();
        return null;
    }

    private static bool TryShowOther()
    {
        try
        {
            // Windows only lets the program that the user just started put a window in front, so it has to pass that right on.
            if (OperatingSystem.IsWindows())
                AllowSetForegroundWindow(AnyProcess);

            // Reading is the only access that a copy without administrator rights has to one with them.
            using NamedPipeClientStream pipe = new(".", PipeName, PipeDirection.In);
            pipe.Connect(Attempt);

            return pipe.ReadByte() >= 0;
        }
        catch (Exception exception) when (exception is TimeoutException or IOException or UnauthorizedAccessException)
        {
            Thread.Sleep(Attempt);
            return false;
        }
    }

    private static async Task ListenAsync(Action requested, CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                await using NamedPipeServerStream pipe = new(PipeName, PipeDirection.Out, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
                await pipe.WaitForConnectionAsync(cancellationToken);

                requested();
                await pipe.WriteAsync(new byte[] { 1 }, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                Trace.TraceError("Could not answer another copy of the application: {0}", exception);

                try
                {
                    await Task.Delay(Attempt, cancellationToken);
                }
                catch (OperationCanceledException)
                {
                    return;
                }
            }
        }
    }

    [DllImport("user32.dll")]
    private static extern bool AllowSetForegroundWindow(int process);
}
