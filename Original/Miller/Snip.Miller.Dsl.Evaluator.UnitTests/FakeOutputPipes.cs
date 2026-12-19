namespace Snip.Miller.Dsl.Evaluator;

/// <summary>Commands that are never run: each one's standard input is kept, in the order the commands closed. <c>nosuch</c> cannot start.</summary>
internal sealed class FakeOutputPipes : IDslOutputPipes
{
    public List<(string Command, string Input)> Closed { get; } = [];

    public TextWriter Start(string command) =>
        command == "nosuch"
            ? throw new IOException("exec: \"nosuch\": executable file not found in %PATH%")
            : new PipeWriter(this, command);

    private sealed class PipeWriter(FakeOutputPipes pipes, string command) : StringWriter
    {
        protected override void Dispose(bool disposing)
        {
            pipes.Closed.Add((command, this.ToString()));
            base.Dispose(disposing);
        }
    }
}
