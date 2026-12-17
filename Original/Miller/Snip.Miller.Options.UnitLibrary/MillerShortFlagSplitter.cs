namespace Snip.Miller.Options;

/// <summary>
/// Miller's <c>Getoptify</c>: splits bundled short flags (<c>-nI</c> to <c>-n -I</c>, with a
/// digit ending the bundle: <c>-n4</c> to <c>-n 4</c>) and <c>--flag=value</c> into two
/// arguments, across the whole command line, verbs' arguments included.
/// </summary>
internal static class MillerShortFlagSplitter
{
    /// <summary>Gives the command line with bundled flags and <c>=</c> values split.</summary>
    public static List<string> Split(IEnumerable<string> arguments)
    {
        List<string> split = [];
        foreach (string argument in arguments)
        {
            if (IsBundle(argument))
            {
                SplitBundle(argument, split);
            }
            else
            {
                SplitFlagWithValue(argument, split);
            }
        }

        return split;
    }

    /// <summary>Matches <c>^-[a-zA-Z0-9]+$</c> but not <c>^-[0-9]+$</c>.</summary>
    private static bool IsBundle(string argument)
        => argument.Length > 1
            && argument[0] == '-'
            && argument.Skip(1).All(char.IsAsciiLetterOrDigit)
            && !argument.Skip(1).All(char.IsAsciiDigit);

    private static void SplitBundle(string argument, List<string> split)
    {
        for (int i = 1; i < argument.Length; i++)
        {
            if (char.IsAsciiDigit(argument[i]))
            {
                split.Add(argument[i..]);
                return;
            }

            split.Add("-" + argument[i]);
        }
    }

    /// <summary>Splits an argument matching <c>^--[^=]+=.+$</c> at its first <c>=</c>, or keeps it whole.</summary>
    private static void SplitFlagWithValue(string argument, List<string> split)
    {
        int equals = argument.IndexOf('=', StringComparison.Ordinal);
        bool matches = argument.StartsWith("--", StringComparison.Ordinal)
            && equals > 2
            && equals < argument.Length - 1
            && !argument[(equals + 1)..].Contains('\n', StringComparison.Ordinal);
        if (matches)
        {
            split.Add(argument[..equals]);
            split.Add(argument[(equals + 1)..]);
            return;
        }

        split.Add(argument);
    }
}
