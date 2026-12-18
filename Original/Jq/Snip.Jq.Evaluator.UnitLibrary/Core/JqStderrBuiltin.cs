using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Core;

/// <summary>
/// jq's <c>stderr</c>: gives the input to the host's stderr sink, then outputs it unchanged.
/// </summary>
internal sealed class JqStderrBuiltin : IJqBuiltin
{
    /// <inheritdoc/>
    public string Name => "stderr";

    /// <inheritdoc/>
    public int Arity => 0;

    private readonly IJqProcessHost host;

    /// <summary>
    /// Initializes a new instance of the <see cref="JqStderrBuiltin"/> class.
    /// </summary>
    /// <param name="host">The process whose stderr takes the message.</param>
    public JqStderrBuiltin(IJqProcessHost host)
    {
        this.host = host;
    }

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments)
    {
        host.WriteStderr(input);
        return input;
    }
}
