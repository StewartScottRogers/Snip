namespace Snip.Csvkit.Arguments.Parsing;

/// <summary>argparse's <c>parser.exit()</c> after help or version: the text it printed on standard output, exit 0.</summary>
internal sealed class ParserExit(string standardOutput) : Exception("argparse exited.")
{
    internal string StandardOutput { get; } = standardOutput;
}
