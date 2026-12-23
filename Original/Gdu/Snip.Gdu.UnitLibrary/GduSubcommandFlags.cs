using Snip.Gdu.Report.Json;

namespace Snip.Gdu;

/// <summary>
/// pflag's parse of a cobra subcommand's own flags: <c>-h</c>/<c>--help</c>, and
/// <c>--no-descriptions</c> on a shell's completion command; every other word is an argument,
/// and <c>--</c> makes the rest arguments too.
/// </summary>
internal sealed class GduSubcommandFlags
{
    private const string HelpFlag = "-h, --help";
    private const string NoDescriptionsFlag = "--no-descriptions";

    private static readonly HashSet<string> TrueTexts = new(StringComparer.Ordinal) { "1", "t", "T", "true", "TRUE", "True" };
    private static readonly HashSet<string> FalseTexts = new(StringComparer.Ordinal) { "0", "f", "F", "false", "FALSE", "False" };

    private readonly bool _takesNoDescriptions;
    private readonly List<string> _arguments = [];
    private readonly HashSet<string> _setFlags = new(StringComparer.Ordinal);

    private GduSubcommandFlags(bool takesNoDescriptions) => _takesNoDescriptions = takesNoDescriptions;

    /// <summary>Whether <c>-h</c> or <c>--help</c> was given (and last set true).</summary>
    public bool Help { get; private set; }

    /// <summary>Whether <c>--no-descriptions</c> was given (and last set true).</summary>
    public bool NoDescriptions { get; private set; }

    /// <summary>The words that are not flags, in order.</summary>
    public IReadOnlyList<string> Arguments => _arguments;

    /// <summary>The long names of the flags given, whatever their value.</summary>
    public IReadOnlyCollection<string> SetFlags => _setFlags;

    /// <summary>Whether a <c>--</c> ended the flags.</summary>
    public bool EndedByTerminator { get; private set; }

    /// <summary>pflag's error message for the first bad flag, else null.</summary>
    public string? Error { get; private set; }

    /// <summary>Parses <paramref name="arguments"/>.</summary>
    /// <param name="arguments">The subcommand's arguments.</param>
    /// <param name="takesNoDescriptions">Whether <c>--no-descriptions</c> is a flag of this subcommand.</param>
    public static GduSubcommandFlags Parse(IReadOnlyList<string> arguments, bool takesNoDescriptions)
    {
        GduSubcommandFlags flags = new(takesNoDescriptions);
        for (int index = 0; index < arguments.Count && flags.Error is null; index++)
        {
            string argument = arguments[index];
            if (argument == "--")
            {
                flags.EndedByTerminator = true;
                flags._arguments.AddRange(arguments.Skip(index + 1));
                break;
            }

            flags.Error = flags.ParseArgument(argument);
        }

        return flags;
    }

    private string? ParseArgument(string argument)
    {
        if (argument.Length < 2 || argument[0] != '-')
        {
            _arguments.Add(argument);
            return null;
        }

        return argument[1] == '-' ? ParseLong(argument) : ParseShorthands(argument[1..]);
    }

    private string? ParseLong(string argument)
    {
        string body = argument[2..];
        if (body[0] is '-' or '=')
        {
            return $"bad flag syntax: {argument}";
        }

        (string name, string? value) = SplitValue(body);
        return SetLong(name, value);
    }

    private static (string Name, string? Value) SplitValue(string body)
    {
        int equals = body.IndexOf('=', StringComparison.Ordinal);
        return equals < 0 ? (body, null) : (body[..equals], body[(equals + 1)..]);
    }

    private string? SetLong(string name, string? value)
    {
        if (name == "help")
        {
            return SetHelp(value);
        }

        return name == "no-descriptions" && _takesNoDescriptions ? SetNoDescriptions(value) : $"unknown flag: --{name}";
    }

    private string? ParseShorthands(string shorthands)
    {
        for (int index = 0; index < shorthands.Length; index++)
        {
            if (shorthands[index] != 'h')
            {
                return $"unknown shorthand flag: '{shorthands[index]}' in -{shorthands[index..]}";
            }

            if (index + 2 < shorthands.Length && shorthands[index + 1] == '=')
            {
                return SetHelp(shorthands[(index + 2)..]);
            }

            SetHelp(null);
        }

        return null;
    }

    private string? SetHelp(string? value)
    {
        _setFlags.Add("help");
        string? error = ParseBool(value, HelpFlag, out bool help);
        Help = error is null ? help : Help;
        return error;
    }

    private string? SetNoDescriptions(string? value)
    {
        _setFlags.Add("no-descriptions");
        string? error = ParseBool(value, NoDescriptionsFlag, out bool noDescriptions);
        NoDescriptions = error is null ? noDescriptions : NoDescriptions;
        return error;
    }

    // Go's strconv.ParseBool; a boolean flag without a value is true.
    private static string? ParseBool(string? value, string flag, out bool result)
    {
        result = value is null || TrueTexts.Contains(value);
        return result || FalseTexts.Contains(value!)
            ? null
            : $"invalid argument {GoQuotedText.Quote(value!)} for \"{flag}\" flag: strconv.ParseBool: parsing {GoQuotedText.Quote(value!)}: invalid syntax";
    }
}
