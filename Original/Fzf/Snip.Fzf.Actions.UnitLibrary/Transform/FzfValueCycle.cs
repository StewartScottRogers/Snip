using System.Runtime.CompilerServices;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Transform;

/// <summary>
/// The <c>|</c>-separated values <c>change-nth</c> and <c>change-with-nth</c> step through, translated from
/// <c>nextValue</c> in fzf 0.76.0's <c>src/terminal.go</c> (MIT). fzf rewrites the bound action's argument so that the
/// value just applied is last; here the rewritten list is kept beside the action, one per binding.
/// </summary>
internal sealed class FzfValueCycle
{
    private readonly ConditionalWeakTable<FzfBoundAction, string[]> rotated = [];

    /// <summary>The next valid value after the current one, skipping invalid ones; the first valid one when no other is left.</summary>
    /// <param name="action">The action as bound.</param>
    /// <param name="isCurrent">Whether a valid value is the one in force.</param>
    /// <param name="isValid">Whether fzf accepts a value.</param>
    /// <returns>The value, which is invalid only when every value is.</returns>
    public string Next(FzfBoundAction action, Func<string, bool> isCurrent, Func<string, bool> isValid)
    {
        string[] values = rotated.TryGetValue(action, out string[]? kept) ? kept : (action.Argument ?? string.Empty).Split('|');
        string[] fromNext = RotatedToEndWith(values, value => isValid(value) && isCurrent(value));
        int pick = Array.FindIndex(fromNext, value => isValid(value) && !isCurrent(value));
        if (pick < 0)
        {
            return Array.Find(values, value => isValid(value)) ?? values[0];
        }

        rotated.AddOrUpdate(action, RotatedAfter(fromNext, pick));
        return fromNext[pick];
    }

    // The value in force is the last one after an earlier step, and otherwise the first that matches; without one the list stays.
    private static string[] RotatedToEndWith(string[] values, Predicate<string> isInForce) =>
        isInForce(values[^1]) ? values : RotatedAfter(values, Array.FindIndex(values, isInForce));

    private static string[] RotatedAfter(string[] values, int position) => [.. values[(position + 1)..], .. values[..(position + 1)]];
}
