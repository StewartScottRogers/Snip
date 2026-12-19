namespace Snip.Miller.Verbs.Reshape;

/// <summary><c>nest</c>'s flags as parsed, and the checks mlr 6.24.0 makes on them once they are all read.</summary>
internal sealed class NestSettings
{
    /// <summary>Gets or sets the field name (<c>-f</c>) or the field-name regex (<c>-r</c>).</summary>
    public string FieldName { get; set; } = string.Empty;

    /// <summary>Gets a value indicating whether <see cref="FieldName"/> is a regex (<c>-r</c>).</summary>
    public bool IsRegex { get; private set; }

    /// <summary>Gets or sets the output field name of <c>--implode --values --across-fields -r</c> (<c>-o</c>), empty when not given.</summary>
    public string OutputName { get; set; } = string.Empty;

    /// <summary>Gets or sets the nested field separator as given (<c>--nested-fs</c>).</summary>
    public string NestedFieldSeparator { get; set; } = ";";

    /// <summary>Gets or sets the nested pair separator as given (<c>--nested-ps</c>).</summary>
    public string NestedPairSeparator { get; set; } = ":";

    /// <summary>Gets the separator of the last <c>--evar</c>, empty when not given.</summary>
    public string ExplodeValuesAcrossRecords { get; private set; } = string.Empty;

    /// <summary>Gets the separator of the last <c>--ivar</c>, empty when not given.</summary>
    public string ImplodeValuesAcrossRecords { get; private set; } = string.Empty;

    /// <summary>Gets a value indicating whether the verb explodes (<c>--explode</c>) rather than implodes.</summary>
    public bool IsExplode { get; private set; } = true;

    /// <summary>Gets a value indicating whether the verb works on pairs (<c>--pairs</c>) rather than values.</summary>
    public bool IsPairs { get; private set; } = true;

    /// <summary>Gets a value indicating whether the verb works across fields (<c>--across-fields</c>) rather than records.</summary>
    public bool IsAcrossFields { get; private set; } = true;

    private bool ExplodeGiven { get; set; }

    private bool PairsGiven { get; set; }

    private bool AcrossFieldsGiven { get; set; }

    /// <summary>Takes <c>-r</c>.</summary>
    /// <param name="pattern">The regex.</param>
    public void UseRegex(string pattern)
    {
        this.IsRegex = true;
        this.FieldName = pattern;
    }

    /// <summary>Takes <c>--explode</c> or <c>--implode</c>.</summary>
    /// <param name="explode">Whether it was <c>--explode</c>.</param>
    /// <returns><see langword="null"/>: the flag cannot fail.</returns>
    public string? Explode(bool explode)
    {
        this.IsExplode = explode;
        this.ExplodeGiven = true;
        return null;
    }

    /// <summary>Takes <c>--pairs</c> or <c>--values</c>.</summary>
    /// <param name="pairs">Whether it was <c>--pairs</c>.</param>
    /// <returns><see langword="null"/>: the flag cannot fail.</returns>
    public string? Pairs(bool pairs)
    {
        this.IsPairs = pairs;
        this.PairsGiven = true;
        return null;
    }

    /// <summary>Takes <c>--across-fields</c> or <c>--across-records</c>.</summary>
    /// <param name="acrossFields">Whether it was <c>--across-fields</c>.</param>
    /// <returns><see langword="null"/>: the flag cannot fail.</returns>
    public string? AcrossFields(bool acrossFields)
    {
        this.IsAcrossFields = acrossFields;
        this.AcrossFieldsGiven = true;
        return null;
    }

    /// <summary>Takes <c>--evar</c> or <c>--ivar</c>: explode or implode, values, across records, and the separator kept for <see cref="ApplyShorthands"/>.</summary>
    /// <param name="separator">The nested field separator.</param>
    /// <param name="explode">Whether it was <c>--evar</c>.</param>
    public void TakeValuesAcrossRecords(string separator, bool explode)
    {
        if (explode)
        {
            this.ExplodeValuesAcrossRecords = separator;
        }
        else
        {
            this.ImplodeValuesAcrossRecords = separator;
        }

        this.Explode(explode);
        this.Pairs(false);
        this.AcrossFields(false);
    }

    /// <summary>
    /// Applies <c>--evar</c> and <c>--ivar</c> after every flag is read, as mlr does: each sets explode or
    /// implode, values, across records and the nested field separator, <c>--ivar</c> last.
    /// </summary>
    public void ApplyShorthands()
    {
        this.ApplyShorthand(this.ExplodeValuesAcrossRecords, explode: true);
        this.ApplyShorthand(this.ImplodeValuesAcrossRecords, explode: false);
    }

    /// <summary>Checks the flags together, in mlr's order.</summary>
    /// <returns><see langword="null"/>, or what mlr writes to stderr (the usage first for the first five checks) without its final newline.</returns>
    public string? Validate()
    {
        string? usageError = this.FirstUsageError();
        return usageError is not null ? NestVerb.Usage + "mlr nest: " + usageError : this.ValidateRegexAndOutput();
    }

    private string? FirstUsageError()
    {
        (bool Failed, string Message)[] checks =
        [
            (this.FieldName.Length == 0, "-f or -r is required"),
            (!this.ExplodeGiven, "--explode or --implode is required"),
            (!this.PairsGiven, "--values or --pairs is required"),
            (!this.AcrossFieldsGiven, "--across-records or --across-fields is required"),
            (this.IsPairs && !this.IsExplode, "--implode with --pairs doesn't make sense"),
        ];
        return checks.FirstOrDefault(check => check.Failed).Message;
    }

    private string? ValidateRegexAndOutput()
    {
        if (this.ImplodesRegexAcrossRecords())
        {
            return "mlr nest: -r with --implode requires --across-fields";
        }

        return this.HasMisplacedOutputName() ? "mlr nest: -o requires --implode --values --across-fields -r" : null;
    }

    private bool ImplodesRegexAcrossRecords() => this.IsRegex && !this.IsExplode && !this.IsAcrossFields;

    private bool HasMisplacedOutputName() => this.OutputName.Length != 0 && (this.IsExplode || !this.IsRegex);

    private void ApplyShorthand(string separator, bool explode)
    {
        if (separator.Length == 0)
        {
            return;
        }

        this.IsExplode = explode;
        this.IsPairs = false;
        this.IsAcrossFields = false;
        this.NestedFieldSeparator = separator;
    }
}
