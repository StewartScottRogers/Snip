namespace Snip.Gdu.Tui.Actions.Viewing.Wrapping;

/// <summary>Whether a line may end between two characters.</summary>
internal enum LineBreak
{
    /// <summary>It may not.</summary>
    None,

    /// <summary>It may, where the line would be too long.</summary>
    Allowed,

    /// <summary>It does.</summary>
    Mandatory,
}
