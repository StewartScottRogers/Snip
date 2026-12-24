namespace Snip.Eza.Metadata.Reading;

/// <summary>
/// A path holds NUL, which no file name can. The system is never asked, so there is no error number: <see cref="Exception.Message"/>
/// is what eza 0.23.5 says of such a name, as measured on Windows and on Linux.
/// </summary>
/// <param name="windows">Whether the message is that of eza's Windows build.</param>
public sealed class NulInPathException(bool windows)
    : IOException(windows ? "strings passed to WinAPI cannot contain NULs" : "file name contained an unexpected NUL byte");
