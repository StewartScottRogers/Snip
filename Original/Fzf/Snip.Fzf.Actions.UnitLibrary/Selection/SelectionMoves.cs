using Snip.Fzf.Actions.Keymap;
using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;
using Snip.Fzf.Options.Typed.Sizes;
using Snip.Fzf.Session.Selection;

namespace Snip.Fzf.Actions.Selection;

/// <summary>The moves the toggle actions make through the dispatcher, so the movement group's <c>down</c> and <c>up</c> decide where the cursor goes.</summary>
internal static class SelectionMoves
{
    /// <summary>Toggles the item under the cursor and, when the mark changed, runs <paramref name="move"/>.</summary>
    /// <param name="context">The finder's services.</param>
    /// <param name="move">The movement action to run: <c>down</c> or <c>up</c>.</param>
    /// <param name="cancellationToken">Cancels the move.</param>
    /// <returns>What the move returned, or <see cref="FzfActionResult.Continue"/> when nothing changed.</returns>
    public static async ValueTask<FzfActionResult> ToggleThenMoveAsync(FzfActionContext context, string move, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (!context.Get<FzfSelection>().ToggleCurrent())
        {
            return FzfActionResult.Continue;
        }

        return await RunAsync(context, cancellationToken, move);
    }

    /// <summary>Runs the actions named, without arguments, in order.</summary>
    /// <param name="context">The finder's services.</param>
    /// <param name="cancellationToken">Cancels the running action.</param>
    /// <param name="names">The actions' names.</param>
    /// <returns><see cref="FzfActionResult.Stop"/> when one of them stopped the list.</returns>
    public static ValueTask<FzfActionResult> RunAsync(FzfActionContext context, CancellationToken cancellationToken, params string[] names) =>
        context.Get<FzfActionDispatcher>().RunAsync([.. names.Select(name => new FzfBoundAction(name, null, FzfActionArgumentForm.None))], cancellationToken);

    /// <summary>Whether the list grows upwards from the input, where <c>down</c> moves towards the first entry.</summary>
    /// <param name="context">The finder's services.</param>
    /// <returns><see langword="true"/> under <c>--layout=default</c>.</returns>
    public static bool IsDefaultLayout(FzfActionContext context) => context.Get<IFzfListLayout>().Layout == FzfLayout.Default;
}
