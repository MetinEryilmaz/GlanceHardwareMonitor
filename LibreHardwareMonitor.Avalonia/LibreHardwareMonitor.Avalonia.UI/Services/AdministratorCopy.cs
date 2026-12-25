// SPDX-License-Identifier: MPL-2.0

using System.ComponentModel;
using System.Diagnostics;
using BlackSharp.Platform.Startup.Models;
using LibreHardwareMonitor.Avalonia.Mvvm.Models;

namespace LibreHardwareMonitor.Avalonia.UI.Services;

/// <summary>
/// Starts a second copy with administrator rights. Windows asks the user first.
/// </summary>
public static class AdministratorCopy
{
    /// <summary>
    /// The argument that opens the main window, even if the application is set to start minimized.
    /// </summary>
    internal const string OpenArgument = "--open";

    /// <summary>
    /// The argument for a copy without a window that only changes the sign-in entry.
    /// </summary>
    private const string SignInArgument = "--change-sign-in";

    /// <summary>
    /// Starts a copy that replaces this one.
    /// </summary>
    /// <returns>Whether the copy was started. Returns false if the user declined.</returns>
    internal static bool TryStart()
    {
        using Process process = Start(OpenArgument);
        return process != null;
    }

    /// <summary>
    /// Lets a copy with administrator rights change the sign-in entry and waits for it.
    /// </summary>
    /// <param name="userSid">The security identifier of the user who owns the entry.</param>
    /// <param name="enabled">Whether the application should start at sign-in.</param>
    /// <param name="priority">The process priority for the start at sign-in.</param>
    /// <param name="asAdministrator">Whether the application should start with administrator rights.</param>
    /// <returns>Whether the entry was changed. Returns false if the user declined.</returns>
    internal static bool TryChangeSignIn(string userSid, bool enabled, StartupPriority priority, bool asAdministrator)
    {
        using Process process = Start(SignInArgument, userSid, enabled.ToString(), priority.ToString(), asAdministrator.ToString());

        if (process == null)
            return false;

        process.WaitForExit();
        return process.ExitCode == 0;
    }

    /// <summary>
    /// Changes the sign-in entry if this copy was started for that.
    /// </summary>
    /// <param name="args">The command-line arguments.</param>
    /// <param name="exitCode">The exit code for the copy that waits. Zero indicates success.</param>
    /// <returns>Whether this copy is done and has to end.</returns>
    public static bool TryRunTask(string[] args, out int exitCode)
    {
        exitCode = 0;

        if (args.FirstOrDefault() != SignInArgument)
            return false;

        exitCode = 1;

        if (!OperatingSystem.IsWindows() ||
            args.Length != 5 ||
            !bool.TryParse(args[2], out bool enabled) ||
            !Enum.TryParse(args[3], out StartupPriority priority) ||
            !bool.TryParse(args[4], out bool asAdministrator))
        {
            return true;
        }

        try
        {
            AppStartupService.ChangeWindowsEntry(args[1], enabled, priority, asAdministrator);
            exitCode = 0;
        }
        catch (Exception exception)
        {
            Trace.TraceError("Could not change the sign-in entry: {0}", exception);
        }

        return true;
    }

    private static Process Start(params string[] arguments)
    {
        StartupCommand command = AppStartupService.CreateStartupCommand();

        ProcessStartInfo start = new(command.ExecutablePath)
        {
            UseShellExecute = true,
            Verb = "runas",
            WorkingDirectory = command.WorkingDirectory
        };

        foreach (string argument in command.Arguments.Concat(arguments))
            start.ArgumentList.Add(argument);

        try
        {
            return Process.Start(start);
        }
        catch (Win32Exception exception)
        {
            Trace.TraceWarning("Could not start with administrator rights: {0}", exception.Message);
            return null;
        }
    }
}
