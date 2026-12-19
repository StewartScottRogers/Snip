namespace Snip.Api.AotConsumer.Symbols;

/// <summary>macOS: the binary's <c>LC_UUID</c> against the one in the dSYM's DWARF file (<c>Contents/Resources/DWARF/&lt;name&gt;</c>).</summary>
internal sealed class MachOFormat : INativeSymbolFormat
{
    /// <inheritdoc />
    public string? ReadBinaryId(byte[] binary) => ReadId(MachOFile.Parse(binary));

    /// <inheritdoc />
    public string? ReadSymbolId(byte[] symbols) => ReadId(MachOFile.Parse(symbols));

    /// <inheritdoc />
    public int SymbolIdOffset(byte[] symbols) =>
        MachOFile.Parse(symbols).FindUuidOffset() ?? throw new InvalidDataException("The symbol file has no LC_UUID command.");

    /// <inheritdoc />
    public IReadOnlyList<NativeFunction> ReadFunctions(byte[] binary, byte[] symbols)
    {
        IReadOnlyList<NativeFunction> fromSymbols = MachOFile.Parse(symbols).ReadFunctions();
        return fromSymbols.Count > 0 ? fromSymbols : MachOFile.Parse(binary).ReadFunctions();
    }

    private static string? ReadId(MachOFile file) =>
        file.FindUuidOffset() is int offset ? Convert.ToHexString(file.Data, offset, 16) : null;
}
