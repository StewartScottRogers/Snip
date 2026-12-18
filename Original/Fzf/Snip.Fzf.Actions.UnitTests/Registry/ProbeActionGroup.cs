using Snip.Fzf.Actions.Registry;

[assembly: FzfActionGroup<ProbeActionGroup>]

namespace Snip.Fzf.Actions.Registry;

/// <summary>A fake action group this test assembly names, so discovery finds it by reflection over the assembly.</summary>
public sealed class ProbeActionGroup : IFzfActionGroup
{
    /// <summary>The name of the group's one action.</summary>
    public const string ActionName = "probe";

    /// <summary>The arguments the probe action has run with, in order.</summary>
    public static List<string?> Calls { get; } = [];

    public void Register(FzfActionRegistry registry) =>
        registry.Add(new ScriptedAction(ActionName, (_, action) =>
        {
            Calls.Add(action.Argument);
            return FzfActionResult.Continue;
        }));
}
