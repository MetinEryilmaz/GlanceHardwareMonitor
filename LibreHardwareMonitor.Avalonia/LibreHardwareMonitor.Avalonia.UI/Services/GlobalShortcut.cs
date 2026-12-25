// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;
using LibreHardwareMonitor.Avalonia.Mvvm.Models;

namespace LibreHardwareMonitor.Avalonia.UI.Services;

/// <summary>
/// Listens for a key combination while any program is in front. Windows only.
/// </summary>
internal sealed class GlobalShortcut : IDisposable
{
    private const uint Alt = 0x0001;
    private const uint Control = 0x0002;
    private const uint Shift = 0x0004;
    private const uint NoRepeat = 0x4000;
    private const uint HotKeyMessage = 0x0312;
    private const uint QuitMessage = 0x0012;

    private Thread _thread;
    private uint _threadId;

    /// <summary>
    /// Raised on a background thread when the keys are pressed.
    /// </summary>
    public event Action Pressed;

    /// <summary>
    /// Replaces the current keys.
    /// </summary>
    /// <param name="shortcut">The new keys.</param>
    /// <returns>Whether the keys work. They do not if another program already uses them.</returns>
    public bool Register(OverlayShortcut shortcut)
    {
        Dispose();

        if (!OperatingSystem.IsWindows() || shortcut == OverlayShortcut.Off)
            return true;

        uint modifiers = Control | NoRepeat | (shortcut == OverlayShortcut.CtrlAltO ? Alt : Shift);
        bool isRegistered = false;
        using ManualResetEventSlim ready = new();

        // Windows sends the key presses to the thread that asked for them. An own thread keeps them away from the windows.
        _thread = new Thread(() =>
        {
            isRegistered = RegisterHotKey(IntPtr.Zero, 1, modifiers, 'O');
            _threadId = GetCurrentThreadId();

            // The first look creates the queue that receives the messages.
            PeekMessage(out _, IntPtr.Zero, 0, 0, 0);
            ready.Set();

            if (!isRegistered)
                return;

            while (GetMessage(out Message message, IntPtr.Zero, 0, 0) > 0)
            {
                if (message.Id == HotKeyMessage)
                    Pressed?.Invoke();
            }

            UnregisterHotKey(IntPtr.Zero, 1);
        })
        {
            IsBackground = true,
            Name = "Overlay shortcut"
        };

        _thread.Start();
        ready.Wait();

        return isRegistered;
    }

    /// <summary>
    /// Stops listening.
    /// </summary>
    public void Dispose()
    {
        if (_thread == null)
            return;

        PostThreadMessage(_threadId, QuitMessage, IntPtr.Zero, IntPtr.Zero);
        _thread.Join();
        _thread = null;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Message
    {
        public IntPtr Window;
        public uint Id;
        public IntPtr WordParameter;
        public IntPtr LongParameter;
        public uint Time;
        public int X;
        public int Y;
    }

    [DllImport("user32.dll")]
    private static extern bool RegisterHotKey(IntPtr window, int id, uint modifiers, uint key);

    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(IntPtr window, int id);

    [DllImport("user32.dll", EntryPoint = "GetMessageW")]
    private static extern int GetMessage(out Message message, IntPtr window, uint first, uint last);

    [DllImport("user32.dll", EntryPoint = "PeekMessageW")]
    private static extern bool PeekMessage(out Message message, IntPtr window, uint first, uint last, uint remove);

    [DllImport("user32.dll", EntryPoint = "PostThreadMessageW")]
    private static extern bool PostThreadMessage(uint thread, uint message, IntPtr wordParameter, IntPtr longParameter);

    [DllImport("kernel32.dll")]
    private static extern uint GetCurrentThreadId();
}
