namespace Snip.Api.AotConsumer.Symbols;

/// <summary>Which format and which file hold the native symbols of the published consumer on the host OS.</summary>
internal static class HostSymbols
{
    /// <summary>Gets the format of the host OS.</summary>
    public static INativeSymbolFormat Format =>
        OperatingSystem.IsWindows() ? new PdbFormat() : OperatingSystem.IsMacOS() ? new MachOFormat() : new ElfFormat();

    /// <summary>Gets the path of the symbol file beside the published binary, or null when none is there.</summary>
    /// <param name="consumer">The published consumer.</param>
    /// <returns>The path of the .pdb, the .dbg, or the DWARF file inside the .dSYM bundle.</returns>
    public static string? SymbolFilePath(PublishedConsumer consumer)
    {
        string directory = consumer.PublishDirectory;
        string[] candidates = OperatingSystem.IsWindows()
            ? [Path.Combine(directory, "AotConsumer.pdb")]
            : OperatingSystem.IsMacOS()
                ? [Path.Combine(directory, "AotConsumer.dSYM", "Contents", "Resources", "DWARF", "AotConsumer")]
                : [Path.Combine(directory, "AotConsumer.dbg"), Path.Combine(directory, "AotConsumer.debug")];
        return candidates.FirstOrDefault(File.Exists);
    }
}
