namespace Snip.Fzf.Process.Templates;

/// <summary>The flags written before a placeholder's body, as fzf's <c>placeholderFlags</c>.</summary>
[Flags]
public enum FzfPlaceholderFlags
{
    /// <summary>No flag.</summary>
    None = 0,

    /// <summary><c>+</c>: the marked items, or the current one when none is marked.</summary>
    Plus = 1,

    /// <summary><c>*</c>: every matching item.</summary>
    Asterisk = 2,

    /// <summary><c>s</c>: keep the white space around a field expression's text.</summary>
    PreserveSpace = 4,

    /// <summary><c>n</c>: the item's zero-based index in place of its text.</summary>
    Number = 8,

    /// <summary><c>f</c>: write the values to a temporary file and insert its path.</summary>
    File = 16,

    /// <summary><c>r</c>: insert the text unquoted.</summary>
    Raw = 32,

    /// <summary>The placeholder reads more than the current item (<c>{q}</c>, <c>{fzf:...}</c>), so a preview is updated even with no match.</summary>
    ForceUpdate = 64,
}
