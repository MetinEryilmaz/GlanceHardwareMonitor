// SPDX-License-Identifier: MPL-2.0

namespace LibreHardwareMonitor.Avalonia.UI.Controls;

/// <summary>
/// A control that remembers the largest size of its content.
/// </summary>
internal interface ISteadySize
{
    /// <summary>
    /// Forgets the remembered size, because the content looks different now.
    /// </summary>
    void Forget();
}
