namespace Snip.Eza.Sorting;

/// <summary>
/// Decides which entries eza 0.23.5 hides without <c>-a</c>. Measured on Windows: a name starting with <c>.</c> or
/// <c>_</c>, or an entry with the Hidden attribute. On Linux and macOS a name starting with <c>.</c>.
/// </summary>
public static class HiddenEntryRule
{
    /// <summary>Returns whether eza hides <paramref name="entry"/> without <c>-a</c>.</summary>
    /// <param name="entry">The entry.</param>
    /// <param name="windowsRules">True to apply eza's Windows rule, false for its Linux and macOS rule.</param>
    /// <returns>True when the entry is hidden.</returns>
    public static bool IsHidden(EzaEntry entry, bool windowsRules)
    {
        if (entry.Name.StartsWith('.'))
        {
            return true;
        }

        return windowsRules && (entry.Name.StartsWith('_') || HasHiddenAttribute(entry));
    }

    private static bool HasHiddenAttribute(EzaEntry entry) =>
        entry.Metadata.WindowsAttributes is FileAttributes attributes && attributes.HasFlag(FileAttributes.Hidden);
}
