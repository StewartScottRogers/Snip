namespace Snip.Fzf.Terminal.Model;

/// <summary>The modifier keys held with a key or mouse action, as fzf names them in <c>ctrl-</c>, <c>alt-</c> and <c>shift-</c>.</summary>
[Flags]
public enum FzfKeyModifiers
{
    /// <summary>No modifier.</summary>
    None = 0,

    /// <summary>Control (<c>ctrl-</c>).</summary>
    Ctrl = 1,

    /// <summary>Alt or Meta (<c>alt-</c>), sent by terminals as an Escape before the key.</summary>
    Alt = 2,

    /// <summary>Shift (<c>shift-</c>).</summary>
    Shift = 4,
}
