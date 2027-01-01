using Snip.Globset;
using Snip.Ripgrep.Logging;
using Snip.Ripgrep.Matcher;
using Snip.Ripgrep.Options.Flags;
using Snip.Ripgrep.Searcher.Preprocessing;
using Snip.Ripgrep.Searching;
using Snip.Ripgrep.Selecting;

namespace Snip.Ripgrep;

/// <summary>Builds the matcher and the preprocessor of a search from the settings.</summary>
internal static class MatcherBuilder
{
    private const string RipgrepPrefix = "rg: ";
    private const int DividerLength = 79;

    /// <summary>Builds the matcher. Under <c>--engine auto</c>, patterns that the default engine refuses are tried as PCRE2's.</summary>
    /// <param name="settings">The parsed settings.</param>
    /// <param name="patterns">The patterns.</param>
    /// <param name="backtrackingLimit">The longest one search may take where .NET can only backtrack.</param>
    /// <param name="cancellation">Stops the building for a long list of plain texts, and each search with it.</param>
    /// <exception cref="OperationCanceledException"><paramref name="cancellation"/> was cancelled.</exception>
    /// <exception cref="RipgrepStoppedException">ripgrep refuses the patterns, or they use syntax that is not ported.</exception>
    public static RipgrepMatcher Build(RipgrepSettings settings, IReadOnlyList<string> patterns, TimeSpan backtrackingLimit, CancellationToken cancellation)
    {
        MatcherOptions options = ToOptions(settings, patterns) with { BacktrackingLimit = backtrackingLimit, Cancellation = cancellation };
        try
        {
            return settings.Engine == RipgrepEngineChoice.Auto ? BuildWithEither(options) : RipgrepMatcher.Build(options);
        }
        catch (RipgrepPatternException refused)
        {
            throw new RipgrepStoppedException(refused.ErrorText.TrimEnd('\n') + SuggestPcre2(settings.Engine, refused.ErrorText));
        }
        catch (NotSupportedException unported)
        {
            throw new RipgrepStoppedException("snip search: " + unported.Message);
        }
    }

    /// <summary>Prepares <c>--pre</c> and <c>-z</c>; null when neither is given.</summary>
    /// <param name="settings">The parsed settings.</param>
    /// <param name="environment">The machine.</param>
    /// <param name="log">Where <c>--debug</c> tells which programs cannot be used; null without it.</param>
    /// <exception cref="RipgrepStoppedException">The program cannot be found, or a <c>--pre-glob</c> glob is not valid.</exception>
    public static PreprocessedInputOpener? BuildOpener(RipgrepSettings settings, RipgrepEnvironment environment, RipgrepLog? log)
    {
        PreprocessingOptions options = new()
        {
            Preprocessor = string.IsNullOrEmpty(settings.Preprocessor) ? null : settings.Preprocessor,
            PreprocessorGlobs = settings.PreprocessorGlobs,
            SearchZip = settings.SearchZip,
            WorkingDirectory = environment.WorkingDirectory,
            IsWindows = environment.IsWindows,
        };
        if (options.Preprocessor is null && !options.SearchZip)
        {
            return null;
        }

        try
        {
            return new PreprocessedInputOpener(
                options, environment.Programs, environment.ProgramStarter, path => FileSearcher.OpenFile(Path.Combine(environment.WorkingDirectory, path)),
                message => log?.Write(LogSource.Decompression(message.SourceLine), message.Text));
        }
        catch (ExecutableResolutionException notFound)
        {
            throw RipgrepStoppedException.FromRipgrep(notFound.Message);
        }
        catch (GlobSyntaxException problem)
        {
            throw RipgrepStoppedException.FromRipgrep(GlobErrorText.Format(problem.Pattern, problem));
        }
    }

    private static string SuggestPcre2(RipgrepEngineChoice engine, string error)
    {
        bool needsPcre2 = error.Contains("backreferences", StringComparison.Ordinal) || error.Contains("look-around", StringComparison.Ordinal);
        return engine == RipgrepEngineChoice.Default && needsPcre2
            ? "\n\nConsider enabling PCRE2 with the --pcre2 flag, which can handle backreferences\nand look-around."
            : string.Empty;
    }

    private static MatcherOptions ToOptions(RipgrepSettings settings, IReadOnlyList<string> patterns) => new()
    {
        Patterns = patterns,
        FixedStrings = settings.FixedStrings,
        WordRegexp = settings.WordRegexp,
        LineRegexp = settings.LineRegexp,
        Case = settings.CaseMode switch
        {
            RipgrepCaseMode.Insensitive => CaseMode.Insensitive,
            RipgrepCaseMode.Smart => CaseMode.Smart,
            _ => CaseMode.Sensitive,
        },
        InvertMatch = settings.InvertMatch,
        NoUnicode = settings.NoUnicode,
        Multiline = settings.Multiline,
        MultilineDotAll = settings.MultilineDotall,
        LineTerminator = InputSettings.TerminatorOf(settings),
        RefusesNul = !(settings.Text || settings.NullData),
        RegexSizeLimit = settings.RegexSizeLimit ?? new MatcherOptions().RegexSizeLimit,
        Pcre2 = settings.Engine == RipgrepEngineChoice.Pcre2,
    };

    private static RipgrepMatcher BuildWithEither(MatcherOptions options)
    {
        try
        {
            return RipgrepMatcher.Build(options);
        }
        catch (RipgrepPatternException byDefaultEngine)
        {
            return BuildWithPcre2(options, byDefaultEngine);
        }
    }

    private static RipgrepMatcher BuildWithPcre2(MatcherOptions options, RipgrepPatternException byDefaultEngine)
    {
        try
        {
            return RipgrepMatcher.Build(options with { Pcre2 = true });
        }
        catch (RipgrepPatternException byPcre2)
        {
            string divider = new('~', DividerLength);
            throw new RipgrepPatternException(
                "rg: regex could not be compiled with either the default regex engine or with PCRE2.\n\n"
                + $"default regex engine error:\n{divider}\n{TextOf(byDefaultEngine)}\n{divider}\n\n"
                + $"PCRE2 regex engine error:\n{TextOf(byPcre2)}\n");
        }
    }

    private static string TextOf(RipgrepPatternException refused) => refused.ErrorText[RipgrepPrefix.Length..].TrimEnd('\n');
}
