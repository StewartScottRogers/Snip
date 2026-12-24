using Snip.Globset;

namespace Snip.Ripgrep.Searcher.Preprocessing;

/// <summary>
/// Ripgrep's <c>-z/--search-zip</c> table (<c>crates/cli/src/decompress.rs</c>): gzip, bzip2, xz, LZ4, LZMA, Brotli, Zstandard
/// and <c>compress</c> files, each decompressed by a program on <c>PATH</c>. A rule whose program cannot be resolved is left
/// out, and the error is kept only as a <c>--debug</c> message.
/// </summary>
internal sealed class DecompressionCommands
{
    // Where ripgrep's source prints the message.
    private const int NotFoundLine = 615;

    private static readonly (string Glob, byte[] Magic, string[] CommandLine)[] Table =
    [
        ("*.gz", [0x1F, 0x8B], ["gzip", "-d", "-c", "--"]),
        ("*.tgz", [0x1F, 0x8B], ["gzip", "-d", "-c", "--"]),
        ("*.bz2", "BZh"u8.ToArray(), ["bzip2", "-d", "-c", "--"]),
        ("*.tbz2", "BZh"u8.ToArray(), ["bzip2", "-d", "-c", "--"]),
        ("*.xz", [0xFD, (byte)'7', (byte)'z', (byte)'X', (byte)'Z', 0x00], ["xz", "-d", "-c", "--"]),
        ("*.txz", [0xFD, (byte)'7', (byte)'z', (byte)'X', (byte)'Z', 0x00], ["xz", "-d", "-c", "--"]),
        ("*.lz4", [0x04, 0x22, 0x4D, 0x18], ["lz4", "-d", "-c", "--"]),
        ("*.lzma", [], ["xz", "--format=lzma", "-d", "-c", "--"]),
        ("*.br", [], ["brotli", "-d", "-c", "--"]),
        ("*.zst", [0x28, 0xB5, 0x2F, 0xFD], ["zstd", "-q", "-d", "-c", "--"]),
        ("*.zstd", [0x28, 0xB5, 0x2F, 0xFD], ["zstd", "-q", "-d", "-c", "--"]),
        ("*.Z", [0x1F, 0x9D], ["uncompress", "-c", "--"]),
    ];

    private readonly List<DecompressionCommand> commands = [];

    /// <summary>Resolves every rule's program, leaving out the rules whose program cannot be found.</summary>
    /// <param name="resolver">Finds each program.</param>
    /// <param name="reportDebugMessage">Receives the error for each program not found.</param>
    public DecompressionCommands(ExecutableResolver resolver, Action<PreprocessingDebugMessage> reportDebugMessage)
    {
        foreach ((string glob, byte[] magic, string[] commandLine) in Table)
        {
            ExecutableResolution resolution = resolver.Resolve(commandLine[0]);
            if (resolution.Program is null)
            {
                reportDebugMessage(new PreprocessingDebugMessage(NotFoundLine, resolution.Error!));
                continue;
            }

            commands.Add(new DecompressionCommand(Glob.Parse(glob), magic, [resolution.Program, .. commandLine.Skip(1)]));
        }
    }

    /// <summary>Whether any rule left has a magic number, so a file no glob matches is worth sniffing.</summary>
    public bool HasMagic => commands.Exists(command => command.Magic.Length > 0);

    /// <summary>The rule for <paramref name="path"/>'s name: the last rule whose glob matches.</summary>
    /// <param name="path">The file.</param>
    /// <returns>The rule, or null when no glob matches.</returns>
    public DecompressionCommand? ForPath(string path) => commands.LastOrDefault(command => command.Glob.IsMatch(path));

    /// <summary>The rule for a file's first bytes: the first rule whose magic number the header starts with.</summary>
    /// <param name="header">Up to the file's first eight bytes.</param>
    /// <returns>The rule, or null when no magic number matches.</returns>
    public DecompressionCommand? ForHeader(byte[] header) => commands.Find(command => command.StartsWithMagic(header));
}
