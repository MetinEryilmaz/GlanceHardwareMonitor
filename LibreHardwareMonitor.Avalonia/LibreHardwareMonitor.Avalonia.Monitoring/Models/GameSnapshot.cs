// SPDX-License-Identifier: MPL-2.0

namespace LibreHardwareMonitor.Avalonia.Monitoring.Models;

/// <summary>
/// The game that is running and how fast it draws.
/// </summary>
/// <param name="ProcessId">The process identifier of the game. A null value indicates that no game is running.</param>
/// <param name="FramesPerSecond">The frames drawn per second. A null value indicates that they could not be read.</param>
/// <param name="ScreenX">A horizontal position on the screen that shows the game, in pixels.</param>
/// <param name="ScreenY">A vertical position on the screen that shows the game, in pixels.</param>
public sealed record GameSnapshot(int? ProcessId, double? FramesPerSecond = null, int ScreenX = 0, int ScreenY = 0)
{
    /// <summary>
    /// The snapshot for a PC without a running game.
    /// </summary>
    public static GameSnapshot None { get; } = new((int?)null);

    /// <summary>
    /// Gets whether a game is running.
    /// </summary>
    public bool IsRunning => ProcessId != null;
}
