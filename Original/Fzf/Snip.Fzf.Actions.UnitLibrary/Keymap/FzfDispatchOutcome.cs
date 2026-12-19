namespace Snip.Fzf.Actions.Keymap;

/// <summary>How a round of <see cref="FzfActionDispatcher"/> ended.</summary>
public enum FzfDispatchOutcome
{
    /// <summary>Every action ran, and the <c>change</c>, <c>backward-eof</c> and <c>multi</c> events the round raised.</summary>
    Completed,

    /// <summary>An action returned <see cref="Registry.FzfActionResult.Stop"/>; nothing after it ran.</summary>
    Stopped,

    /// <summary>The trigger is an <c>--expect</c> key: no action ran, and the finder accepts and prints the key.</summary>
    ExpectedKey,
}
