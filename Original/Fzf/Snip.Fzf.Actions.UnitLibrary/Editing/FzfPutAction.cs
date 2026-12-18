using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Editing;

/// <summary>
/// fzf's <c>put</c>: <c>put(...)</c> inserts its text at the cursor and moves past it; a bare <c>put</c>, which only a
/// character key may be bound to, types the pressed key's character, as an unbound character key does (measured:
/// <c>a:put</c> then <c>a</c> <c>b</c> gives <c>ab</c>; <c>put()</c> changes nothing).
/// </summary>
internal sealed class FzfPutAction() : FzfQueryEditingAction("put")
{
    /// <inheritdoc/>
    protected override FzfActionResult Edit(FzfActionContext context, IFzfQueryService query, FzfBoundAction action)
    {
        if (action.Argument is string text)
        {
            query.Editor.Put(text);
        }
        else
        {
            query.Editor.Insert(query.PressedCharacter);
        }

        return FzfActionResult.Continue;
    }
}
