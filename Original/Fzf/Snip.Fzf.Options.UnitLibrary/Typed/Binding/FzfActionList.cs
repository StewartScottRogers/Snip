using System.Diagnostics.CodeAnalysis;
using System.Text;

namespace Snip.Fzf.Options.Typed.Binding;

/// <summary>
/// Reads a <c>+</c>-separated action list on its own, the output of fzf 0.76.0's <c>transform</c> and
/// <c>bg-transform</c> commands, as fzf's <c>parseSingleActionList</c> does and with the same checks as <c>--bind</c>.
/// </summary>
public static class FzfActionList
{
    /// <summary>Parses <paramref name="text"/>; an empty text, like a leading <c>+</c>, adds no action.</summary>
    /// <param name="text">The action list, such as <c>change-prompt(&gt; )+down</c>.</param>
    /// <param name="pressedCharacter">The character of the key that asked for the list; a bare <c>put</c> is allowed only when it is printable.</param>
    /// <param name="actions">The actions in order, when the list is valid.</param>
    /// <returns>Whether fzf accepts the list; it ignores one it does not.</returns>
    public static bool TryParse(string text, Rune pressedCharacter, [NotNullWhen(true)] out IReadOnlyList<FzfBoundAction>? actions)
    {
        ArgumentNullException.ThrowIfNull(text);
        try
        {
            actions = FzfBindingChecks.ParseSingleActionList(text, FzfKeyNames.IsPrintableCharacter(pressedCharacter.ToString()));
            return true;
        }
        catch (FzfOptionsException)
        {
            actions = null;
            return false;
        }
    }
}
