using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Core;

/// <summary>
/// jq's <c>input_line_number</c>: the number of newlines read so far from the current input file.
/// </summary>
internal sealed class JqInputLineNumberBuiltin : IJqBuiltin
{
    /// <inheritdoc/>
    public string Name => "input_line_number";

    /// <inheritdoc/>
    public int Arity => 0;

    private readonly IJqProcessHost host;

    /// <summary>
    /// Initializes a new instance of the <see cref="JqInputLineNumberBuiltin"/> class.
    /// </summary>
    /// <param name="host">The process reading the inputs.</param>
    public JqInputLineNumberBuiltin(IJqProcessHost host)
    {
        this.host = host;
    }

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments) => new JqNumber(host.CurrentLine);
}
