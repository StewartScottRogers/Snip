namespace Snip.Gdu.Tui.Actions;

/// <summary>A line of the help.</summary>
/// <param name="Keys">The keys, in the 21 columns gdu gives them; empty for a heading.</param>
/// <param name="Description">What they do.</param>
/// <param name="ActionKey">The key looked up in <see cref="KeyActionCatalogue"/>; NUL when the UI itself handles the keys.</param>
internal sealed record HelpLine(string Keys, string Description, char ActionKey = '\0')
{
    /// <summary>Gets a value indicating whether the keys do nothing yet.</summary>
    public bool IsNotYetPorted => ActionKey != '\0' && KeyActionCatalogue.Find(ActionKey) is null;

    /// <summary>What the help writes after the description: that the keys are not ported, or gdu's words when an option disables them.</summary>
    /// <param name="options">The options.</param>
    public string Mark(GduTuiOptions options) => IsNotYetPorted ? " (not ported)" : DisabledMark(ActionKey, options);

    /// <summary>gdu's words after a key an option disables, empty for any other.</summary>
    /// <param name="key">The key.</param>
    /// <param name="options">The options.</param>
    internal static string DisabledMark(char key, GduTuiOptions options) => "deD".Contains(key)
        ? DeletionMark(options)
        : MarkWhen(("bo".Contains(key) && options.LaunchingIsDisabled) || (key == 'v' && options.ViewingIsDisabled));

    private static string DeletionMark(GduTuiOptions options) =>
        options.DeletionIsDisabledByTimeFilter && !options.DeletionIsDisabled ? " (disabled/filter)" : MarkWhen(options.DeletionIsDisabled);

    private static string MarkWhen(bool isDisabled) => isDisabled ? " (disabled)" : string.Empty;
}
