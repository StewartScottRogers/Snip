using static Snip.Ripgrep.Options.Flags.RipgrepFlag;

namespace Snip.Ripgrep.Options.Flags;

/// <summary>ripgrep's Input and Search flags, as <c>rg --help</c> groups them, with their negations.</summary>
internal static class RipgrepInputAndSearchFlags
{
    /// <summary>The flags.</summary>
    public static IReadOnlyList<RipgrepFlag> All { get; } =
    [
        Valued("regexp", 'e', (s, v) => s with { PatternSources = [.. s.PatternSources, new(RipgrepPatternSourceKind.Regexp, v)] }),
        Valued("file", 'f', (s, v) => s with { PatternSources = [.. s.PatternSources, new(RipgrepPatternSourceKind.File, v)] }),
        Valued("in", null, (s, v) => s with { PathSources = [.. s.PathSources, new(RipgrepPathSourceKind.InFile, v)] }),
        Valued("in0", null, (s, v) => s with { PathSources = [.. s.PathSources, new(RipgrepPathSourceKind.In0File, v)] }),
        Valued("pre", null, (s, v) => s with { Preprocessor = v }),
        Switch("no-pre", null, s => s with { Preprocessor = null }),
        Valued("pre-glob", null, (s, v) => s with { PreprocessorGlobs = [.. s.PreprocessorGlobs, v] }),
        Switch("search-zip", 'z', s => s with { SearchZip = true }),
        Switch("no-search-zip", null, s => s with { SearchZip = false }),
        Switch("case-sensitive", 's', s => s with { CaseMode = RipgrepCaseMode.Sensitive }),
        Switch("ignore-case", 'i', s => s with { CaseMode = RipgrepCaseMode.Insensitive }),
        Switch("smart-case", 'S', s => s with { CaseMode = RipgrepCaseMode.Smart }),
        Switch("crlf", null, s => s with { Crlf = true, NullData = false }),
        Switch("no-crlf", null, s => s with { Crlf = false }),
        Valued("dfa-size-limit", null, (s, v) => s with { DfaSizeLimit = RipgrepValueParsers.Size(v) }),
        Valued("encoding", 'E', (s, v) => s with { Encoding = RipgrepValueParsers.Encoding(v) }),
        Switch("no-encoding", null, s => s with { Encoding = null }),
        Valued("engine", null, (s, v) => s with { Engine = RipgrepValueParsers.Engine(v) }),
        Switch("pcre2", 'P', s => s with { Engine = RipgrepEngineChoice.Pcre2 }),
        Switch("no-pcre2", null, s => s with { Engine = RipgrepEngineChoice.Default }),
        Switch("auto-hybrid-regex", null, s => s with { Engine = RipgrepEngineChoice.Auto }),
        Switch("no-auto-hybrid-regex", null, s => s with { Engine = RipgrepEngineChoice.Default }),
        Switch("fixed-strings", 'F', s => s with { FixedStrings = true }),
        Switch("no-fixed-strings", null, s => s with { FixedStrings = false }),
        Switch("invert-match", 'v', s => s with { InvertMatch = true }),
        Switch("no-invert-match", null, s => s with { InvertMatch = false }),
        Switch("line-regexp", 'x', s => s with { LineRegexp = true, WordRegexp = false }),
        Valued("max-bytes", null, (s, v) => s with { MaxBytes = RipgrepValueParsers.Number(v) }),
        Valued("max-count", 'm', (s, v) => s with { MaxCount = RipgrepValueParsers.Number(v) }),
        Switch("mmap", null, s => s with { Mmap = true }),
        Switch("no-mmap", null, s => s with { Mmap = false }),
        Switch("multiline", 'U', s => s with { Multiline = true, StopOnNonmatch = false }),
        Switch("no-multiline", null, s => s with { Multiline = false }),
        Switch("multiline-dotall", null, s => s with { MultilineDotall = true }),
        Switch("no-multiline-dotall", null, s => s with { MultilineDotall = false }),
        Switch("no-unicode", null, s => s with { NoUnicode = true }),
        Switch("unicode", null, s => s with { NoUnicode = false }),
        Switch("no-pcre2-unicode", null, s => s with { NoUnicode = true }),
        Switch("pcre2-unicode", null, s => s with { NoUnicode = false }),
        Switch("null-data", null, s => s with { NullData = true, Crlf = false }),
        Valued("regex-size-limit", null, (s, v) => s with { RegexSizeLimit = RipgrepValueParsers.Size(v) }),
        Switch("stop-on-nonmatch", null, s => s with { StopOnNonmatch = true, Multiline = false }),
        Switch("text", 'a', s => s with { Text = true, Binary = false }),
        Switch("no-text", null, s => s with { Text = false, Binary = false }),
        Valued("threads", 'j', (s, v) => s with { Threads = RipgrepValueParsers.Number(v) }),
        Switch("word-regexp", 'w', s => s with { WordRegexp = true, LineRegexp = false }),
    ];
}
