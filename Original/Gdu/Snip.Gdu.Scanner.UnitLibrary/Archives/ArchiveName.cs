namespace Snip.Gdu.Scanner.Archives;

/// <summary>Tells which files gdu browses as archives, by the end of their names in any letter case (gdu's <c>isZipFile</c> and <c>isTarFile</c>).</summary>
internal static class ArchiveName
{
    private static readonly (string Suffix, ArchiveKind Kind)[] Suffixes =
    [
        (".zip", ArchiveKind.Zip),
        (".jar", ArchiveKind.Zip),
        (".tar", ArchiveKind.Tar),
        (".tar.gz", ArchiveKind.GzipTar),
        (".tgz", ArchiveKind.GzipTar),
        (".tar.bz2", ArchiveKind.NotYetReadableTar),
        (".tbz2", ArchiveKind.NotYetReadableTar),
        (".tar.xz", ArchiveKind.NotYetReadableTar),
        (".txz", ArchiveKind.NotYetReadableTar),
    ];

    /// <summary>Gets the kind of archive a file name stands for.</summary>
    /// <param name="fileName">The file's name.</param>
    public static ArchiveKind KindOf(string fileName) =>
        Array.Find(Suffixes, suffix => fileName.EndsWith(suffix.Suffix, StringComparison.OrdinalIgnoreCase)).Kind;
}
