// SPDX-License-Identifier: MPL-2.0

using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;
using LibreHardwareMonitor.Avalonia.Monitoring.Models;
using LanguageResources = LibreHardwareMonitor.Avalonia.Localization.Resources.Resources;

namespace LibreHardwareMonitor.Avalonia.Monitoring.Services;

/// <summary>
/// The place of a process in the app breakdown.
/// </summary>
/// <param name="GroupKey">The identifier of the group.</param>
/// <param name="GroupName">The display name of the group.</param>
/// <param name="Kind">The kind of group.</param>
/// <param name="AppKey">The identifier of the app within the group.</param>
/// <param name="AppName">The display name of the app.</param>
/// <param name="StartedBy">The name of the other group that started the app. A null value indicates that there is none.</param>
/// <param name="IsUnityEditor">Whether the process is a Unity editor that can report its unused memory.</param>
/// <param name="CanRelease">Whether the memory of the process can be released.</param>
internal sealed record AppIdentity(string GroupKey,
    string GroupName,
    AppGroupKind Kind,
    string AppKey,
    string AppName,
    string StartedBy,
    bool IsUnityEditor,
    bool CanRelease);

/// <summary>
/// Decides which group and app a process belongs to.
/// </summary>
internal sealed class AppClassifier
{
    private const string WindowsKey = "windows";
    private const string UnityKey = "unity";

    /// <summary>
    /// Programs that other apps run as helpers. They count towards the app that started them.
    /// </summary>
    private static readonly HashSet<string> Helpers = new(StringComparer.OrdinalIgnoreCase)
    {
        "bash", "bun", "cmd", "conhost", "crashpad_handler", "dotnet", "git", "git-remote-https", "java", "msbuild", "msedgewebview2",
        "node", "openconsole", "powershell", "pwsh", "python", "pythonw", "sh", "unitycrashhandler32", "unitycrashhandler64",
        "uv", "uvx", "vbcscompiler", "werfault", "wsl"
    };

    /// <summary>
    /// Publishers whose programs form one group although their product names differ.
    /// </summary>
    private static readonly (string Publisher, string Group)[] Publishers =
    {
        ("Anthropic", "Claude"),
        ("ASUS", "ASUS"),
        ("NVIDIA", "NVIDIA"),
        ("Opera", "Opera"),
        ("Unity Technologies", "Unity"),
        ("Valve", "Steam")
    };

