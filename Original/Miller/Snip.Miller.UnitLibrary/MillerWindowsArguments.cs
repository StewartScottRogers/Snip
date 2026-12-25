using Snip.Miller.Options;
using Snip.ProgramStart;

namespace Snip.Miller;

/// <summary>
/// What mlr.exe makes of its arguments before it reads them, as <c>pkg/platform/getargs_windows.go</c> does at v6.24.0: a part in single
/// quotes becomes one argument, and then each argument that is a wildcard pattern becomes the names of what it matches. No Windows shell but
/// that of MSYS2 does either (ADR-0399).
/// </summary>
/// <param name="Values">The arguments.</param>
/// <param name="ErrorText">What mlr writes to standard error, or nothing.</param>
/// <param name="Panics">Whether mlr crashes instead of running: a part in single quotes has no counterpart in the command line as a POSIX shell splits it.</param>
internal sealed record MillerWindowsArguments(IReadOnlyList<string> Values, string ErrorText = "", bool Panics = false)
{
    /// <summary>Makes the arguments mlr works with.</summary>
    /// <param name="given">The arguments as the process got them, after <c>snip data</c>.</param>
    /// <param name="commandLine">The command line of the process, which still has the quotes.</param>
    /// <param name="namesInFolder">Gives the names in a folder, or <see langword="null"/> when it cannot be listed.</param>
    /// <returns>The arguments.</returns>
    public static MillerWindowsArguments Of(IReadOnlyList<string> given, string commandLine, Func<string, IReadOnlyList<string>?> namesInFolder)
    {
        if (JoinSingleQuoted(given) is not List<string> arguments)
        {
            return new(given);
        }

        // mlr counts its own name as the first word on both sides.
        (List<string> words, string? error) = MillerShellWords.Split("mlr " + WindowsCommandLine.LastArguments(commandLine, given.Count));
        string errorText = error is null ? string.Empty : $"mlr: internal error: could not parse Windows raw command line: {error}\n";
        List<string> expanded = [];
        for (int i = 0; i < arguments.Count; i++)
        {
            string argument = arguments[i];
            if (IsSingleQuoted(argument))
            {
                if (i + 1 >= words.Count)
                {
                    return new([], $"{errorText}panic: runtime error: index out of range [{i + 1}] with length {words.Count}\n", Panics: true);
                }

                argument = words[i + 1];
            }

            expanded.AddRange(GoGlob.Expand(argument, namesInFolder).DefaultIfEmpty(argument));
        }

        return new(expanded, errorText);
    }

    /// <summary>
    /// Joins the arguments from one that starts with a single quote to one that ends with one: <c>cmd.exe</c> and mlr's own start-up code split
    /// <c>'$y = 1'</c> at its spaces. Gives <see langword="null"/> when the last quote is missing, and mlr then leaves every argument as it is.
    /// </summary>
    private static List<string>? JoinSingleQuoted(IReadOnlyList<string> arguments)
    {
        List<string> joined = [];
        string? open = null;
        foreach (string argument in arguments)
        {
            open = open is null ? argument : open + " " + argument;
            if (!open.StartsWith('\'') || argument.EndsWith('\''))
            {
                joined.Add(open);
                open = null;
            }
        }

        return open is null ? joined : null;
    }

    private static bool IsSingleQuoted(string argument) => argument.StartsWith('\'') && argument.EndsWith('\'');
}
