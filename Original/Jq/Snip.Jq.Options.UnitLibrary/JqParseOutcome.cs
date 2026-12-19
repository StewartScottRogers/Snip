namespace Snip.Jq.Options;

/// <summary>What jq-1.8.2 does once its command line is read.</summary>
public enum JqParseOutcome
{
    /// <summary>Run the program over the inputs, as <see cref="JqParseResult.CommandLine"/> says.</summary>
    Run,

    /// <summary><c>-h</c>, <c>--help</c>: write <see cref="JqUsageText.Help"/> to standard output and exit 0.</summary>
    ShowHelp,

    /// <summary><c>-V</c>, <c>--version</c>: write <see cref="JqUsageText.Version"/> to standard output and exit 0.</summary>
    ShowVersion,

    /// <summary><c>--build-configuration</c>: write <see cref="JqUsageText.BuildConfiguration"/> to standard output and exit 0.</summary>
    ShowBuildConfiguration,

    /// <summary><c>--run-tests</c>: run jq's test-file runner over <see cref="JqParseResult.TestArguments"/>.</summary>
    RunTests,

    /// <summary>A usage error, or an argument file that could not be read: write <see cref="JqParseResult.StandardError"/> and exit with <see cref="JqParseResult.ExitCode"/>.</summary>
    Failed,
}
