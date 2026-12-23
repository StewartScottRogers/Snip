namespace Snip.Gdu;

/// <summary>
/// cobra's <c>checkIfFlagCompletion</c>: whether the last word of a command line being completed is
/// the value of a flag, written <c>--flag=value</c> or after the flag's own word.
/// </summary>
/// <param name="Flag">The flag whose value is being typed, else null.</param>
/// <param name="Arguments">The words before the last one, without the flag whose value it is.</param>
/// <param name="ToComplete">The text to complete: the last word, or its part after a known flag's <c>=</c>.</param>
/// <param name="Error">cobra's message when the command has no such flag, else null.</param>
internal sealed record GduFlagAtCursor(GduCobraFlag? Flag, IReadOnlyList<string> Arguments, string ToComplete, string? Error)
{
    /// <summary>Reads the flag at the end of a command line.</summary>
    /// <param name="command">The command being completed.</param>
    /// <param name="arguments">Its words before the last one.</param>
    /// <param name="lastWord">The word being typed.</param>
    public static GduFlagAtCursor Read(GduCobraCommand command, IReadOnlyList<string> arguments, string lastWord)
    {
        GduFlagAtCursor noFlag = new(null, arguments, lastWord, null);
        if (!lastWord.StartsWith('-'))
        {
            return ReadAfterFlag(command, noFlag, lastWord, valueFollowsEquals: false);
        }

        int equals = lastWord.IndexOf('=', StringComparison.Ordinal);
        if (equals < 0)
        {
            return noFlag;
        }

        string name = LastFlagName(lastWord[..equals]);
        GduFlagAtCursor value = noFlag with { ToComplete = lastWord[(equals + 1)..] };
        if (name.Length == 0)
        {
            // cobra reads "--=value" as the value of the word before it.
            return ReadAfterFlag(command, value, lastWord, valueFollowsEquals: true);
        }

        GduCobraFlag? flag = command.FindFlag(name);
        return flag is null ? UnknownFlag(command, name, arguments, lastWord) : value with { Flag = flag };
    }

    // The flag is the word before the last one, if that is a flag with no value yet. A boolean
    // flag takes no next word, so after one the last word is an argument of its own.
    private static GduFlagAtCursor ReadAfterFlag(GduCobraCommand command, GduFlagAtCursor noFlag, string lastWord, bool valueFollowsEquals)
    {
        IReadOnlyList<string> arguments = noFlag.Arguments;
        if (arguments.Count == 0 || !IsFlagWithoutValue(arguments[^1]))
        {
            return noFlag;
        }

        string name = LastFlagName(arguments[^1]);
        GduCobraFlag? flag = command.FindFlag(name);
        if (flag is null)
        {
            return UnknownFlag(command, name, arguments, lastWord);
        }

        return valueFollowsEquals || flag.TakesValue
            ? noFlag with { Flag = flag, Arguments = [.. arguments.SkipLast(1)] }
            : noFlag;
    }

    private static GduFlagAtCursor UnknownFlag(GduCobraCommand command, string name, IReadOnlyList<string> arguments, string lastWord) =>
        new(null, arguments, lastWord, $"Subcommand '{command.Name}' does not support flag '{name}'");

    // The name in "--name", or the last letter of bundled shorthands such as "-npt".
    private static string LastFlagName(string flag) =>
        flag.StartsWith("--", StringComparison.Ordinal) ? flag[2..] : flag[^1..];

    // cobra's isFlagArg ("-x" or "--name", not "-" or "--"), for a word with no "=".
    private static bool IsFlagWithoutValue(string word) =>
        word.Length > 1 && word[0] == '-' && word != "--" && !word.Contains('=', StringComparison.Ordinal);
}
