using System.Collections.Immutable;

namespace Snip.Fzf.Options.Typed.Binding;

/// <summary>
/// fzf 0.76.0's keymap and expected keys, built from every <c>--bind</c> and <c>--expect</c> in the order read,
/// so the Actions part never parses a binding string.
/// </summary>
/// <param name="Bindings">
/// Each trigger bound, in the order first bound, with its final actions: a later binding of the same trigger
/// replaces its actions, and one whose action list starts with <c>+</c> appends to them.
/// </param>
/// <param name="Expect">The <c>--expect</c> keys, in the order given, each once.</param>
public sealed record FzfBindings(IReadOnlyList<FzfBinding> Bindings, IReadOnlyList<FzfBindingTrigger> Expect)
{
    /// <summary>The bindings and expected keys of parsed options, reading keys as fzf does on this platform.</summary>
    public static FzfBindings From(FzfOptions options) => From(options, OperatingSystem.IsWindows());

    /// <summary>
    /// The bindings and expected keys of parsed options; <paramref name="isWindows"/> says whether <c>ctrl-h</c> and
    /// <c>ctrl-alt-h</c> are keys of their own (Windows) or the same as <c>ctrl-backspace</c> and <c>ctrl-alt-backspace</c>.
    /// </summary>
    internal static FzfBindings From(FzfOptions options, bool isWindows) => new(Keymap(options, isWindows), ExpectedKeys(options, isWindows));

    private static IEnumerable<string?> OccurrencesOf(FzfOptions options, string name) =>
        options.InteractiveOccurrences.GetValueOrDefault(name, ImmutableList<string?>.Empty);

    private static List<FzfBinding> Keymap(FzfOptions options, bool isWindows)
    {
        Dictionary<FzfBindingTrigger, IReadOnlyList<FzfBoundAction>> keymap = [];
        List<FzfBindingTrigger> order = [];
        foreach (FzfBindingEntry entry in OccurrencesOf(options, "bind").SelectMany(value => FzfBindingChecks.ParseBinding(value!)))
        {
            FzfBindingTrigger trigger = FzfKeyNames.Trigger(entry.KeyName, isWindows);
            if (!keymap.TryGetValue(trigger, out IReadOnlyList<FzfBoundAction>? earlier))
            {
                order.Add(trigger);
                earlier = [];
            }

            keymap[trigger] = entry.KeepsEarlierActions ? [.. earlier, .. entry.Actions] : entry.Actions;
        }

        return [.. order.Select(trigger => new FzfBinding(trigger, keymap[trigger]))];
    }

    private static List<FzfBindingTrigger> ExpectedKeys(FzfOptions options, bool isWindows) =>
    [
        .. OccurrencesOf(options, "expect")
            .SelectMany(value => FzfValueChecks.ParseKeyNames(value!))
            .Select(key => FzfKeyNames.Trigger(key, isWindows))
            .Distinct(),
    ];
}
