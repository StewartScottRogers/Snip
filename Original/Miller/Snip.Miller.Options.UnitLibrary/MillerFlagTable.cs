namespace Snip.Miller.Options;

/// <summary>
/// Every main flag Miller 6.24.0 takes, looked up by name or alias (Go's <c>FLAG_TABLE</c>).
/// Parsing a flag also records which flag last set the input and output formats, which
/// <c>--md-aligned</c> checks.
/// </summary>
internal static class MillerFlagTable
{
    /// <summary>Gets every flag, in upstream's section order.</summary>
    public static IReadOnlyList<MillerFlag> Flags { get; } =
    [
        .. MillerInputHandlingFlags.Flags,
        .. MillerFormatOnlyFlags.Flags,
        .. MillerFileFormatFlags.Flags,
        .. MillerKeystrokeSaverFlags.Flags,
        .. MillerLegacyFlags.Flags,
        .. MillerMiscFlags.Flags,
        .. MillerColorFlags.Flags,
        .. MillerSeparatorFlags.Flags,
    ];

    // Declared after Flags: static initializers run in textual order.
    private static readonly Dictionary<string, MillerFlag> FlagsByName = BuildFlagsByName();

    /// <summary>Parses the flag at <see cref="MillerFlagInput.Index"/>, or gives <see langword="null"/> when no flag has that name.</summary>
    public static MillerFlagResult? TryParse(MillerFlagInput input)
    {
        if (!FlagsByName.TryGetValue(input.Flag, out MillerFlag? flag))
        {
            return null;
        }

        MillerReaderOptions reader = input.Options.Reader;
        MillerWriterOptions writer = input.Options.Writer;
        string inputFormat = reader.InputFileFormat;
        string outputFormat = writer.OutputFileFormat;
        reader.InputFormatBeforeThisFlag = inputFormat;
        writer.OutputFormatBeforeThisFlag = outputFormat;
        reader.InputFileFormat = "";
        writer.OutputFileFormat = "";
        MillerFlagResult result = flag.Parse(input);
        reader.InputFormatSetByFlag = reader.InputFileFormat == "" ? reader.InputFormatSetByFlag : flag.Name;
        writer.OutputFormatSetByFlag = writer.OutputFileFormat == "" ? writer.OutputFormatSetByFlag : flag.Name;
        reader.InputFileFormat = reader.InputFileFormat == "" ? inputFormat : reader.InputFileFormat;
        writer.OutputFileFormat = writer.OutputFileFormat == "" ? outputFormat : writer.OutputFileFormat;
        return result;
    }

    private static Dictionary<string, MillerFlag> BuildFlagsByName()
    {
        Dictionary<string, MillerFlag> byName = new(StringComparer.Ordinal);
        foreach (MillerFlag flag in Flags)
        {
            foreach (string name in flag.AltNames.Prepend(flag.Name))
            {
                byName.TryAdd(name, flag);
            }
        }

        return byName;
    }
}
