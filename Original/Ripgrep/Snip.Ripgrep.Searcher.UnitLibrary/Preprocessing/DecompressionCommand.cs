using Snip.Globset;

namespace Snip.Ripgrep.Searcher.Preprocessing;

/// <summary>One <c>-z</c> rule: the files it decompresses and the command that does it.</summary>
/// <param name="Glob">The file-name glob, such as <c>*.gz</c>.</param>
/// <param name="Magic">The bytes a file of this kind starts with; empty when the format has no reliable magic number.</param>
/// <param name="CommandLine">The program and its arguments; the file's path follows them.</param>
internal sealed record DecompressionCommand(Glob Glob, byte[] Magic, IReadOnlyList<string> CommandLine)
{
    /// <summary>The command that decompresses <paramref name="path"/>.</summary>
    /// <param name="path">The file.</param>
    /// <returns>The command; the file is an argument, not standard input.</returns>
    public ChildProcessCommand For(string path) => new(CommandLine[0], [.. CommandLine.Skip(1), path], null);

    /// <summary>Whether <paramref name="header"/> starts with this format's magic number.</summary>
    /// <param name="header">The file's first bytes.</param>
    /// <returns>True when the format has a magic number and the header starts with it.</returns>
    public bool StartsWithMagic(ReadOnlySpan<byte> header) => Magic.Length > 0 && header.StartsWith(Magic);
}
