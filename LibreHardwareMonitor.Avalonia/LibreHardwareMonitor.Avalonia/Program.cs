// SPDX-License-Identifier: MPL-2.0

using Avalonia;
using LibreHardwareMonitor.Avalonia.UI.Application;
using LibreHardwareMonitor.Avalonia.UI.Services;

namespace LibreHardwareMonitor.Avalonia;

/// <summary>
/// Provides the desktop application entry point.
/// </summary>
internal static class Program
{
    /// <summary>
    /// Starts the desktop application, or shows the window of the copy that already runs.
    /// </summary>
    /// <param name="args">The command-line arguments.</param>
    /// <returns>The exit code. Zero indicates success.</returns>
    [STAThread]
    private static int Main(string[] args)
    {
        if (AdministratorCopy.TryRunTask(args, out int exitCode))
            return exitCode;

        using SingleInstance instance = SingleInstance.Claim();

        if (instance == null)
            return 0;

        return BuildAvaloniaApp()
            .AfterSetup(builder => ((App)builder.Instance).SingleInstance = instance)
            .StartWithClassicDesktopLifetime(args);
    }

    /// <summary>
    /// Configures the desktop renderer and application services.
    /// </summary>
    /// <returns>The configured Avalonia application builder.</returns>
    private static AppBuilder BuildAvaloniaApp()
    {
        return AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace();
    }
}
