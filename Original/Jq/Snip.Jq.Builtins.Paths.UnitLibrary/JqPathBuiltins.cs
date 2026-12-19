using Snip.Jq.Evaluator.Catalogue;

namespace Snip.Jq.Builtins.Paths;

/// <summary>
/// Registers jq-1.8.2's path C builtins, <c>setpath/2</c> and <c>delpaths/1</c>, in a catalogue. Registering them
/// also puts in sight the builtin.jq definitions that call them (<c>del</c>, <c>paths</c>, <c>pick</c>,
/// <c>to_entries</c>, <c>from_entries</c>, <c>with_entries</c>, <c>tostream</c>, <c>fromstream</c> and
/// <c>truncate_stream</c>), which the evaluator's prelude holds as jq so path mode can follow them; <c>path/1</c> and
/// <c>getpath/1</c> are engine intrinsics.
/// </summary>
public static class JqPathBuiltins
{
    /// <summary>
    /// Adds the path builtins to a catalogue.
    /// </summary>
    /// <param name="catalogue">The catalogue to fill.</param>
    public static void Register(JqBuiltinCatalogue catalogue)
    {
        ArgumentNullException.ThrowIfNull(catalogue);
        catalogue.Register(new JqSetPathBuiltin());
        catalogue.Register(new JqDelPathsBuiltin());
    }
}
