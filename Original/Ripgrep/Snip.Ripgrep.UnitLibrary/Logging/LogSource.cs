using Snip.Ripgrep.Options.Flags;

namespace Snip.Ripgrep.Logging;

/// <summary>
/// The place in ripgrep 16.0.0's source that prints a log message. rg starts each message with it, so it is part of the
/// output that <c>snip search</c> reproduces. The messages left out are listed in ADR-0322.
/// </summary>
/// <param name="Level">The level it needs.</param>
/// <param name="Target">The Rust module.</param>
/// <param name="File">The source file, separated by <c>/</c>.</param>
/// <param name="Line">The line in it.</param>
internal sealed record LogSource(RipgrepLogLevel Level, string Target, string File, int Line)
{
    private const string DecompressFile = "crates/cli/src/decompress.rs";

    /// <summary><c>RIPGREP_CONFIG_PATH</c> is not set.</summary>
    public static LogSource ConfigVariableNotSet { get; } = new(RipgrepLogLevel.Debug, "rg::flags::config", "crates/core/flags/config.rs", 19);

    /// <summary>The arguments the config file holds.</summary>
    public static LogSource ConfigArguments { get; } = new(RipgrepLogLevel.Debug, "rg::flags::config", "crates/core/flags/config.rs", 47);

    /// <summary><c>--no-config</c> is given.</summary>
    public static LogSource ConfigTurnedOff { get; } = new(RipgrepLogLevel.Debug, "rg::flags::parse", "crates/core/flags/parse.rs", 89);

    /// <summary>The config file adds no arguments.</summary>
    public static LogSource NoConfigArguments { get; } = new(RipgrepLogLevel.Debug, "rg::flags::parse", "crates/core/flags/parse.rs", 97);

    /// <summary>The working directory.</summary>
    public static LogSource WorkingDirectory { get; } = Resolving(RipgrepLogLevel.Debug, 976);

    /// <summary>How many paths the command line gives.</summary>
    public static LogSource PathCount { get; } = Resolving(RipgrepLogLevel.Debug, 1135);

    /// <summary>Whether they are one file.</summary>
    public static LogSource IsOneFile { get; } = Resolving(RipgrepLogLevel.Debug, 1146);

    /// <summary>No path is given, so standard input or the working directory is chosen.</summary>
    public static LogSource ImplicitPath { get; } = Resolving(RipgrepLogLevel.Debug, 1164);

    /// <summary>The working directory was chosen.</summary>
    public static LogSource WorkingDirectoryChosen { get; } = Resolving(RipgrepLogLevel.Debug, 1174);

    /// <summary>Standard input was chosen.</summary>
    public static LogSource StandardInputChosen { get; } = Resolving(RipgrepLogLevel.Debug, 1177);

    /// <summary>The <c>--hyperlink-format</c>.</summary>
    public static LogSource HyperlinkFormat { get; } = Resolving(RipgrepLogLevel.Debug, 1466);

    /// <summary><c>-j</c> gives the number of threads.</summary>
    public static LogSource ThreadsFromOption { get; } = Resolving(RipgrepLogLevel.Trace, 177);

    /// <summary><c>RIPGREP_THREADS</c> gives it.</summary>
    public static LogSource ThreadsFromVariable { get; } = Resolving(RipgrepLogLevel.Trace, 180);

    /// <summary>The processor count gives it.</summary>
    public static LogSource ThreadsByDefault { get; } = Resolving(RipgrepLogLevel.Trace, 187);

    /// <summary>The number of threads.</summary>
    public static LogSource Threads { get; } = Resolving(RipgrepLogLevel.Debug, 192);

    /// <summary>The directory that the patterns of <c>--ignore-file</c> start from.</summary>
    public static LogSource IgnoreFileDirectory { get; } = new(RipgrepLogLevel.Trace, "ignore::walk", "crates/ignore/src/walk.rs", 1111);

    /// <summary>An ignore file was read.</summary>
    public static LogSource IgnoreFileOpened { get; } = new(RipgrepLogLevel.Debug, "ignore::gitignore", "crates/ignore/src/gitignore.rs", 460);

    /// <summary>What is wrong with git's global excludes file.</summary>
    public static LogSource GlobalExcludesProblem { get; } = new(RipgrepLogLevel.Debug, "ignore::dir", "crates/ignore/src/dir.rs", 877);

    /// <summary>A file is larger than <c>--max-filesize</c>.</summary>
    public static LogSource TooLarge { get; } = Walking(2132);

    /// <summary>A rule skips an entry.</summary>
    public static LogSource Skipped { get; } = Walking(2145);

    /// <summary>A rule keeps an entry.</summary>
    public static LogSource Kept { get; } = Walking(2148);

    /// <summary>An entry that no rule skips is not a file to search.</summary>
    public static LogSource NotAFile { get; } = new(RipgrepLogLevel.Debug, "rg::haystack", "crates/core/haystack.rs", 70);

    /// <summary>What a NUL byte does in a file.</summary>
    public static LogSource BinaryDetection { get; } = new(RipgrepLogLevel.Trace, "rg::search", "crates/core/search.rs", 255);

    /// <summary>A NUL byte ended the search of a file whose lines are printed.</summary>
    public static LogSource BinaryInLines { get; } = new(RipgrepLogLevel.Debug, "grep_printer::standard", "crates/printer/src/standard.rs", 839);

    /// <summary>A NUL byte ended the search of a file that is counted or named.</summary>
    public static LogSource BinaryInSummary { get; } = new(RipgrepLogLevel.Debug, "grep_printer::summary", "crates/printer/src/summary.rs", 695);

    /// <summary>A NUL byte ended the search of a file under <c>--json</c>.</summary>
    public static LogSource BinaryInJson { get; } = new(RipgrepLogLevel.Debug, "grep_printer::json", "crates/printer/src/json.rs", 824);

    /// <summary>A decompression program cannot be used.</summary>
    /// <param name="line">The line of the source.</param>
    public static LogSource Decompression(int line) => new(RipgrepLogLevel.Debug, "grep_cli::decompress", DecompressFile, line);

    private static LogSource Resolving(RipgrepLogLevel level, int line) => new(level, "rg::flags::hiargs", "crates/core/flags/hiargs.rs", line);

    private static LogSource Walking(int line) => new(RipgrepLogLevel.Debug, "ignore::walk", "crates/ignore/src/walk.rs", line);
}
