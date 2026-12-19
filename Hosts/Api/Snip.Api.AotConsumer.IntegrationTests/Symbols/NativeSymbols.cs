namespace Snip.Api.AotConsumer.Symbols;

/// <summary>A section of a native binary, as far as "can a disassembler decode code here" needs it.</summary>
/// <param name="Size">The size of the section in bytes.</param>
/// <param name="Executable">Whether the section holds executable code.</param>
internal sealed record SectionInfo(ulong Size, bool Executable);

/// <summary>A function a symbol file describes.</summary>
/// <param name="Name">The symbol name.</param>
/// <param name="Size">The size of the function's code in bytes; zero when the format records none.</param>
/// <param name="InExecutableSection">Whether the function lies inside an executable section.</param>
internal sealed record NativeFunction(string Name, ulong Size, bool InExecutableSection);

/// <summary>One platform's way of tying a native binary to its symbol file, and of listing the functions the symbols describe.</summary>
internal interface INativeSymbolFormat
{
    /// <summary>Reads the identity the binary carries, or null when it carries none.</summary>
    /// <param name="binary">The binary's bytes.</param>
    /// <returns>The identity as text.</returns>
    string? ReadBinaryId(byte[] binary);

    /// <summary>Reads the identity the symbol file carries, or null when it carries none.</summary>
    /// <param name="symbols">The symbol file's bytes.</param>
    /// <returns>The identity as text.</returns>
    string? ReadSymbolId(byte[] symbols);

    /// <summary>Gets the file offset of the first byte of the identity inside the symbol file.</summary>
    /// <param name="symbols">The symbol file's bytes.</param>
    /// <returns>The offset.</returns>
    int SymbolIdOffset(byte[] symbols);

    /// <summary>Lists the functions the symbols describe.</summary>
    /// <param name="binary">The binary's bytes.</param>
    /// <param name="symbols">The symbol file's bytes.</param>
    /// <returns>The functions.</returns>
    IReadOnlyList<NativeFunction> ReadFunctions(byte[] binary, byte[] symbols);
}

/// <summary>Decides whether a symbol file belongs to a binary, by identity alone.</summary>
internal static class SymbolMatcher
{
    /// <summary>Compares the identity of a binary with that of a symbol file.</summary>
    /// <param name="format">The platform's format.</param>
    /// <param name="binary">The binary's bytes.</param>
    /// <param name="symbols">The symbol file's bytes.</param>
    /// <returns>True when both carry an identity and the two are equal.</returns>
    public static bool Matches(INativeSymbolFormat format, byte[] binary, byte[] symbols)
    {
        string? binaryId = format.ReadBinaryId(binary);
        string? symbolId = format.ReadSymbolId(symbols);
        return binaryId is not null && string.Equals(binaryId, symbolId, StringComparison.Ordinal);
    }

    /// <summary>Copies a symbol file and flips every bit of one byte of its identity.</summary>
    /// <param name="format">The platform's format.</param>
    /// <param name="symbols">The symbol file's bytes.</param>
    /// <returns>The altered copy.</returns>
    public static byte[] WithAlteredId(INativeSymbolFormat format, byte[] symbols)
    {
        byte[] copy = [.. symbols];
        copy[format.SymbolIdOffset(symbols)] ^= 0xFF;
        return copy;
    }

    /// <summary>Whether a function name is the consumer's entry point (the managed Main, or the native stub that calls it).</summary>
    /// <param name="name">The symbol name.</param>
    /// <returns>True for an entry point name.</returns>
    public static bool IsEntryPointName(string name) =>
        name.EndsWith("__managed__Main", StringComparison.Ordinal)
        || name.Contains("AotConsumer_Program___Main_", StringComparison.Ordinal)
        || name == "main"
        || name == "_main";
}
