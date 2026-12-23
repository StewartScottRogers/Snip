namespace Snip.Gdu.Options;

/// <summary>
/// pflag's parse of gdu's command line over options the config file already set: long flags
/// (<c>--top 5</c>, <c>--top=5</c>), bundled shorthands (<c>-npa</c>, <c>-t5</c>, <c>-t=5</c>),
/// positional directories anywhere, and <c>--</c> ending the flags. A list flag's first use
/// replaces the list; each later use appends.
/// </summary>
internal sealed class GduFlagParser
{
    private readonly Queue<string> remaining;
    private readonly List<string> paths = [];
    private readonly HashSet<GduSetting> changed = [];
    private GduOptions options;
    private bool endedByTerminator;

    private GduFlagParser(IReadOnlyList<string> arguments, GduOptions options)
    {
        remaining = new Queue<string>(arguments);
        this.options = options;
    }

    /// <summary>
    /// Parses <paramref name="arguments"/> over <paramref name="initial"/>; returns the options, or
    /// null with pflag's error message in <paramref name="error"/>.
    /// </summary>
    public static GduOptions? Parse(IReadOnlyList<string> arguments, GduOptions initial, out string? error)
    {
        GduFlagParser parser = new(arguments, initial);
        error = parser.ParseAll();
        return error is null ? parser.options with { Paths = parser.paths } : null;
    }

    /// <summary>Parses <paramref name="arguments"/> over gdu's defaults for the flags they set, not their values.</summary>
    public static GduParsedFlags ParseSetFlags(IReadOnlyList<string> arguments)
    {
        GduFlagParser parser = new(arguments, new GduOptions());
        string? error = parser.ParseAll();
        return new GduParsedFlags([.. parser.changed.Select(setting => setting.FlagName!)], parser.paths, parser.endedByTerminator, error);
    }

    private string? ParseAll()
    {
        while (remaining.TryDequeue(out string? argument))
        {
            string? error = ParseArgument(argument);
            if (error is not null)
            {
                return error;
            }
        }

        return null;
    }

    private string? ParseArgument(string argument)
    {
        if (argument.Length < 2 || argument[0] != '-')
        {
            paths.Add(argument);
            return null;
        }

        if (argument == "--")
        {
            endedByTerminator = true;
            paths.AddRange(remaining);
            remaining.Clear();
            return null;
        }

        return argument[1] == '-' ? ParseLong(argument) : ParseShorthands(argument);
    }

    private string? ParseLong(string argument)
    {
        string body = argument[2..];
        if (body[0] is '-' or '=')
        {
            return $"bad flag syntax: {argument}";
        }

        string[] nameAndValue = body.Split('=', 2);
        GduSetting? setting = GduSettings.FindFlag(nameAndValue[0]);
        if (setting is null)
        {
            return $"unknown flag: --{nameAndValue[0]}";
        }

        return nameAndValue.Length == 2 ? Set(setting, nameAndValue[1]) : SetWithoutInlineValue(setting, argument);
    }

    /// <summary>Sets a flag given no <c>=value</c>: a bool becomes true, any other takes the next argument.</summary>
    private string? SetWithoutInlineValue(GduSetting setting, string flagText)
    {
        if (setting.Kind == GduSettingKind.Bool)
        {
            return Set(setting, "true");
        }

        return remaining.TryDequeue(out string? value) ? Set(setting, value) : $"flag needs an argument: {flagText}";
    }

    private string? ParseShorthands(string argument)
    {
        string shorthands = argument[1..];
        while (shorthands.Length > 0)
        {
            string? error = ParseShorthand(ref shorthands);
            if (error is not null)
            {
                return error;
            }
        }

        return null;
    }

    private string? ParseShorthand(ref string shorthands)
    {
        string all = shorthands;
        char letter = all[0];
        shorthands = all[1..];
        GduSetting? setting = GduSettings.FindShorthand(letter);
        if (setting is null)
        {
            return $"unknown shorthand flag: '{letter}' in -{all}";
        }

        string? inlineValue = ShorthandInlineValue(all, setting);
        if (inlineValue is not null)
        {
            shorthands = "";
            return Set(setting, inlineValue);
        }

        return SetWithoutInlineValue(setting, $"'{letter}' in -{all}");
    }

    /// <summary>
    /// The value written in the same argument after a shorthand: <c>-t=5</c> for any flag, and
    /// <c>-t5</c> for a flag that is not a bool; else null.
    /// </summary>
    private static string? ShorthandInlineValue(string shorthands, GduSetting setting)
    {
        if (shorthands.Length > 2 && shorthands[1] == '=')
        {
            return shorthands[2..];
        }

        return setting.Kind != GduSettingKind.Bool && shorthands.Length > 1 ? shorthands[1..] : null;
    }

    private string? Set(GduSetting setting, string text)
    {
        string? error = ParseValue(setting, text, out GduSettingValue value);
        if (error is not null)
        {
            return $"invalid argument {GoQuote.Quote(text)} for {GoQuote.Quote(setting.DisplayName)} flag: {error}";
        }

        options = setting.Apply(options, value);
        changed.Add(setting);
        return null;
    }

    private string? ParseValue(GduSetting setting, string text, out GduSettingValue value)
    {
        value = new GduSettingValue(false, 0, text, []);
        if (setting.Kind == GduSettingKind.Bool)
        {
            string? boolError = GoStrconv.ParseBool(text, out bool flag);
            value = value with { Bool = flag };
            return boolError;
        }

        if (setting.Kind == GduSettingKind.Int)
        {
            string? intError = GoStrconv.ParseInt(text, out long number);
            value = value with { Int = number };
            return intError;
        }

        if (setting.Kind == GduSettingKind.StringList)
        {
            string? listError = GoCsv.ReadRecord(text, out IReadOnlyList<string> fields);
            value = value with { List = changed.Contains(setting) ? [.. setting.ReadList!(options), .. fields] : fields };
            return listError;
        }

        return null;
    }
}
