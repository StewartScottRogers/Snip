using Snip.Miller.Records;

namespace Snip.Miller;

/// <summary>
/// Tells a name or command line that .NET cannot pass to the system as it is: off Windows, one that holds a byte that is not UTF-8, which .NET
/// writes as U+FFFD and so as the name of another file. Snip refuses it (ADR-0481). Such a byte comes from what a run reads: a <c>--files</c>
/// list, an <c>-s</c> argument file, a <c>.mlrrc</c>, a program file or a record's value.
/// </summary>
internal static class NonUtf8Text
{
    /// <summary>Why a name is refused, after <c>open x: </c>.</summary>
    public const string NameReason = "the name is not UTF-8, and snip data would reach another file by it";

    /// <summary>Why a command is refused.</summary>
    public const string CommandReason = "the command is not UTF-8, and snip data would run another one";

    /// <summary>Tells whether a text is one .NET would change.</summary>
    /// <param name="windows">Whether this is Windows, where nothing is refused.</param>
    /// <param name="text">The name or command line, as <see cref="MillerTextEncoding"/> read it.</param>
    /// <returns>Whether it is.</returns>
    public static bool IsRefused(bool windows, string? text) => !windows && text is not null && MillerTextEncoding.IndexOfLoneByte(text) >= 0;
}
