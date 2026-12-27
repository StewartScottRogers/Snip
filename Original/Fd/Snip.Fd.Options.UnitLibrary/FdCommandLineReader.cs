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
    private (FdOptionSpec Spec, IReadOnlyList<string> Values)? _uncheckedValue;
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

        CheckWhatStandsBefore();
        ValidateTogether();
        return _options;
    }

    /// <summary>
    /// Refuses what clap checks once every argument is read: two arguments fd refuses together, and
    /// <c>--batch-size</c> with neither <c>--exec</c> nor <c>--exec-batch</c> (fd accepts it beside <c>--exec</c>, and alone
    /// beside <c>-q</c>, <c>-1</c> or <c>--max-results</c>, which refuse <c>--exec-batch</c>).
    /// </summary>
    private void ValidateTogether()
    {
        bool lacksExecBatch = IsGiven(FdOptionCatalogue.BatchSizeUsage) && !IsGiven(FdOptionCatalogue.ExecBatchUsage);
        RefuseConflict(lacksExecBatch);
        if (lacksExecBatch && !IsGiven(FdOptionCatalogue.ExecUsage) && !FdOptionCatalogue.LimitUsages.Any(IsGiven))
        {
            throw FdUsageErrors.RequiredMissing(
                FdOptionCatalogue.ExecBatchUsage,
                _used.UsageLineRequiring(programName, FdOptionCatalogue.ExecBatchUsage));
        }
    }

    private void RefuseConflict(bool lacksExecBatch)
    {
        if (FirstConflict() is var (first, others))
        {
            // clap's usage line starts with an option another requires, even when that is not what it reports, unless it is one of the others.
            string? required = lacksExecBatch && !others.Contains(FdOptionCatalogue.ExecBatchUsage) ? FdOptionCatalogue.ExecBatchUsage : null;
            throw FdUsageErrors.ArgumentConflict(first, others, _used.UsageLineWithout(programName, others, required));
        }
    }

    private bool IsGiven(string usageToken) => _used.PositionOf(usageToken) >= 0;

    /// <summary>The conflict clap reports: of the arguments given that conflict with others, the one given first, and those others.</summary>
    private (string First, IReadOnlyList<string> Others)? FirstConflict()
    {
        foreach (string token in _used.Tokens)
        {
            string[] others = [.. _used.Tokens.Where(other => FdOptionCatalogue.Conflicts.Any(pair => pair == (token, other) || pair == (other, token)))];
            if (others.Length > 0)
            {
                return FdOptionCatalogue.LimitUsages.Contains(token)
                    ? (token, [.. others.SelectMany(FdOptionCatalogue.ListedBesideALimit).Distinct()])
                    : (token, others);
            }
        }

        return null;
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
        ApplyUncheckedValue();
        if (_options.Pattern is null)
        {
            _options = _options with { Pattern = argument };
            _used.PatternGiven = true;
            return;
        }

        _options = _options with { SearchPaths = [.. _options.SearchPaths, argument] };
        _used.Use(FdUsedArguments.PathsToken, movesOnRepeat: false);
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

    /// <summary>
    /// Applies the value that was given to an option as an argument of its own. clap checks it only when it reaches a pattern, a
    /// path, the next option it knows or the end, so an unknown option after a value that is not valid is what it reports.
    /// </summary>
    private void ApplyUncheckedValue()
    {
        if (_uncheckedValue is var (spec, values))
        {
            _uncheckedValue = null;
            _options = spec.Apply(_options, values, accounts);
        }
    }

    private void CheckWhatStandsBefore()
    {
        ApplyUncheckedValue();
        RefuseEmptyPath();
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
        CheckWhatStandsBefore();
        _uncheckedValue = (spec, attached is null ? TakeValues(spec) : [attached]);
        if (spec.Kind == FdOptionKind.Flag || attached is not null)
        {
            ApplyUncheckedValue();
        }

        CountAsUsed(spec);
    }

    private void CountAsUsed(FdOptionSpec spec)
    {
        ForgetReplaced(spec);
        if (spec.Undoes is string undone)
        {
            _used.Remove(undone);
        }
        else if (!spec.LeftOutOfUsage)
        {
            _used.Use(spec.UsageToken, spec.MovesOnRepeat);
        }
    }

    private void ForgetReplaced(FdOptionSpec? spec)
    {
        string? replaced = spec?.Replaces;
        if (replaced is not null)
        {
            _used.Remove(replaced);
        }
    }

    private IReadOnlyList<string> TakeValues(FdOptionSpec spec)
    {
        if (spec.Kind is FdOptionKind.Flag or FdOptionKind.OptionalAttachedValue)
        {
            return [];
        }

        return spec.Kind == FdOptionKind.Command ? TakeCommand(spec) : [TakeValue(spec)];
    }

    private string TakeValue(FdOptionSpec spec) =>
        _index < arguments.Count && (spec.TakesValueStartingWithDash || !LooksLikeOption(arguments[_index]))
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
            CheckWhatStandsBefore();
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
            ForgetReplaced(FdOptionCatalogue.FindLong(suggestion.Key, unix));
            _used.Use(token, movesOnRepeat: false);
        }
        else if (FdOptionCatalogue.FindLong(suggestion.Key, unix)?.Undoes is string undone)
        {
            _used.Remove(undone);
        }
    }

    private FdCommandLineException UnknownShort(char name)
    {
        if (!FdOptionCatalogue.IsUpstreamShort(name, unix))
        {
            return FdUsageErrors.UnknownArgument("-" + name, null, FdUsedArguments.DefaultUsageLine(programName));
        }

        CheckWhatStandsBefore();
        return FdUsageErrors.NotYetPorted("-" + name);
    }
}
