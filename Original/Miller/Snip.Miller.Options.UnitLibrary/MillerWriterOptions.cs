namespace Snip.Miller.Options;

/// <summary>
/// Miller's output options (Go's <c>TWriterOptions</c>): the output format, its separators and
/// the per-format output switches. Separators are held as given on the command line, after
/// separator names are resolved; backslash sequences are not yet interpreted.
/// </summary>
public sealed class MillerWriterOptions
{
    /// <summary>Gets or sets the output format name, such as <c>dkvp</c>, <c>csv</c> or <c>json</c>.</summary>
    public string OutputFileFormat { get; set; } = "dkvp";

    /// <summary>Gets or sets the output record separator.</summary>
    public string Ors { get; set; } = "\n";

    /// <summary>Gets or sets the output field separator.</summary>
    public string Ofs { get; set; } = ",";

    /// <summary>Gets or sets the output pair separator.</summary>
    public string Ops { get; set; } = "=";

    /// <summary>Gets or sets the separator auto-flatten joins nested keys with.</summary>
    public string FlattenSeparator { get; set; } = ".";

    /// <summary>Gets or sets a value indicating whether output is flushed after every record.</summary>
    public bool FlushOnEveryRecord { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether a flag set <see cref="FlushOnEveryRecord"/>.</summary>
    public bool FlushOnEveryRecordWasSpecified { get; set; }

    /// <summary>Gets or sets a value indicating whether a flag set the output field separator.</summary>
    public bool OfsWasSpecified { get; set; }

    /// <summary>Gets or sets a value indicating whether a flag set the output pair separator.</summary>
    public bool OpsWasSpecified { get; set; }

    /// <summary>Gets or sets a value indicating whether a flag set the output record separator.</summary>
    public bool OrsWasSpecified { get; set; }

    /// <summary>Gets or sets a value indicating whether CSV, TSV and PPRINT output omits the header line.</summary>
    public bool HeaderlessOutput { get; set; }

    /// <summary>Gets or sets a value indicating whether PPRINT output is barred.</summary>
    public bool BarredPprintOutput { get; set; }

    /// <summary>Gets or sets a value indicating whether barred PPRINT output draws with Unicode box characters.</summary>
    public bool BarredUseUnicode { get; set; }

    /// <summary>Gets or sets a value indicating whether PPRINT output is right-aligned.</summary>
    public bool RightAlignedPprintOutput { get; set; }

    /// <summary>Gets or sets a value indicating whether XTAB values are right-aligned.</summary>
    public bool RightAlignedXtabOutput { get; set; }

    /// <summary>Gets or sets a value indicating whether Markdown output is column-aligned.</summary>
    public bool MarkdownAlignedOutput { get; set; }

    /// <summary>Gets or sets a value indicating whether numeric PPRINT columns are right-aligned.</summary>
    public bool RightAlignNumericOutput { get; set; }

    /// <summary>Gets or sets a value indicating whether JSON output is wrapped in an outer list.</summary>
    public bool WrapJsonOutputInOuterList { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether JSON output puts one field per line.</summary>
    public bool JsonOutputMultiline { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether every JSON value is written quoted.</summary>
    public bool JvQuoteAll { get; set; }

    /// <summary>Gets or sets a value indicating whether YAML output is wrapped in an outer list.</summary>
    public bool WrapYamlOutputInOuterList { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether every CSV field is written quoted.</summary>
    public bool CsvQuoteAll { get; set; }

    /// <summary>Gets or sets a value indicating whether non-JSON input is unflattened for JSON output.</summary>
    public bool AutoUnflatten { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether nested values are flattened for non-JSON output.</summary>
    public bool AutoFlatten { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether CSV and TSV output keeps a new header for each schema change.</summary>
    public bool NoAutoUnsparsify { get; set; }

    /// <summary>Gets or sets the floating-point output format, or the empty string for the default.</summary>
    public string FloatOutputFormat { get; set; } = "";

    /// <summary>Gets or sets a value indicating whether a data error stops processing (<c>-x</c>).</summary>
    public bool FailOnDataError { get; set; }

    /// <summary>Gets or sets the flag that last set the output format, or the empty string.</summary>
    internal string OutputFormatSetByFlag { get; set; } = "";

    /// <summary>Gets or sets the output format before the flag being parsed.</summary>
    internal string OutputFormatBeforeThisFlag { get; set; } = "";
}
