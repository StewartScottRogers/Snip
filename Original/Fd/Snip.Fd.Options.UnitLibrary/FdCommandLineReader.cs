using Snip.Fd.Filters;

namespace Snip.Fd.Options;

/// <summary>Reads one fd command line argument by argument, as clap's parser walks it.</summary>
/// <param name="arguments">The arguments.</param>
/// <param name="programName">The program name for usage lines.</param>
/// <param name="unix">Whether fd was built for Unix.</param>
/// <param name="accounts">Resolves a user or group name given to <c>--owner</c>.</param>
internal sealed class FdCommandLineReader(IReadOnlyList<string> arguments, string programName, bool unix, IAccountLookup accounts)
{
    private const string CommandTerminator = ";";

    private readonly FdUsedArguments _used = new();
    private FdOptions _options = new();
    private int _index;
    private bool _positionalOnly;
    private bool _emptyPathGiven;

    /// <summary>Reads every argument, or those up to the first that asks for help or the version: fd checks nothing after it.</summary>
    /// <returns>The options.</returns>
    /// <exception cref="FdCommandLineException">fd refuses the command line.</exception>
    public FdOptions ReadAll()
    {
        while (_index < arguments.Count)
        {
            ReadArgument(arguments[_index++]);
            if (_options.Information is not null)
            {
                return _options;
            }
        }

        RefuseEmptyPath();
        ValidateExecOptions();
        return _options;
    }

    /// <summary>
    /// Refuses what clap checks once every argument is read: <c>--exec</c> with <c>--exec-batch</c>, naming
    /// the one given first, and <c>--batch-size</c> with neither (fd accepts it beside <c>--exec</c>).
    /// </summary>
    private void ValidateExecOptions()
    {
        int exec = _used.PositionOf(FdOptionCatalogue.ExecUsage);
        int batch = _used.PositionOf(FdOptionCatalogue.ExecBatchUsage);
        if (exec >= 0 && batch >= 0)
        {
            throw ExecConflict(execFirst: exec < batch);
        }

        if (exec < 0 && batch < 0 && _used.PositionOf(FdOptionCatalogue.BatchSizeUsage) >= 0)
        {
            throw FdUsageErrors.RequiredMissing(
                FdOptionCatalogue.ExecBatchUsage,
                _used.UsageLineRequiring(programName, FdOptionCatalogue.ExecBatchUsage));
        }
    }

    private FdCommandLineException ExecConflict(bool execFirst)
    {
        (string first, string other) = execFirst
            ? (FdOptionCatalogue.ExecUsage, FdOptionCatalogue.ExecBatchUsage)
            : (FdOptionCatalogue.ExecBatchUsage, FdOptionCatalogue.ExecUsage);
        return FdUsageErrors.ArgumentConflict(first, other, _used.UsageLineWithout(programName, other));
    }

    private static bool LooksLikeOption(string argument) => argument.Length > 1 && argument[0] == '-';

    private void ReadArgument(string argument)
    {
        if (_positionalOnly || !LooksLikeOption(argument))
        {
            AddPositional(argument);
        }
        else if (argument == "--")
        {
            _positionalOnly = true;
        }
        else if (argument[1] == '-')
        {
            ReadLong(argument[2..]);
        }
        else
        {
            ReadShortCluster(argument);
        }
    }

    private void AddPositional(string argument)
    {
        if (_options.Pattern is null)
        {
            _options = _options with { Pattern = argument };
            _used.PatternGiven = true;
            return;
        }

        _options = _options with { SearchPaths = [.. _options.SearchPaths, argument] };
        _used.PathsGiven = true;
        _emptyPathGiven |= argument.Length == 0;
    }

    /// <summary>
    /// Refuses an empty search path. clap checks the paths only when it reaches the next option it knows, or the
    /// end, so an unknown option after an empty path is what it reports.
    /// </summary>
    private void RefuseEmptyPath()
    {
        if (_emptyPathGiven)
        {
            throw FdUsageErrors.Plain("a value is required for '[path]...' but none was supplied");
        }
    }

