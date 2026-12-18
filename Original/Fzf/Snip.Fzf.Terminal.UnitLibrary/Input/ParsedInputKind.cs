namespace Snip.Fzf.Terminal.Input;

/// <summary>What a <see cref="ParsedInput"/> holds.</summary>
internal enum ParsedInputKind
{
    /// <summary>Bytes fzf reads and drops (its <c>Invalid</c> event).</summary>
    Ignored,

    /// <summary>A key.</summary>
    Key,

    /// <summary>A mouse report or cursor position report.</summary>
    Event,

    /// <summary><c>ESC[200~</c>: what follows up to <c>ESC[201~</c> was pasted.</summary>
    PasteBegin,

    /// <summary><c>ESC[201~</c> with no paste begun, which fzf ignores.</summary>
    PasteEnd,
}
