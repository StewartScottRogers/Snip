using Snip.Ripgrep.Matcher;
using Snip.Ripgrep.Options.Flags;
using Snip.Ripgrep.Searcher.Search;
using Snip.Ripgrep.Selecting;

namespace Snip.Ripgrep.Searching;

/// <summary>How a search reads its files, resolved from the settings and from where it searches.</summary>
/// <param name="Searcher">The searcher's options, but for what a NUL byte does.</param>
/// <param name="Explicit">What a NUL byte does in a file the command line names, or in standard input.</param>
/// <param name="Walked">What it does in a file a walk found.</param>
/// <param name="UsesMemoryMap">Whether ripgrep would memory-map the files, and so look for a NUL byte only in their first 64 KiB and in the lines it reports.</param>
/// <param name="InvertsMatch">Whether lines that do not match are the ones searched for (<c>-v</c>).</param>
/// <param name="Replacement">What each match is printed as (<c>-r</c>); null to print it as it is.</param>
internal sealed record InputSettings(
    SearcherOptions Searcher, BinaryDetection Explicit, BinaryDetection Walked, bool UsesMemoryMap, bool InvertsMatch, ReplacementTemplate? Replacement)
{
    // ripgrep maps files unasked only when it searches at most this many paths and all of them are files.
    private const int MostMappedPaths = 10;

    /// <summary>What a NUL byte does in a file.</summary>
    /// <param name="haystack">The file.</param>
    public BinaryDetection DetectionFor(Haystack haystack) => haystack.IsExplicit ? Explicit : Walked;

    /// <summary>Resolves the settings.</summary>
    /// <param name="settings">The parsed settings.</param>
    /// <param name="encoding">The encoding files are read in.</param>
    /// <param name="paths">Where the run searches.</param>
    /// <param name="workingDirectory">The full path that relative paths start from.</param>
    public static InputSettings From(RipgrepSettings settings, SearchEncoding encoding, SearchPaths paths, string workingDirectory)
    {
        SearcherOptions searcher = new()
        {
            AfterContext = Clamp(OutputSettings.ContextAfter(settings)),
            BeforeContext = Clamp(OutputSettings.ContextBefore(settings)),
            Passthru = settings.Passthru,
            MaxCount = ClampLong(settings.MaxCount),
            StopOnNonmatch = settings.StopOnNonmatch,
            Encoding = encoding,
            MaxBytes = ClampLong(settings.MaxBytes),
            LineTerminator = TerminatorOf(settings),
        };
        bool isText = settings.Text || settings.NullData;
        BinaryDetection walked = settings.Binary ? BinaryDetection.Convert : BinaryDetection.Quit;
        return new InputSettings(
            searcher,
            isText ? BinaryDetection.None : BinaryDetection.Convert,
            isText ? BinaryDetection.None : walked,
            MapsFiles(settings.Mmap, encoding, paths, workingDirectory),
            settings.InvertMatch,
            settings.Replace is string template ? new ReplacementTemplate(template) : null);
    }

    /// <summary>What ends a line.</summary>
    /// <param name="settings">The parsed settings.</param>
    public static LineTerminator TerminatorOf(RipgrepSettings settings) => settings switch
    {
        { Crlf: true } => LineTerminator.CarriageReturnLineFeed,
        { NullData: true } => LineTerminator.Nul,
        _ => LineTerminator.LineFeed,
    };

    /// <summary>
    /// Whether the file starts with a byte-order mark that decides its encoding. ripgrep then decodes it, and does not
    /// treat it as mapped. The file is left at its start.
    /// </summary>
    /// <param name="file">The file, at its start.</param>
    public bool StartsWithByteOrderMark(FileStream file)
    {
        if (ReferenceEquals(Searcher.Encoding, SearchEncoding.None) || !file.CanSeek)
        {
            return false;
        }

        Span<byte> head = stackalloc byte[3];
        head = head[..file.ReadAtLeast(head, head.Length, throwOnEndOfStream: false)];
        file.Position = 0;
        return head.StartsWith("\uFEFF"u8) || head.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xFE]) || head.StartsWith((ReadOnlySpan<byte>)[0xFE, 0xFF]);
    }

    /// <summary>Reads the <c>-E</c> value.</summary>
    /// <param name="label">The value; null when it was not given.</param>
    /// <param name="flag">How the command line spelled <c>-E</c>.</param>
    /// <exception cref="RipgrepStoppedException">The label names no encoding.</exception>
    public static SearchEncoding ReadEncoding(string? label, string flag)
    {
        try
        {
            return label is null ? SearchEncoding.Auto : SearchEncoding.FromLabel(label);
        }
        catch (UnknownEncodingException unknown)
        {
            throw RipgrepStoppedException.FromRipgrep($"error parsing flag {flag}: {unknown.ErrorText}");
        }
    }

    // ripgrep never maps files on macOS, where doing so is slower, or those it decodes with -E.
    private static bool MapsFiles(bool? asked, SearchEncoding encoding, SearchPaths paths, string workingDirectory) =>
        !OperatingSystem.IsMacOS()
        && (ReferenceEquals(encoding, SearchEncoding.Auto) || ReferenceEquals(encoding, SearchEncoding.None))
        && (asked ?? MapsUnasked(paths, workingDirectory));

    private static bool MapsUnasked(SearchPaths paths, string workingDirectory) =>
        paths.Paths.Count <= MostMappedPaths && paths.Paths.All(path => File.Exists(Path.Combine(workingDirectory, path)));

    private static int Clamp(ulong value) => (int)Math.Min(value, int.MaxValue);

    private static long? ClampLong(ulong? value) => value is ulong given ? (long)Math.Min(given, long.MaxValue) : null;
}
