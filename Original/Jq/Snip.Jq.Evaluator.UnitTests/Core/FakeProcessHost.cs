using Snip.Jq.Evaluator.Core;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.UnitTests.Core;

/// <summary>
/// A process host that records what <c>debug</c> and <c>stderr</c> write and gives a fixed environment and input position.
/// </summary>
internal sealed class FakeProcessHost : IJqProcessHost
{
    public JqObject Environment { get; init; } = new([new("FOO", new JqString("bar"))]);

    public JqValue CurrentFileName { get; init; } = JqValue.Null;

    public int CurrentLine { get; init; }

    public List<JqValue> Debugged { get; } = [];

    public List<JqValue> Written { get; } = [];

    public void WriteDebug(JqValue message) => Debugged.Add(message);

    public void WriteStderr(JqValue message) => Written.Add(message);
}
