// Altered C# port of duff 0.5.2 src/duff.c usage, bugs and version
// (Copyright (c) 2005 Camilla Berglund, zlib/libpng licence); not the original software.
namespace Snip.Duff;

/// <summary>duff 0.5.2's fixed texts: <c>-h</c>, <c>-v</c> and the prefix of every warning and error.</summary>
internal static class DuffMessages
{
    /// <summary>duff.c <c>usage</c> followed by <c>bugs</c>, printed on stdout by <c>-h</c> and after a getopt error.</summary>
    public const string Usage =
        "Usage: duff [-0HLPaepqrtz] [-d function] [-f format] [-l size] [file ...]\n" +
        "       duff -h\n" +
        "       duff -v\n" +
        "Options:\n" +
        "  -0  read and write file names terminated by a null character\n" +
        "  -H  follow symbolic links to directories on the command line\n" +
        "  -L  follow all symbolic links to directories\n" +
        "  -P  do not follow any symbolic links (default)\n" +
        "  -a  include hidden files when searching recursively\n" +
        "  -d  the message digest function to use: sha1 sha256 sha384 sha512\n" +
        "  -e  excess mode; list all but one file from each cluster (no headers)\n" +
        "  -f  format for cluster headers\n" +
        "  -h  show this help\n" +
        "  -l  the minimum size that activates sampling\n" +
        "  -q  quiet; suppress warnings and error messages\n" +
        "  -p  physical mode; do not report multiple links as duplicates\n" +
        "  -r  search recursively through specified directories\n" +
        "  -t  thorough; force byte-by-byte comparison of files\n" +
        "  -v  show version information\n" +
        "  -z  do not report empty files\n" +
        "Report bugs to <elmindreda@elmindreda.org>\n";

    /// <summary>duff.c <c>version</c>, printed on stdout by <c>-v</c>.</summary>
    public const string Version =
        "duff 0.5.2\n" +
        "Copyright (c) 2005 Camilla Berglund <elmindreda@elmindreda.org>\n" +
        "duff contains shaX-asaddi\n" +
        "Copyright (c) 2001-2003 Allan Saddi <allan@saddi.com>\n";

    /// <summary>Writes one duff <c>warning</c> or <c>error</c> line: <c>duff: </c>, the message and a newline.</summary>
    /// <param name="error">Standard error.</param>
    /// <param name="message">The message.</param>
    public static void Warn(TextWriter error, string message) => error.Write($"duff: {message}\n");
}
