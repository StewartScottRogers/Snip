namespace Snip.Miller.Verbs.Join;

/// <summary>Reads <c>join</c>'s flags as mlr 6.24.0's <c>transformerJoinParseCLI</c> does, with its messages.</summary>
internal static class JoinFlagParser
{
    private const string Prefix = "mlr join: ";

    private static readonly Dictionary<string, Action<JoinOptions, string>> ValueFlags = new(StringComparer.Ordinal)
    {
        ["--prepipe"] = (options, value) => (options.Prepipe, options.PrepipeIsRaw) = (value, false),
        ["--prepipex"] = (options, value) => (options.Prepipe, options.PrepipeIsRaw) = (value, true),
        ["-f"] = (options, value) => options.LeftFileName = value,
        ["-j"] = (options, value) => options.OutputJoinFieldNames = SplitList(value),
        ["-l"] = (options, value) => options.LeftJoinFieldNames = SplitList(value),
        ["-r"] = (options, value) => options.RightJoinFieldNames = SplitList(value),
        ["--lk"] = (options, value) => options.LeftKeepFieldNames = SplitList(value),
        ["--left-keep-field-names"] = (options, value) => options.LeftKeepFieldNames = SplitList(value),
        ["--lp"] = (options, value) => options.LeftPrefix = value,
        ["--rp"] = (options, value) => options.RightPrefixes = [value],
        ["--rp-list"] = (options, value) => options.RightPrefixes = value.Split(','),
    };

    private static readonly Dictionary<string, Action<JoinOptions>> SwitchFlags = new(StringComparer.Ordinal)
    {
        ["--np"] = options => options.EmitPairables = false,
        ["--ul"] = options => options.EmitLeftUnpairables = true,
        ["--ur"] = options => options.EmitRightUnpairables = true,
        ["--ignore-empty"] = options => options.IgnoreEmptyJoinFields = true,
        ["-u"] = options => options.AllowUnsortedInput = true,
        ["-s"] = options => options.AllowUnsortedInput = false,
        ["--sorted-input"] = options => options.AllowUnsortedInput = false,
    };

    /// <summary>Reads join's flags from just after the verb's name.</summary>
    /// <param name="arguments">The whole command line.</param>
    /// <param name="verbIndex">The index of <c>join</c>.</param>
    /// <param name="leftFileFormat">The main flag table, for the left file's input flags.</param>
    /// <returns>The options and where they end, mlr's message, or a request for help.</returns>
    internal static JoinParse Parse(IReadOnlyList<string> arguments, int verbIndex, IJoinLeftFileFormat leftFileFormat)
    {
        JoinOptions options = new() { OutputJoinFieldNames = null!, LeftJoinFieldNames = null!, RightJoinFieldNames = null! };
        List<string> formatFlags = [];
        int index = verbIndex + 1;
        string? error = null;
        while (error is null && IsFlag(arguments, index))
        {
            if (IsHelp(arguments[index]))
            {
                return JoinParse.HelpRequested();
            }

            error = TakeFlag(arguments, ref index, options, formatFlags, leftFileFormat);
        }

        options.LeftFileFormatFlags = formatFlags;
        error ??= Finish(options, leftFileFormat.CheckFlags(formatFlags));
        return error is null ? JoinParse.Parsed(index, options) : JoinParse.Failed(error);
    }

    private static bool IsHelp(string flag) => flag is "-h" or "--help";

    private static bool IsFlag(IReadOnlyList<string> arguments, int index) =>
        index < arguments.Count && arguments[index].StartsWith('-') && arguments[index] != "--";

    private static string? TakeFlag(IReadOnlyList<string> arguments, ref int index, JoinOptions options, List<string> formatFlags, IJoinLeftFileFormat leftFileFormat)
    {
        string flag = arguments[index];
        if (SwitchFlags.TryGetValue(flag, out Action<JoinOptions>? setSwitch))
        {
            setSwitch(options);
            index++;
            return null;
        }

        if (ValueFlags.TryGetValue(flag, out Action<JoinOptions, string>? setValue))
        {
            if (index + 1 >= arguments.Count)
            {
                return $"{Prefix}option \"{flag}\" missing argument(s)";
            }

            setValue(options, arguments[index + 1]);
            index += 2;
            return null;
        }

        return TakeLeftFileFormatFlag(arguments, ref index, formatFlags, leftFileFormat);
    }

    private static string? TakeLeftFileFormatFlag(IReadOnlyList<string> arguments, ref int index, List<string> formatFlags, IJoinLeftFileFormat leftFileFormat)
    {
        JoinLeftFileFlag taken = leftFileFormat.TakeFlag(arguments, index);
        if (taken.ErrorMessage is not null)
        {
            return taken.ErrorMessage;
        }

        if (taken.End <= index)
        {
            return Prefix + "input format option not recognized";
        }

        formatFlags.AddRange(arguments.Skip(index).Take(taken.End - index));
        index = taken.End;
        return null;
    }

    private static string? Finish(JoinOptions options, string? formatError)
    {
        if (formatError is not null)
        {
            return Prefix + formatError;
        }

        if (options.LeftFileName.Length == 0)
        {
            return Prefix + "need left file name";
        }

        if (!options.EmitPairables && !options.EmitLeftUnpairables && !options.EmitRightUnpairables)
        {
            return Prefix + "all emit flags are unset; no output is possible";
        }

        return FinishFieldNames(options);
    }

    private static string? FinishFieldNames(JoinOptions options)
    {
        if (options.OutputJoinFieldNames is null)
        {
            return Prefix + "need output field names";
        }

        options.LeftJoinFieldNames ??= options.OutputJoinFieldNames;
        options.RightJoinFieldNames ??= options.OutputJoinFieldNames;
        int count = options.OutputJoinFieldNames.Count;
        if (options.LeftJoinFieldNames.Count != count || options.RightJoinFieldNames.Count != count)
        {
            return Prefix + "left, right, and output field lists must have same length";
        }

        return null;
    }

    /// <summary>Splits a comma-separated list as Miller's <c>lib.SplitString</c> does: the empty string is the empty list.</summary>
    private static string[] SplitList(string value) => value.Length == 0 ? [] : value.Split(',');
}
