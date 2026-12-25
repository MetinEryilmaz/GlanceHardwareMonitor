// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;
using Avalonia;
using Microsoft.Win32;

namespace LibreHardwareMonitor.Avalonia.UI.Services;

/// <summary>
/// A horizontal taskbar of Windows.
/// </summary>
internal sealed class Taskbar
{
    private const uint RootWindow = 2;
    private const string PersonalizeKey = @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
    private const string TaskbarKey = @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";

    private readonly IntPtr _handle;

    private Taskbar(IntPtr handle, PixelRect bounds)
    {
        _handle = handle;
        Bounds = bounds;
    }

    /// <summary>
    /// Gets whether Windows draws the taskbar in a light colour.
    /// </summary>
    public static bool IsLight => OperatingSystem.IsWindows() && Registry.GetValue(PersonalizeKey, "SystemUsesLightTheme", 0) is 1;

    /// <summary>
    /// Gets whether the icons start at the left edge. Windows 10 has no other choice.
    /// </summary>
    public static bool HasIconsAtLeft => OperatingSystem.IsWindows() &&
                                         (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000) || Registry.GetValue(TaskbarKey, "TaskbarAl", 1) is 0);

    /// <summary>
    /// Gets the place in screen pixels.
    /// </summary>
    public PixelRect Bounds { get; }

    /// <summary>
    /// Finds the taskbar of a display.
    /// </summary>
    /// <param name="display">The upper left corner of the display. A null value selects the main display.</param>
    /// <returns>The taskbar. Returns the one of the main display if the other display has none, and null if there is no horizontal taskbar.</returns>
    public static Taskbar Find(PixelPoint? display)
    {
        if (!OperatingSystem.IsWindows())
            return null;

        if (display is { } corner)
        {
            IntPtr monitor = MonitorFromPoint(new NativePoint { X = corner.X, Y = corner.Y }, 0);
            IntPtr window = IntPtr.Zero;

            while ((window = FindWindowEx(IntPtr.Zero, window, "Shell_SecondaryTrayWnd", null)) != IntPtr.Zero)
            {
                if (MonitorFromWindow(window, 0) == monitor)
                    return Create(window);
            }
        }

        return Create(FindWindowEx(IntPtr.Zero, IntPtr.Zero, "Shell_TrayWnd", null));
    }

    /// <summary>
    /// Checks whether the user can see the taskbar at a place. Another window can cover it, or it can be hidden.
    /// </summary>
    /// <param name="point">The place in screen pixels.</param>
    /// <returns>Whether the taskbar is on top there.</returns>
    public bool IsVisibleAt(PixelPoint point) => GetAncestor(WindowFromPoint(new NativePoint { X = point.X, Y = point.Y }), RootWindow) == _handle;

    private static Taskbar Create(IntPtr handle)
    {
        if (handle == IntPtr.Zero || !GetWindowRect(handle, out NativeRect rect))
            return null;

        PixelRect bounds = new(rect.Left, rect.Top, rect.Right - rect.Left, rect.Bottom - rect.Top);
        return bounds.Width > bounds.Height ? new Taskbar(handle, bounds) : null;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [DllImport("user32.dll", EntryPoint = "FindWindowExW", CharSet = CharSet.Unicode)]
    private static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string className, string title);

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr window, out NativeRect rect);

    [DllImport("user32.dll")]
    private static extern IntPtr WindowFromPoint(NativePoint point);

    [DllImport("user32.dll")]
    private static extern IntPtr GetAncestor(IntPtr window, uint kind);

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromPoint(NativePoint point, uint fallback);

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr window, uint fallback);
}
