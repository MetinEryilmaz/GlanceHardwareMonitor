// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;
using Avalonia.Controls;

namespace LibreHardwareMonitor.Avalonia.UI.Services;

/// <summary>
/// Places windows in ways that Avalonia does not offer. Does nothing outside Windows.
/// </summary>
internal static class NativeWindow
{
    private const int ExtendedStyle = -20;
    private const long ClickThrough = 0x00000020;
    private const long ToolWindow = 0x00000080;
    private const long Layered = 0x00080000;
    private const long NeverActive = 0x08000000;

    private const uint KeepPlaceAndFocus = 0x0001 | 0x0002 | 0x0010;
    private const uint PreviousInOrder = 3;
    private const int MaximizeCommand = 3;
    private const int RestoreCommand = 9;
    private const uint ForegroundChanged = 0x0003;

    private static readonly IntPtr AlwaysOnTop = new(-1);
    private static readonly IntPtr NotAlwaysOnTop = new(-2);

    private delegate void WindowEventHandler(IntPtr hook, uint id, IntPtr window, int objectId, int childId, uint thread, uint time);

    /// <summary>
    /// Keeps a window out of the window switcher and lets the active program keep the keyboard.
    /// </summary>
    /// <param name="window">The open window.</param>
    /// <param name="isClickThrough">Whether clicks go to the program below.</param>
    public static void MakePassive(Window window, bool isClickThrough)
    {
        if (!TryGetHandle(window, out IntPtr handle))
            return;

        long style = GetWindowLongPtr(handle, ExtendedStyle).ToInt64() | ToolWindow | NeverActive;

        if (isClickThrough)
            style |= ClickThrough | Layered;

        SetWindowLongPtr(handle, ExtendedStyle, new IntPtr(style));
    }

    /// <summary>
    /// Opens a minimized window at its previous size. A maximized window becomes maximized again.
    /// </summary>
    /// <param name="window">The window.</param>
    public static void Restore(Window window)
    {
        if (window.WindowState != WindowState.Minimized)
            return;

        if (TryGetHandle(window, out IntPtr handle))
            ShowWindow(handle, RestoreCommand);
        else
            window.WindowState = WindowState.Normal;
    }

    /// <summary>
    /// Fills the screen with a window again that was maximized before it was hidden.
    /// </summary>
    /// <param name="window">The open window.</param>
    public static void Maximize(Window window)
    {
        if (TryGetHandle(window, out IntPtr handle))
            ShowWindow(handle, MaximizeCommand);
        else
            window.WindowState = WindowState.Maximized;
    }

    /// <summary>
    /// Puts a window above all others.
    /// </summary>
    /// <param name="window">The open window.</param>
    public static void BringToTop(Window window)
    {
        if (TryGetHandle(window, out IntPtr handle))
            SetWindowPos(handle, AlwaysOnTop, 0, 0, 0, 0, KeepPlaceAndFocus);
    }

    /// <summary>
    /// Puts a window directly above the desktop, so that it lies behind all programs but stays visible when Windows shows the desktop.
    /// </summary>
    /// <param name="window">The open window.</param>
    public static void PlaceOnDesktop(Window window)
    {
        if (!TryGetHandle(window, out IntPtr handle))
            return;

        IntPtr desktop = FindDesktop();
        IntPtr above = desktop == IntPtr.Zero ? new IntPtr(1) : GetWindow(desktop, PreviousInOrder);

        if (above == handle)
            return;

        SetWindowPos(handle, NotAlwaysOnTop, 0, 0, 0, 0, KeepPlaceAndFocus);
        SetWindowPos(handle, above, 0, 0, 0, 0, KeepPlaceAndFocus);
    }

    /// <summary>
    /// Calls back on the current thread whenever another window becomes active.
    /// </summary>
    /// <param name="changed">The callback.</param>
    /// <returns>An object that ends the calls.</returns>
    public static IDisposable WatchActiveWindow(Action changed) => OperatingSystem.IsWindows() ? new ActiveWindowWatcher(changed) : null;

    private static bool TryGetHandle(Window window, out IntPtr handle)
    {
        handle = OperatingSystem.IsWindows() ? window.TryGetPlatformHandle()?.Handle ?? IntPtr.Zero : IntPtr.Zero;
        return handle != IntPtr.Zero;
    }

    /// <summary>
    /// Finds the window with the desktop icons. Windows moves the icons to another window for some wallpapers.
    /// </summary>
    private static IntPtr FindDesktop()
    {
        IntPtr desktop = FindWindowEx(IntPtr.Zero, IntPtr.Zero, "Progman", null);

        if (HasIcons(desktop))
            return desktop;

        IntPtr worker = IntPtr.Zero;

        while ((worker = FindWindowEx(IntPtr.Zero, worker, "WorkerW", null)) != IntPtr.Zero)
        {
            if (HasIcons(worker))
                return worker;
        }

        return desktop;
    }

    private static bool HasIcons(IntPtr window) => window != IntPtr.Zero && FindWindowEx(window, IntPtr.Zero, "SHELLDLL_DefView", null) != IntPtr.Zero;

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    private static extern IntPtr GetWindowLongPtr(IntPtr window, int index);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
    private static extern IntPtr SetWindowLongPtr(IntPtr window, int index, IntPtr value);

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr window, IntPtr insertAfter, int x, int y, int width, int height, uint flags);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr window, int command);

    [DllImport("user32.dll")]
    private static extern IntPtr GetWindow(IntPtr window, uint relation);

    [DllImport("user32.dll", EntryPoint = "FindWindowExW", CharSet = CharSet.Unicode)]
    private static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string className, string title);

    [DllImport("user32.dll")]
    private static extern IntPtr SetWinEventHook(uint first, uint last, IntPtr module, WindowEventHandler handler, uint process, uint thread, uint flags);

    [DllImport("user32.dll")]
    private static extern bool UnhookWinEvent(IntPtr hook);

    private sealed class ActiveWindowWatcher : IDisposable
    {
        // Windows keeps calling this handler, so it must not be collected.
        private readonly WindowEventHandler _handler;
        private readonly IntPtr _hook;

        public ActiveWindowWatcher(Action changed)
        {
            _handler = (_, _, _, _, _, _, _) => changed();
            _hook = SetWinEventHook(ForegroundChanged, ForegroundChanged, IntPtr.Zero, _handler, 0, 0, 0);
        }

        public void Dispose() => UnhookWinEvent(_hook);
    }
}
