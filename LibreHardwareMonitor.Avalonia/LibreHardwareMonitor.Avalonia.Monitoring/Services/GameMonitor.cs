// SPDX-License-Identifier: MPL-2.0

using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using LibreHardwareMonitor.Avalonia.Monitoring.Models;

namespace LibreHardwareMonitor.Avalonia.Monitoring.Services;

/// <summary>
/// Notices when a game starts or ends and reads its frames per second on a background task.
/// </summary>
public sealed class GameMonitor : IAsyncDisposable
{
    private const uint QueryLimitedInformation = 0x1000;
    private const uint StillActive = 259;

    /// <summary>
    /// The time between two checks.
    /// </summary>
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(1);

    private readonly CancellationTokenSource _cancellation = new();

    private Task _worker;
    private volatile bool _countFrames;

    private int _checkedProcess;
    private int? _game;
    private IntPtr _gameWindow;
    private IntPtr _gameProcess;
    private WindowsFrameCounter _frames;

    /// <summary>
    /// Raised on a background thread when a game starts or ends, and every second while one runs.
    /// </summary>
    public event Action<GameSnapshot> SnapshotAvailable;

    /// <summary>
    /// Whether games can be noticed on this operating system.
    /// </summary>
    public static bool IsSupported => OperatingSystem.IsWindows();

    /// <summary>
    /// Whether to read the frames per second. Set this while they are shown.
    /// </summary>
    public bool CountFrames
    {
        get { return _countFrames; }
        set { _countFrames = value; }
    }

    /// <summary>
    /// Starts the background task. Does nothing on other operating systems.
    /// </summary>
    public void Start()
    {
        _worker ??= Task.Run(() => OperatingSystem.IsWindows() ? RunAsync(_cancellation.Token) : Task.CompletedTask);
    }

    /// <inheritdoc/>
    public async ValueTask DisposeAsync()
    {
        await _cancellation.CancelAsync().ConfigureAwait(false);

        if (_worker != null)
            await _worker.ConfigureAwait(false);

        _cancellation.Dispose();
    }

    [SupportedOSPlatform("windows")]
    private async Task RunAsync(CancellationToken cancellationToken)
    {
        try
        {
            using PeriodicTimer timer = new(Interval);

            do
            {
                bool wasRunning = _game != null;

                if (wasRunning && HasEnded())
                    SetGame(null, IntPtr.Zero);

                FindGame();

                if (_game != null || wasRunning)
                    SnapshotAvailable?.Invoke(CreateSnapshot());
            }
            while (await timer.WaitForNextTickAsync(cancellationToken).ConfigureAwait(false));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            Trace.TraceError("The game detection stopped: {0}", exception);
        }
        finally
        {
            SetGame(null, IntPtr.Zero);
        }
    }

    /// <summary>
    /// Checks the program in front. Only a program that was not in front before needs a closer look.
    /// </summary>
    [SupportedOSPlatform("windows")]
    private void FindGame()
    {
        IntPtr window = GetForegroundWindow();

        if (window == IntPtr.Zero || GetWindowThreadProcessId(window, out int process) == 0)
            return;

        // Games often replace a small start window with the real one.
        if (process == _game)
            _gameWindow = window;

        if (process == _checkedProcess)
            return;

        _checkedProcess = process;

        if (process != _game && process != Environment.ProcessId && GameDetector.IsGame(WindowsProcessTable.GetPath(process)))
            SetGame(process, window);
    }

    private void SetGame(int? process, IntPtr window)
    {
        _frames?.Dispose();
        _frames = null;

        if (_gameProcess != IntPtr.Zero)
            CloseHandle(_gameProcess);

        // Windows can give the number of an ended game to a new program.
        if (process == null)
            _checkedProcess = 0;

        _game = process;
        _gameWindow = window;
        _gameProcess = process is { } id ? OpenProcess(QueryLimitedInformation, false, id) : IntPtr.Zero;
    }

    private GameSnapshot CreateSnapshot()
    {
        if (_game is not { } game)
            return GameSnapshot.None;

        double? framesPerSecond = null;

        if (_countFrames)
        {
            // The first reading only sets the starting point.
            if (_frames == null)
                _frames = new WindowsFrameCounter(game);
            else
                framesPerSecond = _frames.Read();
        }
        else
        {
            _frames?.Dispose();
            _frames = null;
        }

        return GetWindowRect(_gameWindow, out Rectangle bounds)
            ? new GameSnapshot(game, framesPerSecond, (bounds.Left + bounds.Right) / 2, (bounds.Top + bounds.Bottom) / 2)
            : new GameSnapshot(game, framesPerSecond);
    }

    private bool HasEnded()
    {
        // Windows still knows the program file of a running game that does not allow to be opened.
        return _gameProcess == IntPtr.Zero
            ? WindowsProcessTable.GetPath(_game.Value) == null
            : !GetExitCodeProcess(_gameProcess, out uint code) || code != StillActive;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Rectangle
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr window, out int processId);

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr window, out Rectangle bounds);

    [DllImport("kernel32.dll")]
    private static extern IntPtr OpenProcess(uint access, bool inheritHandle, int processId);

    [DllImport("kernel32.dll")]
    private static extern bool GetExitCodeProcess(IntPtr process, out uint exitCode);

    [DllImport("kernel32.dll")]
    private static extern bool CloseHandle(IntPtr handle);
}
