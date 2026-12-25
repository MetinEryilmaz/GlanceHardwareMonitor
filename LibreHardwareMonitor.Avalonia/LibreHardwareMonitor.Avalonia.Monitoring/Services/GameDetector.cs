// SPDX-License-Identifier: MPL-2.0

using System.Runtime.Versioning;
using Microsoft.Win32;

namespace LibreHardwareMonitor.Avalonia.Monitoring.Services;

/// <summary>
/// Decides whether a program is a game.
/// </summary>
internal static class GameDetector
{
    /// <summary>
    /// The place where Windows remembers the games that its own Game Bar has recognized.
    /// </summary>
    private const string KnownGamesKey = @"System\GameConfigStore\Children";

    /// <summary>
    /// The folders where game stores install games.
    /// </summary>
    private static readonly string[] GameFolders =
    [
        @"\steamapps\common\",
        @"\Epic Games\",
        @"\XboxGames\",
        @"\GOG Games\",
        @"\GOG Galaxy\Games\",
        @"\Riot Games\",
        @"\Ubisoft Game Launcher\games\",
        @"\EA Games\"
    ];

    /// <summary>
    /// The parts of paths in those folders that belong to launchers and tools.
    /// </summary>
    private static readonly string[] ToolPaths =
    [
        @"\Epic Games\Launcher\",
        @"\Epic Games\UE_",
        @"\Epic Games\Epic Online Services\",
        @"\Riot Games\Riot Client\",
        @"\wallpaper_engine\",
        @"\SteamVR\",
        @"\Steamworks Shared\",
        @"\Blender\",
        @"\Aseprite\",
        @"\Krita\",
        @"\OBS Studio\",
        @"\Godot Engine\",
        @"\Soundpad\"
    ];

    /// <summary>
    /// The words in the names of programs that come with a game but are not the game.
    /// </summary>
    private static readonly string[] ToolNames = ["launcher", "crash", "setup", "install", "unitycrashhandler", "easyanticheat", "battleye", "redist"];

    /// <summary>
    /// Parts of paths that belong to anti-cheat and antivirus programs. They can mistake changes from outside for an attack.
    /// </summary>
    private static readonly string[] GuardPaths = ["easyanticheat", "battleye", @"\Riot Vanguard\", "faceit", "punkbuster", @"\Windows Defender\"];

    /// <summary>
    /// Checks a program file.
    /// </summary>
    /// <param name="path">The full path of the program.</param>
    /// <returns>Whether the program is a game.</returns>
    [SupportedOSPlatform("windows")]
    public static bool IsGame(string path)
    {
        if (string.IsNullOrEmpty(path) || Contains(path, ToolPaths) || Contains(Path.GetFileName(path), ToolNames))
            return false;

        return Contains(path, GameFolders) || IsMadeWithGameEngine(path) || IsKnownToWindows(path);
    }

    /// <summary>
    /// Checks whether other programs should leave a program alone, because it is a game or a guard.
    /// </summary>
    /// <param name="path">The path of the program file. A null value indicates that it is unknown.</param>
    /// <returns>Whether the program is a game, an anti-cheat program or an antivirus program.</returns>
    [SupportedOSPlatform("windows")]
    public static bool IsProtected(string path) => IsGame(path) || (path != null && Contains(path, GuardPaths));

    /// <summary>
    /// Recognizes games outside of the store folders by the files of the common game engines.
    /// </summary>
    private static bool IsMadeWithGameEngine(string path)
    {
        return Path.GetFileNameWithoutExtension(path).EndsWith("-Win64-Shipping", StringComparison.OrdinalIgnoreCase) ||
               File.Exists(Path.Combine(Path.GetDirectoryName(path), "UnityPlayer.dll"));
    }

    [SupportedOSPlatform("windows")]
    private static bool IsKnownToWindows(string path)
    {
        try
        {
            using RegistryKey games = Registry.CurrentUser.OpenSubKey(KnownGamesKey);

            foreach (string name in games?.GetSubKeyNames() ?? [])
            {
                using RegistryKey game = games.OpenSubKey(name);

                if (string.Equals(game?.GetValue("MatchedExeFullPath") as string, path, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            // Without the list, the folders and engine files still find most games.
        }

        return false;
    }

    private static bool Contains(string text, string[] parts) => Array.Exists(parts, part => text.Contains(part, StringComparison.OrdinalIgnoreCase));
}
