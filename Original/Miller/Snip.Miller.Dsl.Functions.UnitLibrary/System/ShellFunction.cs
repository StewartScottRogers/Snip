namespace Snip.Miller.Dsl.Functions.SystemFunctions;

/// <summary>
/// Miller's <c>system</c>, ported from <c>pkg/bifs/system.go</c>: runs a string through the system
/// shell and gives its standard output with trailing newlines removed. A value that is not a string
/// or empty, or a command that cannot run or fails, gives <c>(error)</c>.
/// </summary>
internal static class ShellFunction
{
    /// <summary>Adds <c>system</c> to <paramref name="registry"/>.</summary>
    /// <param name="registry">The registry to add to.</param>
    public static void Register(MillerFunctionRegistry registry) => registry.Register("system", RunShellCommand);

    /// <summary>Gives a command's output as Miller does: trailing <c>\n</c> characters removed, or <c>(error)</c> when there is none.</summary>
    /// <param name="output">The output, or <see langword="null"/> when the command could not run or failed; that error has no reason yet, where mlr gives Go's (ADR-0374).</param>
    /// <returns>The value.</returns>
    internal static MillerValue ToOutputValue(string? output) =>
        output is null ? MillerValue.Error : MillerValue.FromString(output.TrimEnd('\n'));

    private static MillerValue RunShellCommand(MillerFunctionCall call)
    {
        if (call.Context.SystemRunner.CommandsAreDisabled)
        {
            return MillerError.Because("system: disabled by --no-shell / MLR_NO_SHELL");
        }

        MillerValue command = call.Arguments[0];
        if (command.Kind is not (MillerValueKind.String or MillerValueKind.Empty))
        {
            return MillerError.NeededType("system", command, "string");
        }

        return ToOutputValue(call.Context.SystemRunner.RunShellCommand(command.OutputText));
    }
}
