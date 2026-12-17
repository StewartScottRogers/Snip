using static Snip.Miller.Options.MillerFlagBuilder;

namespace Snip.Miller.Options;

/// <summary>Miller's compressed-data and comments-in-data flags.</summary>
internal static class MillerInputHandlingFlags
{
    /// <summary>Gets the sections' flags.</summary>
    public static IEnumerable<MillerFlag> Flags =>
    [
        PrepipeWith("--prepipe", false),
        PrepipeWith("--prepipex", true),
        Prepipe("--prepipe-gunzip", "gunzip"),
        Prepipe("--prepipe-zcat", "zcat"),
        Prepipe("--prepipe-zstdcat", "zstdcat"),
        Prepipe("--prepipe-bz2", "bz2"),
        Encoding("--gzin", MillerFileInputEncoding.Gzip),
        Encoding("--zin", MillerFileInputEncoding.Zlib),
        Encoding("--bz2in", MillerFileInputEncoding.Bzip2),
        Encoding("--zstdin", MillerFileInputEncoding.Zstd),
        Comments("--skip-comments", MillerCommentHandling.SkipComments),
        CommentsWith("--skip-comments-with", MillerCommentHandling.SkipComments),
        Comments("--pass-comments", MillerCommentHandling.PassComments),
        CommentsWith("--pass-comments-with", MillerCommentHandling.PassComments),
    ];

    private static MillerFlag PrepipeWith(string name, bool isRaw)
        => Valued(name, (o, v) => SetPrepipe(o.Reader, v, isRaw));

    private static MillerFlag Prepipe(string name, string command)
        => Switch(name, o => SetPrepipe(o.Reader, command, false));

    private static MillerFlag Encoding(string name, MillerFileInputEncoding encoding)
        => Switch(name, o => o.Reader.FileInputEncoding = encoding);

    private static MillerFlag Comments(string name, MillerCommentHandling handling)
        => Switch(name, o => SetComments(o.Reader, "#", handling));

    private static MillerFlag CommentsWith(string name, MillerCommentHandling handling)
        => Valued(name, (o, v) => SetComments(o.Reader, v, handling));

    private static void SetPrepipe(MillerReaderOptions reader, string command, bool isRaw)
    {
        reader.Prepipe = command;
        reader.PrepipeIsRaw = isRaw;
    }

    private static void SetComments(MillerReaderOptions reader, string prefix, MillerCommentHandling handling)
    {
        reader.CommentString = prefix;
        reader.CommentHandling = handling;
    }
}
