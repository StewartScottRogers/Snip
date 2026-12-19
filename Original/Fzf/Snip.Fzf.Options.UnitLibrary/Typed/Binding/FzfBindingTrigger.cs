namespace Snip.Fzf.Options.Typed.Binding;

/// <summary>
/// One key chord, finder event or timer that a <c>--bind</c> binding answers or an <c>--expect</c> key names.
/// Two names fzf 0.76.0 reads as the same event give equal triggers: <see cref="Name"/> is the event's one
/// spelling, so <c>return</c>, <c>ctrl-m</c> and <c>enter</c> are all <c>enter</c>.
/// </summary>
/// <param name="Kind">Whether this is a key, a finder event or a timer.</param>
/// <param name="Name">
/// The trigger's one spelling: a key in lower case (<c>ctrl-a</c>, <c>shift-tab</c>, <c>page-up</c>,
/// <c>ctrl-alt-m</c> for <c>alt-enter</c>), except a character key and the character of <c>alt-</c>, which
/// keep their case (<c>A</c>, <c>alt-J</c>), and <c>space</c> and <c>alt-space</c> for the space bar; an
/// event's name (<c>change</c>, <c>backward-eof</c>); or <c>every</c> for a timer.
/// </param>
/// <param name="Interval">A timer's interval, as fzf rounds it to whole milliseconds and at least 10; zero otherwise.</param>
public readonly record struct FzfBindingTrigger(FzfBindingTriggerKind Kind, string Name, TimeSpan Interval)
{
    /// <summary>A key chord or mouse action, by its one spelling.</summary>
    public static FzfBindingTrigger Key(string name) => new(FzfBindingTriggerKind.Key, name, TimeSpan.Zero);

    /// <summary>A finder event, by its name.</summary>
    public static FzfBindingTrigger Event(string name) => new(FzfBindingTriggerKind.Event, name, TimeSpan.Zero);

    /// <summary>A timer that fires every <paramref name="interval"/>.</summary>
    public static FzfBindingTrigger Every(TimeSpan interval) => new(FzfBindingTriggerKind.Every, "every", interval);
}
