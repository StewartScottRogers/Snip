using System.Text;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Options;

/// <summary>
/// Reads jq-1.8.2's command line as the option loop of <c>main</c> in <c>src/main.c</c> does, from which it is
/// translated: options and bundles of short options (<c>-abcSjMr</c>, <c>-Ldir</c>) in any position, <c>--</c>,
/// the program as the first operand, then input files or, after <c>--args</c> or <c>--jsonargs</c>, positional
/// arguments. A usage error, <c>--help</c>, <c>--version</c>, <c>--build-configuration</c>, <c>--run-tests</c> or an
/// unreadable argument file ends the reading where it occurs, as in jq.
/// </summary>
public static class JqCommandLineParser
{
    /// <summary>Reads the command line.</summary>
    /// <param name="arguments">The arguments after the program name.</param>
    /// <param name="files">Reads <c>--slurpfile</c> and <c>--rawfile</c> files.</param>
    /// <returns>What to do: run with the options read, show a text, or fail with jq's message.</returns>
    public static JqParseResult Parse(IReadOnlyList<string> arguments, IJqArgumentFileReader files)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        ArgumentNullException.ThrowIfNull(files);
        JqParseState state = new(arguments, files);
        for (; state.Index < arguments.Count; state.Index++)
        {
            JqParseResult? ended = ReadArgument(state, arguments[state.Index]);
            if (ended is not null)
            {
                return ended;
            }
        }

        return JqParseResult.Ended(JqParseOutcome.Run, state.Build());
    }

    /// <summary><c>isoptish</c>: a dash followed by a dash or an ASCII letter.</summary>
    internal static bool IsOptionLike(string text)
    {
        return text.Length > 1 && text[0] == '-' && (text[1] == '-' || char.IsAsciiLetter(text[1]));
    }

    private static JqParseResult? ReadArgument(JqParseState state, string argument)
    {
        if (state.ArgumentsDone || !IsOptionLike(argument))
        {
            return ReadOperand(state, argument);
        }

        if (argument == "--")
        {
            state.ArgumentsDone = true;
            return null;
        }

        return argument[1] == '-' ? ReadLongOption(state, argument[2..]) : ReadShortOptions(state, argument[1..]);
    }

    private static JqParseResult? ReadOperand(JqParseState state, string operand)
    {
        if (state.Flags.Program is null)
        {
            state.Flags = state.Flags with { Program = operand };
        }
        else if (state.FurtherArgumentsAreStrings)
        {
            state.AddPositional(new JqString(operand));
        }
        else if (state.FurtherArgumentsAreJson)
        {
            return ReadJsonOperand(state, operand);
        }
        else
        {
            state.AddInputFile(operand);
        }

        return null;
    }

    private static JqParseResult? ReadJsonOperand(JqParseState state, string operand)
    {
        JqValue? value = JqArgumentValues.ParseSingleValue(operand);
        if (value is null)
        {
            return JqParseResult.UsageError(state.Build(), "jq: invalid JSON text passed to --jsonargs");
        }

        state.AddPositional(value);
        return null;
    }

    private static JqParseResult? ReadLongOption(JqParseState state, string name)
    {
        state.ShortRemainder = null;
        return JqOptionTable.ByLongName.TryGetValue(name, out JqOption? option)
            ? option.Apply(state)
            : JqParseResult.UsageError(state.Build(), "jq: Unknown option --" + name);
    }

    private static JqParseResult? ReadShortOptions(JqParseState state, string letters)
    {
        string? text = letters;
        while (text is not null)
        {
            state.ShortRemainder = text.Length > 1 ? text[1..] : null;
            if (!JqOptionTable.ByShortName.TryGetValue(text[0], out JqOption? option))
            {
                return UnknownShortOption(state, text);
            }

            JqParseResult? ended = option.Apply(state);
            if (ended is not null)
            {
                return ended;
            }

            text = state.ShortRemainder;
        }

        return null;
    }

    /// <summary>jq prints the one byte it could not match: the first UTF-8 byte of a letter outside ASCII.</summary>
    private static JqParseResult UnknownShortOption(JqParseState state, string text)
    {
        byte[] prefix = Encoding.UTF8.GetBytes("jq: Unknown option -");
        byte first = Encoding.UTF8.GetBytes(text)[0];
        return JqParseResult.UsageError(state.Build(), [.. prefix, first, (byte)'\n']);
    }
}
