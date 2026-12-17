using static Snip.Miller.Options.MillerFlagBuilder;

namespace Snip.Miller.Options;

/// <summary>
/// Miller's format-conversion keystroke-savers: <c>--X2Y</c> for an input letter X and an
/// output letter Y (<c>--c2j</c>, <c>--t2p</c>, ...), plus <c>-p</c> and <c>-T</c>.
/// </summary>
internal static class MillerKeystrokeSaverFlags
{
    private static readonly string[] Pairs =
    [
        "c2t", "c2d", "c2n", "c2j", "c2l", "c2p", "c2m", "c2y", "c2b", "c2x", "c2u",
        "t2c", "t2d", "t2n", "t2j", "t2l", "t2p", "t2m", "t2y", "t2b", "t2x", "t2u",
        "d2c", "d2t", "d2n", "d2j", "d2l", "d2p", "d2m", "d2y", "d2b", "d2x", "d2u",
        "n2c", "n2t", "n2d", "n2j", "n2l", "n2p", "n2m", "n2y", "n2b", "n2x", "n2u",
        "j2c", "j2l", "j2t", "j2d", "j2n", "j2p", "j2m", "j2y", "j2b", "j2x", "j2u",
        "l2c", "l2t", "l2d", "l2j", "l2n", "l2p", "l2m", "l2y", "l2b", "l2x", "l2u",
        "p2c", "p2t", "p2d", "p2n", "p2j", "p2l", "p2x", "p2m", "p2y", "p2u",
        "m2c", "m2t", "m2d", "m2n", "m2j", "m2l", "m2x", "m2p", "m2y", "m2u",
        "y2c", "y2t", "y2j", "y2l", "y2d", "y2n", "y2x", "y2p", "y2m", "y2u",
        "x2c", "x2t", "x2d", "x2n", "x2j", "x2l", "x2p", "x2m", "x2y", "x2b", "x2u",
        "u2c", "u2t", "u2d", "u2n", "u2j", "u2l", "u2p", "u2y", "u2x", "u2m",
    ];

    private static readonly Dictionary<char, string> Formats = new()
    {
        ['c'] = "csv",
        ['t'] = "tsv",
        ['d'] = "dkvp",
        ['n'] = "nidx",
        ['j'] = "json",
        ['l'] = "json",
        ['p'] = "pprint",
        ['m'] = "markdown",
        ['y'] = "yaml",
        ['x'] = "xtab",
        ['u'] = "box",
    };

    private static readonly Dictionary<string, Action<MillerOptions>> UpstreamOutputs = new(StringComparer.Ordinal)
    {
        ["c2n"] = o => MillerFileFormatFlags.OutputWithOfs(o.Writer, "nidx", " "),
        ["d2n"] = o => MillerFileFormatFlags.OutputWithOfs(o.Writer, "nidx", " "),
        ["t2n"] = o =>
        {
            MillerFileFormatFlags.OutputWithOfs(o.Writer, "nidx", " ");
            o.Reader.CsvLazyQuotes = true;
        },
        ["d2t"] = o => MillerFileFormatFlags.OutputWithOfs(o.Writer, "tsv", "\t"),
        ["l2j"] = o => o.Writer.OutputFileFormat = "json",
        ["y2l"] = o => o.Writer.OutputFileFormat = "jsonl",
    };

    /// <summary>Gets the section's flags.</summary>
    public static IEnumerable<MillerFlag> Flags =>
    [
        Switch("-p", o =>
        {
            NidxWithSeparator(o, " ");
            o.Reader.AllowRepeatIfs = true;
            o.Reader.AllowRepeatIfsWasSpecified = true;
        }),
        Switch("-T", o => NidxWithSeparator(o, "\t")),
        .. Pairs.Select(Saver),
    ];

    private static MillerFlag Saver(string pair)
        => Switch("--" + pair, o =>
        {
            SetInput(o.Reader, pair[0]);
            if (UpstreamOutputs.TryGetValue(pair, out Action<MillerOptions>? output))
            {
                output(o);
            }
            else
            {
                SetOutput(o.Writer, pair[2]);
            }
        });

    private static void SetInput(MillerReaderOptions reader, char letter)
    {
        if (letter == 'p')
        {
            MillerFileFormatFlags.InputWithIfs(reader, "pprint", " ");
            return;
        }

        reader.InputFileFormat = Formats[letter];
    }

    private static void SetOutput(MillerWriterOptions writer, char letter)
    {
        switch (letter)
        {
            case 'j':
                MillerFileFormatFlags.Json(writer, "json", true);
                break;
            case 'l':
                MillerFileFormatFlags.Json(writer, "json", false);
                break;
            case 'y':
                MillerFileFormatFlags.Yaml(writer);
                break;
            case 'b':
                writer.OutputFileFormat = "pprint";
                writer.BarredPprintOutput = true;
                break;
            default:
                writer.OutputFileFormat = Formats[letter];
                break;
        }
    }

    private static void NidxWithSeparator(MillerOptions options, string separator)
    {
        MillerFileFormatFlags.InputWithIfs(options.Reader, "nidx", separator);
        MillerFileFormatFlags.OutputWithOfs(options.Writer, "nidx", separator);
    }
}
