using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Builtins.Math.Calling;

/// <summary>
/// builtin.c's <c>LIBM_DD_NO</c>, <c>LIBM_DDD_NO</c>, <c>LIBM_DDDD_NO</c> and <c>LIBM_DA_NO</c>: a math builtin whose C
/// function the platform's C library lacked when jq was built. Whatever its input and arguments, it raises
/// <c>Error: NAME/ARITY not found at build time</c>.
/// </summary>
/// <param name="name">The name jq calls it by.</param>
/// <param name="arity">The number of arguments.</param>
internal sealed class JqMissingLibmBuiltin(string name, int arity) : IJqBuiltin
{
    /// <inheritdoc/>
    public string Name => name;

    /// <inheritdoc/>
    public int Arity => arity;

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments) => throw new JqError($"Error: {name}/{arity} not found at build time");
}
