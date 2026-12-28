using Snip.Gdu.Tui.Actions;

namespace Snip.Gdu.Tui;

/// <summary>The UI's keys as its help lists them, for <c>snip --ai-help</c>.</summary>
public static class GduTuiKeys
{
    /// <summary>Gets the keys: their names and gdu's description of what they do.</summary>
    public static IReadOnlyList<(string Keys, string Description)> All { get; } =
        [.. HelpLines.All.Where(line => line.Keys.Length > 0).Select(line => (line.Keys.Trim(), line.Description))];
}
