// SPDX-License-Identifier: MPL-2.0

using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;

namespace LibreHardwareMonitor.Avalonia.UI.Controls;

/// <summary>
/// A text that keeps its digits on the same line as other numbers. Arrows often come from another font,
/// which would move the whole text up or down.
/// </summary>
public sealed class NumberText : TextBlock
{
    /// <inheritdoc/>
    protected override Type StyleKeyOverride => typeof(TextBlock);

    /// <inheritdoc/>
    protected override void RenderTextLayout(DrawingContext context, Point origin)
    {
        if (TextLayout.TextLines.Count > 0)
        {
            using TextLayout digits = new("0", new Typeface(FontFamily, FontStyle, FontWeight, FontStretch), FontSize, null, lineHeight: LineHeight);
            origin += new Point(0, digits.Baseline - TextLayout.Baseline);
        }

        base.RenderTextLayout(context, origin);
    }
}
