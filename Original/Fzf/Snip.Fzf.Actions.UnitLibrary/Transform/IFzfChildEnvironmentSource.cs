using Snip.Fzf.Process.Running;

namespace Snip.Fzf.Actions.Transform;

/// <summary>Gives the finder's state that a transform's command sees as <c>FZF_*</c> variables; the finder implements it.</summary>
public interface IFzfChildEnvironmentSource
{
    /// <summary>Reads the state as it is now.</summary>
    /// <returns>The state.</returns>
    FzfEnvironmentState ReadEnvironmentState();
}
