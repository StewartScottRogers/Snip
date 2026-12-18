using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Core;

/// <summary>
/// jq's <c>input_filename</c>: the name of the file the current input came from, or <c>null</c>.
/// </summary>
internal sealed class JqInputFilenameBuiltin : IJqBuiltin
{
    /// <inheritdoc/>
    public string Name => "input_filename";

    /// <inheritdoc/>
    public int Arity => 0;

    private readonly IJqProcessHost host;

    /// <summary>
    /// Initializes a new instance of the <see cref="JqInputFilenameBuiltin"/> class.
    /// </summary>
    /// <param name="host">The process reading the inputs.</param>
    public JqInputFilenameBuiltin(IJqProcessHost host)
    {
        this.host = host;
    }

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments) => host.CurrentFileName;
}
