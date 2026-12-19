using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Core;

/// <summary>
/// jq's <c>debug</c>: gives the input to the host's debug sink, then outputs it unchanged.
/// </summary>
internal sealed class JqDebugBuiltin : IJqBuiltin
{
    /// <inheritdoc/>
    public string Name => "debug";

    /// <inheritdoc/>
    public int Arity => 0;

    private readonly IJqProcessHost host;

    /// <summary>
    /// Initializes a new instance of the <see cref="JqDebugBuiltin"/> class.
    /// </summary>
    /// <param name="host">The process whose stderr takes the message.</param>
    public JqDebugBuiltin(IJqProcessHost host)
    {
        this.host = host;
    }

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments)
    {
        host.WriteDebug(input);
        return input;
    }
}
