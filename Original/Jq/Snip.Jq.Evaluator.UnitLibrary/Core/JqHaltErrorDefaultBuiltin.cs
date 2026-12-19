using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Core;

/// <summary>
/// jq's <c>halt_error</c>, builtin.jq's <c>halt_error(5)</c>: stops the program with exit code 5, the host reporting
/// the input on stderr.
/// </summary>
internal sealed class JqHaltErrorDefaultBuiltin : IJqBuiltin
{
    private const int DefaultExitCode = 5;

    /// <inheritdoc/>
    public string Name => "halt_error";

    /// <inheritdoc/>
    public int Arity => 0;

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments) => throw new JqHalt(DefaultExitCode, input);
}
