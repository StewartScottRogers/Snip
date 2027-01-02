using Snip.Jq.Evaluator.Core;
using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Values;

namespace Snip.Jq;

/// <summary>
/// The process a <c>--run-tests</c> program runs in: jq's tests set no input, debug or stderr callback, so there is no
/// file name or line number and <c>debug</c> and <c>stderr</c> write nothing.
/// </summary>
/// <param name="environment">The environment <c>env</c> gives.</param>
internal sealed class JqTestProcessHost(JqObject environment) : IJqProcessHost
{
    /// <inheritdoc/>
    public JqObject Environment => environment;

    /// <inheritdoc/>
    public JqValue CurrentFileName => JqValue.Null;

    /// <inheritdoc/>
    /// <exception cref="JqError">Always: a test has no input line.</exception>
    public int CurrentLine => throw new JqError("Unknown input line number");

    /// <inheritdoc/>
    public void WriteDebug(JqValue message)
    {
    }

    /// <inheritdoc/>
    public void WriteStderr(JqValue message)
    {
    }
}
