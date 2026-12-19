using Snip.Fzf.Actions.Movement;
using Snip.Fzf.Actions.Registry;

[assembly: FzfActionGroup<FzfMovementActions>]

namespace Snip.Fzf.Actions.Movement;

/// <summary>
/// fzf 0.76.0's cursor, scroll and jump actions (BL-370). They work on the finder's <c>FzfSelection</c> and the
/// services of this folder, which the finder provides through <see cref="FzfActionContext"/>:
/// <see cref="FzfMovementSettings"/>, <see cref="IFzfListViewport"/>, <see cref="IFzfRawList"/> and <see cref="FzfJumpState"/>.
/// </summary>
public sealed class FzfMovementActions : IFzfActionGroup
{
    /// <inheritdoc/>
    public void Register(FzfActionRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        IFzfAction[] actions =
        [
            new FzfUpAction(), new FzfDownAction(), new FzfUpMatchAction(), new FzfDownMatchAction(),
            new FzfFirstAction("first"), new FzfFirstAction("top"), new FzfBestAction(), new FzfLastAction(),
            new FzfPositionAction(), new FzfPageUpAction(), new FzfPageDownAction(), new FzfHalfPageUpAction(),
            new FzfHalfPageDownAction(), new FzfOffsetUpAction(), new FzfOffsetDownAction(), new FzfOffsetMiddleAction(),
            new FzfPreviousSelectedAction("prev-selected"), new FzfPreviousSelectedAction("up-selected"),
            new FzfNextSelectedAction("next-selected"), new FzfNextSelectedAction("down-selected"),
            new FzfJumpAction(), new FzfJumpAcceptAction(),
        ];
        foreach (IFzfAction action in actions)
        {
            registry.Add(action);
        }
    }
}
