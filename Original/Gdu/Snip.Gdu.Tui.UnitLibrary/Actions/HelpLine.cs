namespace Snip.Gdu.Tui.Actions;

/// <summary>A line of the help.</summary>
/// <param name="Keys">The keys, in the 21 columns gdu gives them; empty for a heading.</param>
/// <param name="Description">What they do.</param>
/// <param name="ActionKey">The key looked up in <see cref="KeyActionCatalogue"/>; NUL when the UI itself handles the keys.</param>
internal sealed record HelpLine(string Keys, string Description, char ActionKey = '\0')
{
    /// <summary>Gets a value indicating whether the keys do nothing yet.</summary>
    public bool IsNotYetPorted => ActionKey != '\0' && KeyActionCatalogue.Find(ActionKey) is null;
}