    private void ReadLong(string body)
    {
        int equals = body.IndexOf('=', StringComparison.Ordinal);
        string name = equals < 0 ? body : body[..equals];
        string? attached = equals < 0 ? null : body[(equals + 1)..];
        FdOptionSpec spec = FdOptionCatalogue.FindLong(name, unix) ?? throw UnknownLong(name);
        if (spec.Kind == FdOptionKind.Flag && attached is not null)
        {
            throw FdUsageErrors.UnexpectedValue(programName, spec, attached);
        }

        ReadValues(spec, attached);
    }

    private void ReadShortCluster(string argument)
    {
        for (int position = 1; position < argument.Length && _options.Information is null; position++)
        {
            FdOptionSpec spec = FdOptionCatalogue.FindShort(argument[position], unix) ?? throw UnknownShort(argument[position]);
            if (spec.Kind != FdOptionKind.Flag)
            {
                ReadValues(spec, AttachedValue(argument[(position + 1)..]));
                return;
            }

            ReadValues(spec, null);
        }
    }

    /// <summary>The value in what follows a short option in its argument, or <see langword="null"/> when nothing does.</summary>
    private static string? AttachedValue(string rest) => rest.Length == 0 ? null : rest.StartsWith('=') ? rest[1..] : rest;

    private void ReadValues(FdOptionSpec spec, string? attached)
    {
        RefuseEmptyPath();
        IReadOnlyList<string> values = spec.Kind switch
        {
            FdOptionKind.Flag => [],
            _ when attached is not null => [attached],
            FdOptionKind.Command => TakeCommand(spec),
            _ => [TakeValue(spec)],
        };
        _options = spec.Apply(_options, values, accounts);
        if (spec.Undoes is string undone)
        {
            _used.Remove(undone);
        }
        else if (!spec.LeftOutOfUsage)
        {
            _used.Use(spec.UsageToken, spec.MovesOnRepeat);
        }
    }

    private string TakeValue(FdOptionSpec spec) =>
        _index < arguments.Count && !LooksLikeOption(arguments[_index])
            ? arguments[_index++]
            : throw FdUsageErrors.ValueRequired(spec);

    private List<string> TakeCommand(FdOptionSpec spec)
    {
        List<string> command = [];
        while (_index < arguments.Count && arguments[_index] != CommandTerminator)
        {
            command.Add(arguments[_index++]);
        }

        _index++;
        return command.Count > 0 ? command : throw FdUsageErrors.ValueRequired(spec);
    }

    private FdCommandLineException UnknownLong(string name)
    {
        if (FdOptionCatalogue.LongNamesFor(unix).Any(pair => pair.Key == name))
        {
            return FdUsageErrors.NotYetPorted("--" + name);
        }

        KeyValuePair<string, string?>? suggestion = SimilarOptionFinder.Find(name, unix);
        if (suggestion is { } similar)
        {
            CountAsGiven(similar);
        }

        return FdUsageErrors.UnknownArgument("--" + name, suggestion?.Key, _used.UsageLine(programName));
    }

    /// <summary>
    /// Counts the option clap suggests as given, as its usage line does: the line lists it, or, when it undoes another, leaves
    /// that one out.
    /// </summary>
    private void CountAsGiven(KeyValuePair<string, string?> suggestion)
    {
        if (suggestion.Value is string token)
        {
            _used.Use(token, movesOnRepeat: false);
        }
        else if (FdOptionCatalogue.FindLong(suggestion.Key, unix)?.Undoes is string undone)
        {
            _used.Remove(undone);
        }
    }

    private FdCommandLineException UnknownShort(char name) =>
        FdOptionCatalogue.IsUpstreamShort(name, unix)
            ? FdUsageErrors.NotYetPorted("-" + name)
            : FdUsageErrors.UnknownArgument("-" + name, null, FdUsedArguments.DefaultUsageLine(programName));
}
