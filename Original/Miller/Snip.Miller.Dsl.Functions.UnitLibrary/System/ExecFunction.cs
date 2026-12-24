namespace Snip.Miller.Dsl.Functions.SystemFunctions;

/// <summary>
/// Miller's <c>exec</c>, ported from <c>pkg/bifs/system.go</c>: runs a program with no shell, as
/// <c>exec(program, [arguments], {options})</c>, and gives its output with trailing newlines removed.
/// A second argument that is not an array passes no arguments. The options are <c>env</c> (an array of
/// <c>NAME=value</c> strings that replaces the whole environment; any other value empties it),
/// <c>dir</c>, <c>combined_output</c> and <c>stdin_string</c>; other keys are ignored. No arguments, a
/// program that cannot run or fails, a map or array where text is wanted, options that are not a map
/// and a <c>combined_output</c> that is not a boolean give <c>(error)</c> (ADR-0098).
/// </summary>
internal static class ExecFunction
{
    /// <summary>Adds <c>exec</c> to <paramref name="registry"/>.</summary>
    /// <param name="registry">The registry to add to.</param>
    public static void Register(MillerFunctionRegistry registry) => registry.Register("exec", Exec);

    private static MillerValue Exec(MillerFunctionCall call)
    {
        if (call.Context.SystemRunner.CommandsAreDisabled)
        {
            return MillerError.Because("exec: disabled by --no-shell / MLR_NO_SHELL");
        }

        return call.Arguments.Count == 0 ? MillerError.Because("exec: zero-length input given") : Run(call);
    }

    private static MillerValue Run(MillerFunctionCall call)
    {
        IReadOnlyList<MillerValue> arguments = call.Arguments;
        ExecOptions options = new();
        if (!TryGetText(arguments[0], out string? program)
            || !TryReadArguments(arguments, out List<string>? programArguments)
            || (arguments.Count > 2 && !options.TryRead(arguments[2])))
        {
            return MillerValue.Error;
        }

        MillerProgramRequest request = new(program, programArguments, options.Environment, options.WorkingDirectory, options.StandardInput, options.CombineOutput);
        return ShellFunction.ToOutputValue(call.Context.SystemRunner.RunProgram(request));
    }

    private static bool TryReadArguments(IReadOnlyList<MillerValue> arguments, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out List<string>? programArguments)
    {
        programArguments = [];
        return arguments.Count < 2 || TryGetTexts(arguments[1], programArguments);
    }

    /// <summary>Adds the text of each element of <paramref name="value"/> to <paramref name="texts"/>; a value that is not an array adds nothing.</summary>
    private static bool TryGetTexts(MillerValue value, List<string> texts)
    {
        if (value.Kind != MillerValueKind.Array)
        {
            return true;
        }

        foreach (MillerValue element in value.ArrayValue)
        {
            if (!TryGetText(element, out string? text))
            {
                return false;
            }

            texts.Add(text);
        }

        return true;
    }

    private static bool TryGetText(MillerValue value, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out string? text)
    {
        text = value.Kind is MillerValueKind.Map or MillerValueKind.Array ? null : value.OutputText;
        return text is not null;
    }

    /// <summary>The options map of one <c>exec</c> call, read as Go's <c>BIF_exec</c> reads it.</summary>
    private sealed class ExecOptions
    {
        public List<string>? Environment { get; private set; }

        public string? WorkingDirectory { get; private set; }

        public string? StandardInput { get; private set; }

        public bool CombineOutput { get; private set; }

        public bool TryRead(MillerValue options)
        {
            if (options.Kind != MillerValueKind.Map)
            {
                return false;
            }

            foreach (KeyValuePair<string, MillerValue> option in options.MapValue)
            {
                if (!this.TryApply(option.Key, option.Value))
                {
                    return false;
                }
            }

            return true;
        }

        private bool TryApply(string key, MillerValue value)
        {
            string? text;
            bool applied;
            switch (key)
            {
                case "env":
                    this.Environment = [];
                    return TryGetTexts(value, this.Environment);
                case "dir":
                    applied = TryGetText(value, out text);
                    this.WorkingDirectory = text;
                    return applied;
                case "combined_output":
                    this.CombineOutput = value.Kind == MillerValueKind.Boolean && value.BooleanValue;
                    return value.Kind == MillerValueKind.Boolean;
                case "stdin_string":
                    applied = TryGetText(value, out text);
                    this.StandardInput = text;
                    return applied;
                default:
                    return true;
            }
        }
    }
}
