using Snip.Fzf.Render.Borders;

namespace Snip.Fzf.Render.Sections;

/// <summary>The label on a section's border.</summary>
/// <param name="Text">The label; an empty one draws nothing.</param>
/// <param name="Position">Where it sits on the border.</param>
public readonly record struct FzfSectionLabel(string Text, FzfLabelPosition Position)
{
    /// <summary>No label.</summary>
    public static FzfSectionLabel None { get; } = new(string.Empty, FzfLabelPosition.Center);
}
