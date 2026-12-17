namespace Snip.Miller.Dsl.Functions;

/// <summary>What <c>exec</c> asks the system runner to run.</summary>
/// <param name="Program">The executable name or path.</param>
/// <param name="Arguments">The arguments, passed as they are, with no shell.</param>
/// <param name="Environment">The <c>env</c> option's <c>NAME=VALUE</c> entries, or <see langword="null"/> to inherit the environment.</param>
/// <param name="WorkingDirectory">The <c>dir</c> option, or <see langword="null"/> for the current directory.</param>
/// <param name="StandardInput">The <c>stdin_string</c> option, or <see langword="null"/> for no input.</param>
/// <param name="CombineOutput">The <c>combined_output</c> option: standard error is returned with standard output.</param>
public sealed record MillerProgramRequest(
    string Program,
    IReadOnlyList<string> Arguments,
    IReadOnlyList<string>? Environment,
    string? WorkingDirectory,
    string? StandardInput,
    bool CombineOutput);
