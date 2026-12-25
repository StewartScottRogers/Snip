using Snip.ProgramStart;

namespace Snip.Fd.Exec;

/// <summary>Makes a <see cref="ProgramFileSystem"/> of a few files, for either system on any system.</summary>
internal static class ProgramFiles
{
    /// <summary>A Windows where snip runs from <c>C:\app</c> in <c>C:\here</c>.</summary>
    public static ProgramFileSystem OnWindows(string? searchPath, params string[] files) => new(
        true, name => name == "PATH" ? searchPath : null, () => @"C:\here", @"C:\app", @"C:\Windows", path => files.Contains(path) ? ProgramFileKind.Executable : ProgramFileKind.Missing);

    /// <summary>A Unix where snip runs from <c>/app</c> in <c>/here</c>; the files in <c>/text</c> may not be executed.</summary>
    public static ProgramFileSystem OnUnix(string? searchPath, params string[] files) => new(
        false,
        name => name == "PATH" ? searchPath : null,
        () => "/here",
        "/app",
        string.Empty,
        path => !files.Contains(path) ? ProgramFileKind.Missing : path.StartsWith("/text/", StringComparison.Ordinal) ? ProgramFileKind.NotExecutable : ProgramFileKind.Executable);
}
