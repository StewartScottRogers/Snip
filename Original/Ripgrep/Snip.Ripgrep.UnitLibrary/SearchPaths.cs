using System.Globalization;
using Snip.Ripgrep.Logging;
using Snip.Ripgrep.Options.Flags;
using Snip.Ripgrep.Searching;

namespace Snip.Ripgrep;

/// <summary>Where a run searches.</summary>
/// <param name="Paths">The paths as given; <c>-</c> is standard input.</param>
/// <param name="IsImplicit">Whether no path was given, so ripgrep chose the working directory or standard input.</param>
/// <param name="IsOneFile">Whether the only path is not a directory: ripgrep then uses one thread and prints no path.</param>
internal sealed record SearchPaths(IReadOnlyList<string> Paths, bool IsImplicit, bool IsOneFile)
{
    /// <summary>The path that stands for standard input.</summary>
    public const string StandardInputPath = "-";

    /// <summary>The path that stands for the working directory when none was given; it is not printed.</summary>
    public const string WorkingDirectoryPath = "./";

    /// <summary>Whether standard input is all that is searched.</summary>
    public bool IsOnlyStandardInput => Paths.All(path => path == StandardInputPath);

    /// <summary>Collects the paths, reading those of <c>--in</c> and <c>--in0</c>.</summary>
    /// <param name="settings">The parsed settings.</param>
    /// <param name="input">Standard input, which the patterns may have consumed.</param>
    /// <param name="inputIsReadable">Whether standard input is a file or pipe.</param>
    /// <param name="environment">The machine.</param>
    /// <param name="log">Where <c>--debug</c> tells what is searched; null without it.</param>
    /// <exception cref="RipgrepStoppedException">Two sources want standard input, or a list of paths cannot be read.</exception>
    public static SearchPaths Read(RipgrepSettings settings, StandardInput input, Func<bool> inputIsReadable, RipgrepEnvironment environment, RipgrepLog? log)
    {
        List<string> paths = ReadGiven(settings, input, environment);
        log?.Write(LogSource.PathCount, "number of paths given to search: " + paths.Count.ToString(CultureInfo.InvariantCulture));
        if (paths.Count > 0)
        {
            bool isOneFile = paths.Count == 1 && !IsDirectory(paths[0], environment);
            log?.Write(LogSource.IsOneFile, "is_one_file? " + Bool(isOneFile));
            return new SearchPaths(paths, IsImplicit: false, isOneFile);
        }

        return settings.PathSources.Count > 0
            ? throw RipgrepStoppedException.FromRipgrep("when --in or --in0 are used, ripgrep requires at least one path")
            : ChooseImplicit(settings, input, inputIsReadable, log);
    }

    private static List<string> ReadGiven(RipgrepSettings settings, StandardInput input, RipgrepEnvironment environment)
    {
        RefuseConsumedInput(settings, input);
        List<string> paths = [];
        foreach (RipgrepPathSource source in settings.PathSources)
        {
            Add(source, input, environment, paths);
        }

        return paths;
    }

    private static void RefuseConsumedInput(RipgrepSettings settings, StandardInput input)
    {
        if (input.IsConsumed && settings.PathSources.Any(source => source.Value == StandardInputPath))
        {
            throw RipgrepStoppedException.FromRipgrep("error: attempted to read patterns or input file paths from stdin while also searching stdin");
        }
    }

    private static bool IsDirectory(string path, RipgrepEnvironment environment) =>
        path != StandardInputPath && RipgrepPathFiles.IsDirectory(Path.Combine(environment.WorkingDirectory, path));

    private static SearchPaths ChooseImplicit(RipgrepSettings settings, StandardInput input, Func<bool> inputIsReadable, RipgrepLog? log)
    {
        bool readsInput = settings.RunMode == RipgrepRunMode.Search && !input.IsConsumed;

        // Asking can mean waiting for input, so it is asked only when the answer matters.
        bool isReadable = (readsInput || log is not null) && inputIsReadable();
        bool searchesInput = readsInput && isReadable;
        if (log is not null)
        {
            log.Write(
                LogSource.ImplicitPath,
                "using heuristics to determine whether to read from stdin or search ./ "
                + $"(is_readable_stdin={Bool(isReadable)}, stdin_consumed={Bool(input.IsConsumed)}, mode={Describe(settings)})");
            LogChoice(log, searchesInput);
        }

        return new SearchPaths([searchesInput ? StandardInputPath : WorkingDirectoryPath], IsImplicit: true, IsOneFile: searchesInput);
    }

    private static void LogChoice(RipgrepLog log, bool searchesInput)
    {
        if (searchesInput)
        {
            log.Write(LogSource.StandardInputChosen, "heuristic chose to search stdin");
        }
        else
        {
            log.Write(LogSource.WorkingDirectoryChosen, "heuristic chose to search " + WorkingDirectoryPath);
        }
    }

    private static string Describe(RipgrepSettings settings)
    {
        if (settings.RunMode != RipgrepRunMode.Search)
        {
            return "Files";
        }

        RipgrepSearchMode mode = OutputSettings.ResolveMode(settings);
        return $"Search({(mode == RipgrepSearchMode.Json ? "JSON" : mode.ToString())})";
    }

    private static string Bool(bool value) => value ? "true" : "false";

    private static void Add(RipgrepPathSource source, StandardInput input, RipgrepEnvironment environment, List<string> paths)
    {
        if (source.Kind == RipgrepPathSourceKind.Path)
        {
            AddPath(source.Value, input, "error: attempted to read from stdin: stdin has already been consumed", paths);
            return;
        }

        bool isLines = source.Kind == RipgrepPathSourceKind.InFile;
        string flag = isLines ? "--in" : "--in0";
        string text = ReadList(source.Value, flag, input, environment);
        foreach (string path in isLines ? Lines(text) : Records(text))
        {
            if (path.Contains('\0', StringComparison.Ordinal))
            {
                throw RipgrepStoppedException.FromRipgrep($"{source.Value}: file contains a NUL byte, did you intend to use --in0 instead of --in?");
            }

            AddPath(path, input, $"error: attempted to read `-` line in {flag} from stdin: stdin has already been consumed", paths);
        }
    }

    private static void AddPath(string path, StandardInput input, string consumedError, List<string> paths)
    {
        if (path == StandardInputPath)
        {
            input.IsConsumed = input.IsConsumed ? throw RipgrepStoppedException.FromRipgrep(consumedError) : true;
        }

        paths.Add(path);
    }

    private static string ReadList(string path, string flag, StandardInput input, RipgrepEnvironment environment)
    {
        if (path != StandardInputPath)
        {
            return InputFile.ReadPaths(path, environment);
        }

        return input.IsConsumed
            ? throw RipgrepStoppedException.FromRipgrep($"error: attempted to read {flag} from stdin: stdin has already been consumed")
            : input.ReadPaths(environment.IsWindows);
    }

    private static IEnumerable<string> Lines(string text) =>
        Split(text, '\n').Select(line => line.EndsWith('\r') ? line[..^1] : line);

    private static string[] Records(string text) => Split(text, '\0');

    // The end of the last record does not start another.
    private static string[] Split(string text, char end) => text.Length == 0 ? [] : (text.EndsWith(end) ? text[..^1] : text).Split(end);
}
