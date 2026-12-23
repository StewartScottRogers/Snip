using Snip.Gdu.Tui.Actions;

namespace Snip.Gdu.Tui;

/// <summary>The UI's keys as its help lists them, for <c>snip --ai-help</c>.</summary>
public static class GduTuiKeys
{
    /// <summary>Gets the keys that work: their names and gdu's description of what they do.</summary>
    public static IReadOnlyList<(string Keys, string Description)> Ported { get; } = KeysWhere(isNotYetPorted: false);

    /// <summary>Gets the keys that only answer that they are not yet ported.</summary>
    public static IReadOnlyList<(string Keys, string Description)> NotYetPorted { get; } = KeysWhere(isNotYetPorted: true);

    private static (string Keys, string Description)[] KeysWhere(bool isNotYetPorted) =>
        [.. HelpLines.All.Where(line => line.Keys.Length > 0 && line.IsNotYetPorted == isNotYetPorted).Select(line => (line.Keys.Trim(), line.Description))];
}
