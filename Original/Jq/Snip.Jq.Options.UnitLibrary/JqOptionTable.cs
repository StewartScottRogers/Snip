namespace Snip.Jq.Options;

/// <summary>Every option jq-1.8.2's <c>main</c> recognises, in the order of its <c>isoption</c> chain.</summary>
internal static class JqOptionTable
{
    /// <summary>Gets every option.</summary>
    public static IReadOnlyList<JqOption> All { get; } =
    [
        Flag('s', "slurp", flags => flags with { Slurp = true }),
        Flag('r', "raw-output", flags => flags with { RawOutput = true }),
        Flag(null, "raw-output0", flags => flags with { RawOutput = true, NoLineFeed = true, NulAfterEachResult = true }),
        Flag('j', "join-output", flags => flags with { RawOutput = true, NoLineFeed = true }),
        Flag('c', "compact-output", flags => flags with { Pretty = false, IndentWidth = 0, UseTab = false }),
        Flag('C', "color-output", flags => flags with { ColourOutput = true }),
        Flag('M', "monochrome-output", flags => flags with { MonochromeOutput = true }),
        Flag('a', "ascii-output", flags => flags with { AsciiOutput = true }),
        Flag(null, "unbuffered", flags => flags with { Unbuffered = true }),
        Flag('S', "sort-keys", flags => flags with { SortKeys = true }),
        Flag('R', "raw-input", flags => flags with { RawInput = true }),
        Flag('n', "null-input", flags => flags with { NullInput = true }),
        Flag('f', "from-file", flags => flags with { FromFile = true }),
        new('L', "library-path", JqOptionHandlers.LibraryPath),
        Flag('b', "binary", flags => flags with { Binary = true }),
        Flag(null, "tab", flags => flags with { Pretty = true, IndentWidth = 0, UseTab = true }),
        new(null, "indent", JqOptionHandlers.Indent),
        Flag(null, "seq", flags => flags with { Seq = true }),
        Flag(null, "stream", flags => flags with { Stream = true }),
        Flag(null, "stream-errors", flags => flags with { Stream = true, StreamErrors = true }),
        Flag('e', "exit-status", flags => flags with { ExitStatus = true }),
        new(null, "args", state => JqOptionHandlers.PositionalMode(state, json: false)),
        new(null, "jsonargs", state => JqOptionHandlers.PositionalMode(state, json: true)),
        new(null, "arg", JqOptionHandlers.Arg),
        new(null, "argjson", JqOptionHandlers.ArgJson),
        new(null, "rawfile", state => JqOptionHandlers.ArgumentFile(state, raw: true)),
        new(null, "slurpfile", state => JqOptionHandlers.ArgumentFile(state, raw: false)),
        Flag(null, "debug-dump-disasm", flags => flags with { DumpDisassembly = true }),
        Flag(null, "debug-trace=all", flags => flags with { DebugTraceAll = true }),
        Flag(null, "debug-trace", flags => flags with { DebugTrace = true }),
        new('h', "help", state => JqParseResult.Ended(JqParseOutcome.ShowHelp, state.Build())),
        new('V', "version", state => JqParseResult.Ended(JqParseOutcome.ShowVersion, state.Build())),
        new(null, "build-configuration", state => JqParseResult.Ended(JqParseOutcome.ShowBuildConfiguration, state.Build())),
        new(null, "run-tests", JqOptionHandlers.RunTests),
    ];

    /// <summary>Gets the options by long name.</summary>
    public static IReadOnlyDictionary<string, JqOption> ByLongName { get; } =
        All.ToDictionary(option => option.LongName, StringComparer.Ordinal);

    /// <summary>Gets the options that have a short letter, by letter.</summary>
    public static IReadOnlyDictionary<char, JqOption> ByShortName { get; } =
        All.Where(option => option.ShortName is not null).ToDictionary(option => option.ShortName!.Value);

    private static JqOption Flag(char? shortName, string longName, Func<JqCommandLine, JqCommandLine> set)
    {
        return new JqOption(shortName, longName, state =>
        {
            state.Flags = set(state.Flags);
            return null;
        });
    }
}
