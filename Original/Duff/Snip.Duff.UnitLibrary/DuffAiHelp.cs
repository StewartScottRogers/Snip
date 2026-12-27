namespace Snip.Duff;

/// <summary>The <c>snip --ai-help</c> section for <c>snip duplicates</c>.</summary>
internal static class DuffAiHelp
{
    /// <summary>The Markdown text.</summary>
    public const string Text = """
        ## snip duplicates (duff 0.5.2)

        Usage: `snip duplicates [-0HLPaepqrtz] [-d function] [-f format] [-l size] [file ...]`,
        `snip duplicates -h`, `snip duplicates -v` - duff's own options, output and exit codes.
        Reports clusters of files with identical contents: a header line, then each file name.
        With no file operand, file names are read from stdin, one per line (null-terminated with
        `-0`). On Windows a line may end in CR LF, and a name must be exact: a dot or space at its
        end counts. Delete such a file by its full path after `\\?\`, or Windows deletes the file
        whose name lacks the dot or space. Options may be bundled (`-rz`) and take their
        argument attached or as the next word. At a terminal, control characters in names are
        shown as `\x1B`; a pipe or a file gets the names as they are. On Linux and macOS a name
        that is not UTF-8 is listed by its bytes, at the command line only: the .NET API and the MCP
        server leave such a file out with a warning, as Windows does with half a surrogate pair.
        A given name that holds U+FFFD is left out too: use `-r` on the folder above it.

        Options:
        - `-0`: read and write file names terminated by a null character.
        - `-H`: follow symbolic links named on the command line; `-L`: follow all symbolic links;
          `-P`: follow none (the default). A followed link to a directory is skipped.
        - `-a`: include hidden files (names starting with `.`) when searching recursively.
        - `-d function`: the digest, `sha1` (default), `sha256`, `sha384` or `sha512`.
        - `-e`: excess mode; list all but one file from each cluster, no headers.
        - `-f format`: the cluster header; `%n` files, `%i` cluster index, `%s` size in bytes,
          `%d` (or `%c`) digest, `%%` a percent sign. Empty for no header. Default
          `%n files in cluster %i (%s bytes, digest %d)`, or without the digest under `-t`.
        - `-h`: print usage and exit 0. `-v`: print the version and exit 0.
        - `-l size`: the minimum size that activates sampling; an invalid value is warned about and ignored.
        - `-p`: physical mode; do not report hard links to one file as duplicates.
        - `-q`: quiet; suppress warnings about skipped and unreadable files.
        - `-r`: search directories recursively; without it a directory is skipped with a warning.
        - `-t`: thorough; compare files byte by byte instead of by digest.
        - `-z`: do not report empty files.

        Exit codes: 0 on success, whether or not duplicates were found and even when files were
        skipped; 1 for an unknown option or a missing option argument (usage is printed), an
        unsupported `-d` digest, or `%d` in a `-t` header format.
        """;
}
