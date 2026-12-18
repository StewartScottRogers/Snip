namespace Snip.Api.AotConsumer.Symbols;

/// <summary>Linux: the binary's <c>.note.gnu.build-id</c> against the one in the <c>.dbg</c> file, which keeps the section headers and <c>.symtab</c>.</summary>
internal sealed class ElfFormat : INativeSymbolFormat
{
    /// <inheritdoc />
    public string? ReadBinaryId(byte[] binary) => ReadId(ElfFile.Parse(binary));

    /// <inheritdoc />
    public string? ReadSymbolId(byte[] symbols) => ReadId(ElfFile.Parse(symbols));

    /// <inheritdoc />
    public int SymbolIdOffset(byte[] symbols) =>
        ElfFile.Parse(symbols).FindBuildId()?.Offset ?? throw new InvalidDataException("The symbol file has no build-id note.");

    /// <inheritdoc />
    public IReadOnlyList<NativeFunction> ReadFunctions(byte[] binary, byte[] symbols)
    {
        IReadOnlyList<NativeFunction> fromSymbols = ElfFile.Parse(symbols).ReadFunctions();
        return fromSymbols.Count > 0 ? fromSymbols : ElfFile.Parse(binary).ReadFunctions();
    }

    private static string? ReadId(ElfFile file) =>
        file.FindBuildId() is (int offset, int length) ? Convert.ToHexString(file.Data, offset, length) : null;
}
