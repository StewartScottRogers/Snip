using System.Globalization;
using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;
using Snip.Fzf.Session.Selection;

namespace Snip.Fzf.Actions.Transform;

/// <summary>
/// fzf's <c>change-multi</c>: sets how many items may be marked, without a limit when it has no number; a different
/// limit clears the marks, and a text that is not a number of zero or more changes nothing.
/// </summary>
internal sealed class FzfChangeMultiAction : IFzfAction
{
    /// <inheritdoc/>
    public string Name => "change-multi";

    /// <inheritdoc/>
    public ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(action.Argument))
        {
            context.Get<FzfSelection>().ChangeMulti(int.MaxValue);
        }
        else if (int.TryParse(action.Argument, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int limit) && limit >= 0)
        {
            context.Get<FzfSelection>().ChangeMulti(limit);
        }

        return ValueTask.FromResult(FzfActionResult.Continue);
    }
}