    private static readonly Regex ProjectArgument = new("-(?:projectPath|createProject)\"?\\s+(?:\"([^\"]+)\"|(\\S+))",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static readonly string WindowsFolder = Environment.GetFolderPath(Environment.SpecialFolder.Windows) + "\\";

    private static readonly string[] ProgramFolders =
    {
        Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles) + "\\",
        Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86) + "\\"
    };

    /// <summary>
    /// The version details of each program file seen so far.
    /// </summary>
    private readonly Dictionary<string, ProgramFile> _files = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Finds the group and app of a process.
    /// </summary>
    /// <param name="process">The process.</param>
    /// <param name="parent">The place of the process that started it. A null value indicates that it is unknown.</param>
    /// <returns>The place of the process in the breakdown.</returns>
    public AppIdentity Classify(ProcessSample process, AppIdentity parent)
    {
        string path = WindowsProcessTable.GetPath(process.Id);
        ProgramFile file = GetFile(path);
        string program = Path.GetFileNameWithoutExtension(process.Name);

        (string groupKey, string groupName, AppGroupKind kind) = FindGroup(path, file, program);

        bool hasAppParent = parent != null && parent.Kind == AppGroupKind.App;

        // Count helpers towards the app that started them.
        if (hasAppParent && (Helpers.Contains(program) || file.Product == "Node.js"))
            (groupKey, groupName, kind) = (parent.GroupKey, parent.GroupName, parent.Kind);

        string appName = file.Description ?? program;
        string appKey = appName.ToLowerInvariant();
        bool isUnityEditor = false;

        if (groupKey == UnityKey)
        {
            if (program.StartsWith("relay_win", StringComparison.OrdinalIgnoreCase))
            {
                appKey = "relay";
                appName = LanguageResources.AppsUnityRelay;
            }
            else if (program.Equals("Unity", StringComparison.OrdinalIgnoreCase))
            {
                string commandLine = WindowsProcessTable.GetCommandLine(process.Id);

                if (commandLine.Contains("AssetImportWorker", StringComparison.OrdinalIgnoreCase))
                {
                    appKey = "importworker";
                    appName = LanguageResources.AppsUnityImportWorkers;
                }
                else
                {
                    isUnityEditor = true;
                    Match match = ProjectArgument.Match(commandLine);

                    if (match.Success)
                    {
                        string project = (match.Groups[1].Success ? match.Groups[1].Value : match.Groups[2].Value).Replace('/', '\\').TrimEnd('\\');

                        appKey = "editor:" + project.ToLowerInvariant();
                        appName = string.Format(CultureInfo.CurrentCulture, LanguageResources.AppsUnityEditorFormat, Path.GetFileName(project));
                    }
                }
            }
        }

        string startedBy = hasAppParent && parent.GroupKey != groupKey ? parent.GroupName : null;

        return new AppIdentity(groupKey, groupName, kind, $"{groupKey}/{appKey}/{startedBy}", appName, startedBy, isUnityEditor, kind == AppGroupKind.App && !file.IsProtected);
    }

    private static (string Key, string Name, AppGroupKind Kind) FindGroup(string path, ProgramFile file, string program)
    {
        if (program.StartsWith("relay_win", StringComparison.OrdinalIgnoreCase) || program.Equals("Unity", StringComparison.OrdinalIgnoreCase))
            return (UnityKey, "Unity", AppGroupKind.App);

        // The memory compression store and the registry have a name instead of a path.
        if (path == null || !path.Contains('\\') || path.StartsWith(WindowsFolder, StringComparison.OrdinalIgnoreCase) || file.IsWindows)
            return (WindowsKey, "Windows", AppGroupKind.Windows);

        string folder = file.Product == null ? GetProgramFolder(path) : null;

        foreach ((string publisher, string group) in Publishers)
        {
            if (StartsWith(file.Company, publisher) || StartsWith(folder, publisher))
                return (group.ToLowerInvariant(), group, AppGroupKind.App);
        }

        string name = file.Product ?? folder ?? file.Description ?? program;

        return (name.ToLowerInvariant(), name, AppGroupKind.App);
    }

    /// <summary>
    /// Gets the name of the folder that a program is installed in.
    /// </summary>
    /// <param name="path">The path of the program file.</param>
    /// <returns>The folder name. A null value indicates that the program is not in a program folder.</returns>
    private static string GetProgramFolder(string path)
    {
        foreach (string folder in ProgramFolders)
        {
            if (path.StartsWith(folder, StringComparison.OrdinalIgnoreCase) && path.IndexOf('\\', folder.Length) is > 0 and var end)
                {
                string name = path[folder.Length..end];

                // These hold programs of many publishers.
                return name is "WindowsApps" or "Common Files" ? null : name;
            }
        }

        return null;
    }

    private static bool StartsWith(string text, string start) => text != null && text.StartsWith(start, StringComparison.OrdinalIgnoreCase);

    private ProgramFile GetFile(string path)
    {
        if (path == null)
            return ProgramFile.Unknown;

        if (_files.TryGetValue(path, out ProgramFile file))
            return file;

        try
        {
            FileVersionInfo version = FileVersionInfo.GetVersionInfo(path);
            string product = Clean(version.ProductName);
            string company = Clean(version.CompanyName);

            file = new ProgramFile(product,
                Clean(version.FileDescription),
                company,
                StartsWith(company, "Microsoft") && product != null && product.Contains("Windows Operating System", StringComparison.OrdinalIgnoreCase),
                OperatingSystem.IsWindows() && GameDetector.IsProtected(path));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            file = ProgramFile.Unknown;
        }

        _files[path] = file;

        return file;
    }

    /// <summary>
    /// Removes trademark signs and surrounding space.
    /// </summary>
    /// <param name="text">The text from the program file.</param>
    /// <returns>The cleaned text. A null value indicates that nothing is left.</returns>
    private static string Clean(string text)
    {
        text = text?.Replace("®", string.Empty).Replace("™", string.Empty).Replace("(R)", string.Empty).Replace("  ", " ").Trim();

        return string.IsNullOrEmpty(text) ? null : text;
    }

    /// <summary>
    /// The version details of a program file.
    /// </summary>
    private sealed record ProgramFile(string Product, string Description, string Company, bool IsWindows, bool IsProtected)
    {
        public static readonly ProgramFile Unknown = new(null, null, null, false, false);
    }
}
