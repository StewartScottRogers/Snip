using Snip.Jq.Evaluator.Core;
using Snip.Jq.Json.Values;
using Snip.Jq.Json.Writing;

namespace Snip.Jq;

/// <summary>
/// The process a <c>snip json</c> program runs in, as its C builtins see it: the environment, the input being read,
/// and standard error for <c>debug</c> and <c>stderr</c> (<c>debug_cb</c> and <c>stderr_cb</c> in jq-1.8.2's
/// <c>src/main.c</c>).
/// </summary>
/// <param name="environment">The environment <c>env</c> gives.</param>
/// <param name="inputs">The inputs, which say which file and line is being read.</param>
/// <param name="dump">The options results are dumped with, which <c>debug</c> uses less pretty printing.</param>
/// <param name="streams">Where messages go.</param>
/// <param name="cancellation">The cancellation of the run.</param>
internal sealed class JqProcessHost(JqObject environment, JqInputs inputs, JqDumpOptions dump, JqStreams streams, CancellationToken cancellation) : IJqProcessHost
{
    /// <inheritdoc/>
    public JqObject Environment => environment;

    /// <inheritdoc/>
    public JqValue CurrentFileName => inputs.CurrentFileName;

    /// <inheritdoc/>
    public int CurrentLine => inputs.CurrentLine;

    /// <inheritdoc/>
    public void WriteDebug(JqValue message) => streams.WriteError(JqMessageText.Debug(message, dump, "\n", cancellation));

    /// <inheritdoc/>
    public void WriteStderr(JqValue message) => streams.WriteError(JqMessageText.Stderr(message, "\n", cancellation));
}
