using System.Text;

namespace Snip.Jq.Options;

/// <summary>The outcome of reading jq's command line with <see cref="JqCommandLineParser"/>.</summary>
public sealed class JqParseResult
{
    private JqParseResult(JqParseOutcome outcome, JqCommandLine commandLine, byte[] standardError, IReadOnlyList<string> testArguments)
    {
        Outcome = outcome;
        CommandLine = commandLine;
        StandardError = standardError;
        TestArguments = testArguments;
    }

    /// <summary>Gets what to do next.</summary>
    public JqParseOutcome Outcome { get; }

    /// <summary>Gets the options read up to the point the command line was done with (all of them for <see cref="JqParseOutcome.Run"/>).</summary>
    public JqCommandLine CommandLine { get; }

    /// <summary>Gets the bytes to write to standard error for <see cref="JqParseOutcome.Failed"/>, lines ending in LF; empty otherwise.</summary>
    public byte[] StandardError { get; }

    /// <summary>Gets the exit code jq ends with for <see cref="JqParseOutcome.Failed"/> (always 2), and 0 otherwise.</summary>
    public int ExitCode => Outcome == JqParseOutcome.Failed ? 2 : 0;

    /// <summary>Gets the arguments after <c>--run-tests</c> for <see cref="JqParseOutcome.RunTests"/>; empty otherwise.</summary>
    public IReadOnlyList<string> TestArguments { get; }

    internal static JqParseResult Ended(JqParseOutcome outcome, JqCommandLine commandLine)
    {
        return new JqParseResult(outcome, commandLine, [], []);
    }

    internal static JqParseResult RunTests(JqCommandLine commandLine, IReadOnlyList<string> testArguments)
    {
        return new JqParseResult(JqParseOutcome.RunTests, commandLine, [], testArguments);
    }

    /// <summary>jq's <c>die()</c>: the message line, then the two lines pointing at <c>--help</c>.</summary>
    internal static JqParseResult UsageError(JqCommandLine commandLine, byte[] messageLine)
    {
        byte[] footer = Encoding.UTF8.GetBytes(JqUsageText.UsageErrorFooter);
        return Failed(commandLine, [.. messageLine, .. footer]);
    }

    internal static JqParseResult UsageError(JqCommandLine commandLine, string message)
    {
        return UsageError(commandLine, Encoding.UTF8.GetBytes(message + "\n"));
    }

    /// <summary>A failure without the usage lines, such as an unreadable <c>--slurpfile</c>.</summary>
    internal static JqParseResult FileError(JqCommandLine commandLine, string message)
    {
        return Failed(commandLine, Encoding.UTF8.GetBytes(message + "\n"));
    }

    private static JqParseResult Failed(JqCommandLine commandLine, byte[] standardError)
    {
        return new JqParseResult(JqParseOutcome.Failed, commandLine, standardError, []);
    }
}
