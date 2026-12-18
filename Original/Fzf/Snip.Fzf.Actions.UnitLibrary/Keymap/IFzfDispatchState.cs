namespace Snip.Fzf.Actions.Keymap;

/// <summary>
/// What <see cref="FzfActionDispatcher"/> compares before and after a round of actions to raise <c>change</c> and
/// <c>multi</c>, as fzf 0.76.0 compares its input and its selection version. The finder provides it in the
/// <see cref="Registry.FzfActionContext"/>.
/// </summary>
public interface IFzfDispatchState
{
    /// <summary>The query as typed now.</summary>
    string Query { get; }

    /// <summary>A number that changes whenever the marked items change.</summary>
    long MarksVersion { get; }
}
