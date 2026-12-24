namespace Snip.Miller.Options;

/// <summary>
/// Miller's input options (Go's <c>TReaderOptions</c>): the input format, its separators and
/// the per-format input switches. Separators are held as given on the command line, after
/// separator names such as <c>semicolon</c> are resolved; backslash sequences are not yet
/// interpreted.
/// </summary>
public sealed class MillerReaderOptions
{
    /// <summary>Gets or sets the input format name, such as <c>dkvp</c>, <c>csv</c> or <c>json</c>.</summary>
    public string InputFileFormat { get; set; } = "dkvp";

    /// <summary>Gets or sets the input field separator.</summary>
    public string Ifs { get; set; } = ",";

    /// <summary>Gets or sets the input pair separator.</summary>
    public string Ips { get; set; } = "=";

    /// <summary>Gets or sets the input record separator.</summary>
    public string Irs { get; set; } = "\n";

    /// <summary>Gets or sets a value indicating whether repeated field separators count as one.</summary>
    public bool AllowRepeatIfs { get; set; }

    /// <summary>Gets or sets the input field separator regular expression, or <see langword="null"/>.</summary>
    public string? IfsRegex { get; set; }

    /// <summary>Gets or sets the input pair separator regular expression, or <see langword="null"/>.</summary>
    public string? IpsRegex { get; set; }

    /// <summary>Gets or sets a value indicating whether duplicate field names get <c>_2</c>, <c>_3</c> suffixes.</summary>
    public bool DedupeFieldNames { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether a flag set the input field separator.</summary>
    public bool IfsWasSpecified { get; set; }

    /// <summary>Gets or sets a value indicating whether a flag set the input pair separator.</summary>
    public bool IpsWasSpecified { get; set; }

    /// <summary>Gets or sets a value indicating whether a flag set the input record separator.</summary>
    public bool IrsWasSpecified { get; set; }

    /// <summary>Gets or sets a value indicating whether a flag set <see cref="AllowRepeatIfs"/>.</summary>
    public bool AllowRepeatIfsWasSpecified { get; set; }

    /// <summary>Gets or sets a value indicating whether CSV and TSV input has no header line.</summary>
    public bool UseImplicitHeader { get; set; }

    /// <summary>Gets or sets a value indicating whether CSV data lines may differ in length from the header.</summary>
    public bool AllowRaggedCsvInput { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether CSV and TSV data lines that differ in length from the header are passed over when all their
    /// fields are empty. No flag sets it: the verb <c>skip-trivial-records</c> does.
    /// </summary>
    public bool SkipTrivialRecords { get; set; }

    /// <summary>Gets or sets a value indicating whether CSV quotes may appear in unquoted fields.</summary>
    public bool CsvLazyQuotes { get; set; }

    /// <summary>Gets or sets a value indicating whether leading spaces of CSV fields are trimmed.</summary>
    public bool CsvTrimLeadingSpace { get; set; }

    /// <summary>Gets or sets a value indicating whether PPRINT input is barred.</summary>
    public bool BarredPprintInput { get; set; }

    /// <summary>Gets or sets a value indicating whether recutils input collects repeated keys into arrays.</summary>
    public bool RecutilsArrays { get; set; }

    /// <summary>Gets or sets the fixed-width column specification, or <see langword="null"/>.</summary>
    public string? FixedWidthSpec { get; set; }

    /// <summary>Gets or sets how comment lines in the input are handled.</summary>
    public MillerCommentHandling CommentHandling { get; set; }

    /// <summary>Gets or sets the prefix that marks a comment line.</summary>
    public string CommentString { get; set; } = "";

    /// <summary>Gets or sets the field name of the <c>gen</c> pseudo-format.</summary>
    public string GeneratorFieldName { get; set; } = "i";

    /// <summary>Gets or sets the start value of the <c>gen</c> pseudo-format, as given.</summary>
    public string GeneratorStart { get; set; } = "1";

    /// <summary>Gets or sets the step of the <c>gen</c> pseudo-format, as given.</summary>
    public string GeneratorStep { get; set; } = "1";

    /// <summary>Gets or sets the stop value of the <c>gen</c> pseudo-format, as given.</summary>
    public string GeneratorStop { get; set; } = "100";

    /// <summary>Gets or sets the command each input file is piped through, or <see langword="null"/>.</summary>
    public string? Prepipe { get; set; }

    /// <summary>Gets or sets a value indicating whether the prepipe command takes the file name as an argument (<c>--prepipex</c>).</summary>
    public bool PrepipeIsRaw { get; set; }

    /// <summary>Gets or sets the decompression applied to input files.</summary>
    public MillerFileInputEncoding FileInputEncoding { get; set; }

    /// <summary>Gets or sets how many records are read per batch.</summary>
    public long RecordsPerBatch { get; set; } = 500;

    /// <summary>Gets or sets the flag that last set the input format, or the empty string.</summary>
    internal string InputFormatSetByFlag { get; set; } = "";

    /// <summary>Gets or sets the input format before the flag being parsed.</summary>
    internal string InputFormatBeforeThisFlag { get; set; } = "";
}
