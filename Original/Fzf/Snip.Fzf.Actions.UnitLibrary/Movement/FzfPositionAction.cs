using System.Globalization;
using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Movement;

/// <summary>
/// <c>pos(N)</c>: the cursor to the Nth entry, counted from 1, or from the end when negative (<c>pos(-1)</c> is the
/// last); 0 is the first, a position past either end stops there, and an argument that is no integer does nothing
/// (measured with fzf 0.76.0, 2026-12-18: on <c>seq 20</c>, <c>pos(-2)</c> accepts <c>19</c>, <c>pos(25)</c> <c>20</c>).
/// </summary>
public sealed class FzfPositionAction : IFzfAction
{
    /// <inheritdoc/>
    public string Name => "pos";

    /// <inheritdoc/>
    public ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(action);
        FzfListMovement movement = FzfListMovement.From(context);
        if (long.TryParse(action.Argument, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long position))
        {
            movement.SetAndConstrain(EntryAt(position, movement.Selection.Results.Count));
        }

        return ValueTask.FromResult(FzfActionResult.Continue);
    }

    // fzf's strconv.Atoi then n-- for a positive N and n += length for a negative one.
    private static int EntryAt(long position, int count)
    {
        long entry = position > 0 ? position - 1 : position < 0 ? position + count : 0;
        return (int)Math.Clamp(entry, int.MinValue, int.MaxValue);
    }
}
