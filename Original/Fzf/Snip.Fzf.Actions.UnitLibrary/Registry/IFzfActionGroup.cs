namespace Snip.Fzf.Actions.Registry;

/// <summary>
/// A group of fzf actions kept in one folder (<c>Movement/</c>, <c>Editing/</c>, <c>Selection/</c>), which adds
/// each of its actions to a registry. The group's file names itself to the registry with one assembly attribute,
/// <c>[assembly: FzfActionGroup&lt;TheGroup&gt;]</c>, so no shared list of groups exists.
/// </summary>
public interface IFzfActionGroup
{
    /// <summary>Adds every action of the group to <paramref name="registry"/>.</summary>
    /// <param name="registry">The registry being filled.</param>
    void Register(FzfActionRegistry registry);
}
