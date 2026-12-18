using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Modules;

/// <summary>
/// A module builtin that gives one of the linker's settings whatever its input: <c>get_search_list</c>,
/// <c>get_prog_origin</c> or <c>get_jq_origin</c>.
/// </summary>
/// <param name="name">The builtin's name.</param>
/// <param name="value">The setting it gives.</param>
internal sealed class JqModuleConstantBuiltin(string name, JqValue value) : IJqBuiltin
{
    /// <inheritdoc/>
    public string Name => name;

    /// <inheritdoc/>
    public int Arity => 0;

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments) => value;
}
