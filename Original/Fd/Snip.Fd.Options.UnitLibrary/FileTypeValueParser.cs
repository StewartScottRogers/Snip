namespace Snip.Fd.Options;

/// <summary>Parses a <c>--type</c> value as clap does for fd: exact names and one-letter aliases, case-sensitive.</summary>
internal static class FileTypeValueParser
{
    /// <summary>fd's possible values line, as clap prints it under a <c>--type</c> error.</summary>
    public const string PossibleValuesLine =
        "  [possible values: file, directory, symlink, block-device, char-device, executable, empty, socket, pipe]";

    private static readonly Dictionary<string, FdFileType> Names = new(StringComparer.Ordinal)
    {
        ["file"] = FdFileType.File,
        ["f"] = FdFileType.File,
        ["directory"] = FdFileType.Directory,
        ["dir"] = FdFileType.Directory,
        ["d"] = FdFileType.Directory,
        ["symlink"] = FdFileType.Symlink,
        ["l"] = FdFileType.Symlink,
        ["block-device"] = FdFileType.BlockDevice,
        ["b"] = FdFileType.BlockDevice,
        ["char-device"] = FdFileType.CharDevice,
        ["c"] = FdFileType.CharDevice,
        ["executable"] = FdFileType.Executable,
        ["x"] = FdFileType.Executable,
        ["empty"] = FdFileType.Empty,
        ["e"] = FdFileType.Empty,
        ["socket"] = FdFileType.Socket,
        ["s"] = FdFileType.Socket,
        ["pipe"] = FdFileType.Pipe,
        ["p"] = FdFileType.Pipe,
    };

    /// <summary>Parses one value.</summary>
    /// <param name="value">The value given.</param>
    /// <returns>The type.</returns>
    /// <exception cref="FdCommandLineException">The value names no type: clap's invalid value error, exit 2.</exception>
    public static FdFileType Parse(string value) =>
        Names.TryGetValue(value, out FdFileType type)
            ? type
            : throw FdUsageErrors.Plain($"invalid value '{value}' for '--type <filetype>'\n{PossibleValuesLine}");
}
