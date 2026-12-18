using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Core;

/// <summary>
/// jq's <c>env</c>: an object of the environment variables the host gives.
/// </summary>
internal sealed class JqEnvBuiltin : IJqBuiltin
{
    /// <inheritdoc/>
    public string Name => "env";

    /// <inheritdoc/>
    public int Arity => 0;

    private readonly IJqProcessHost host;

    /// <summary>
    /// Initializes a new instance of the <see cref="JqEnvBuiltin"/> class.
    /// </summary>
    /// <param name="host">The process whose environment it gives.</param>
    public JqEnvBuiltin(IJqProcessHost host)
    {
        this.host = host;
    }

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments) => host.Environment;
}
