using System.Text.RegularExpressions;

namespace Snip.Csvkit.Arguments.Parsing;

/// <summary>
/// CPython 3.14's <c>argparse.ArgumentParser</c> as csvkit uses it: <c>-h</c>/<c>--help</c>
/// added first, <c>-</c> as the only prefix character, long options abbreviated to any unique
/// prefix, and messages, usage and help byte for byte as argparse writes them.
/// </summary>
public sealed class ArgumentParser
{
    // ArgumentParser._negative_number_matcher and the test _add_action makes of option strings.
    private static readonly Regex NegativeNumber = new(@"^-\.?\d", RegexOptions.CultureInvariant);
    private static readonly Regex NegativeNumberOption = new(@"^-\d+$|^-\d*\.\d+$", RegexOptions.CultureInvariant);

    private readonly List<ParserAction> actions = [];
    private readonly List<KeyValuePair<string, ParserAction>> optionStrings = [];
    private bool hasNegativeNumberOptions;
    private ArgumentParserConsole? console;

    /// <summary>Creates a parser with argparse's <c>-h</c>/<c>--help</c>.</summary>
    /// <param name="prog">The program name in usage, messages and <c>%(prog)s</c>.</param>
    public ArgumentParser(string prog)
    {
        Prog = prog;
        AddArgument(new Argument { OptionStrings = ["-h", "--help"], Action = ArgumentAction.Help, Help = "show this help message and exit" });
    }

    /// <summary>The program name.</summary>
    public string Prog { get; }

    /// <summary>The <c>description=</c> printed after the usage in the help.</summary>
    public string? Description { get; init; }

    /// <summary>The <c>epilog=</c> printed after the arguments in the help.</summary>
    public string? Epilog { get; init; }

    internal IReadOnlyList<ParserAction> Actions => actions;

    /// <summary>argparse's <c>add_argument</c>.</summary>
    /// <param name="argument">The argument to add.</param>
    /// <exception cref="ArgumentException">A positional argument has no <see cref="Argument.Dest"/>, or an option string is taken.</exception>
    public void AddArgument(Argument argument)
    {
        ArgumentNullException.ThrowIfNull(argument);
        ParserAction action = new(argument);
        foreach (string option in action.OptionStrings)
        {
            if (FindOption(option) is not null)
            {
                throw new ArgumentException($"argument {action.Name}: conflicting option string: {option}", nameof(argument));
            }
        }

        actions.Add(action);
        optionStrings.AddRange(action.OptionStrings.Select(option => KeyValuePair.Create(option, action)));
        hasNegativeNumberOptions |= action.OptionStrings.Any(NegativeNumberOption.IsMatch);
    }

    /// <summary>argparse's <c>parse_args</c>: the values, or the exit argparse takes with what it printed.</summary>
    /// <param name="arguments">The command-line strings after the program name.</param>
    /// <param name="parserConsole">The environment and terminal argparse reads.</param>
    /// <returns>The outcome.</returns>
    public ArgumentParseOutcome Parse(IReadOnlyList<string> arguments, ArgumentParserConsole parserConsole)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        ArgumentNullException.ThrowIfNull(parserConsole);
        console = parserConsole;
        try
        {
            return new ArgumentParseOutcome(new ParseRun(this, arguments).Run(), 0, string.Empty, string.Empty);
        }
        catch (ParserExit exit)
        {
            return new ArgumentParseOutcome(null, 0, exit.StandardOutput, string.Empty);
        }
        catch (ArgumentError error)
        {
            return Error(error.Message, parserConsole);
        }
    }

    /// <summary>argparse's <c>parser.error(message)</c>: the usage and <c>&lt;prog&gt;: error: &lt;message&gt;</c> on standard error, exit 2.</summary>
    /// <param name="message">The error message.</param>
    /// <param name="parserConsole">The environment and terminal argparse reads.</param>
    /// <returns>The outcome.</returns>
    public ArgumentParseOutcome Error(string message, ArgumentParserConsole parserConsole)
    {
        ArgumentNullException.ThrowIfNull(parserConsole);
        string usage = new HelpFormatter(Prog, parserConsole).FormatUsage(actions);
        return new ArgumentParseOutcome(null, 2, string.Empty, $"{usage}{Prog}: error: {message}\n");
    }

    internal string FormatHelp() => new HelpFormatter(Prog, console!).FormatHelp(actions, Description, Epilog);

    internal string FormatVersion(string version) => new HelpFormatter(Prog, console!).FormatVersion(version);

    internal ParserAction? FindOption(string option) =>
        optionStrings.FirstOrDefault(pair => pair.Key == option).Value;

    // ArgumentParser._parse_optional (Lib/argparse.py lines 2434-2478).
    internal List<OptionMatch>? MatchOption(string argument) =>
        argument.StartsWith('-') ? ExactMatch(argument) ?? AbbreviatedOrUnknown(argument) : null;

    private List<OptionMatch>? ExactMatch(string argument)
    {
        if (FindOption(argument) is ParserAction exact)
        {
            return [new OptionMatch(exact, argument, null, null)];
        }

        int equals = argument.IndexOf('=');
        return equals > 0 && FindOption(argument[..equals]) is ParserAction withValue
            ? [new OptionMatch(withValue, argument[..equals], "=", argument[(equals + 1)..])]
            : null;
    }

    private List<OptionMatch>? AbbreviatedOrUnknown(string argument)
    {
        if (argument.Length == 1)
        {
            return null;
        }

        List<OptionMatch> matches = PrefixMatches(argument);
        if (matches.Count > 0)
        {
            return matches;
        }

        return LooksLikeOperand(argument) ? null : [new OptionMatch(null, argument, null, null)];
    }

    private bool LooksLikeOperand(string argument) =>
        (NegativeNumber.IsMatch(argument) && !hasNegativeNumberOptions) || argument.Contains(' ');

    // ArgumentParser._get_option_tuples with allow_abbrev (Lib/argparse.py lines 2480-2522).
    private List<OptionMatch> PrefixMatches(string argument)
    {
        int equals = argument.IndexOf('=');
        OptionMatch prefix = equals < 0
            ? new OptionMatch(null, argument, null, null)
            : new OptionMatch(null, argument[..equals], "=", argument[(equals + 1)..]);
        string? shortOption = argument[1] == '-' ? null : argument[..2];
        List<OptionMatch> matches = [];
        foreach ((string option, ParserAction action) in optionStrings)
        {
            OptionMatch? match = PrefixMatch(option, action, shortOption, argument, prefix);
            if (match is not null)
            {
                matches.Add(match);
            }
        }

        return matches;
    }

    private static OptionMatch? PrefixMatch(string option, ParserAction action, string? shortOption, string argument, OptionMatch prefix)
    {
        if (option == shortOption)
        {
            return new OptionMatch(action, option, string.Empty, argument[2..]);
        }

        return option.StartsWith(prefix.OptionString, StringComparison.Ordinal) ? prefix with { Action = action, OptionString = option } : null;
    }
}
