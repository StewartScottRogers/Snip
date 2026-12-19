namespace Snip.Miller.Dsl.Evaluator;

/// <summary>
/// The separators the DSL's <c>IPS</c>, <c>IFS</c>, <c>IRS</c>, <c>OPS</c>, <c>OFS</c>, <c>ORS</c> and
/// <c>FLATSEP</c> give: the main flags' reader and writer separators. The defaults are DKVP's, as
/// <c>mlr -n</c> gives them.
/// </summary>
public sealed record DslSeparators
{
    /// <summary>Gets the input pair separator (<c>IPS</c>).</summary>
    public string InputPairSeparator { get; init; } = "=";

    /// <summary>Gets the input field separator (<c>IFS</c>).</summary>
    public string InputFieldSeparator { get; init; } = ",";

    /// <summary>Gets the input record separator (<c>IRS</c>).</summary>
    public string InputRecordSeparator { get; init; } = "\n";

    /// <summary>Gets the output pair separator (<c>OPS</c>).</summary>
    public string OutputPairSeparator { get; init; } = "=";

    /// <summary>Gets the output field separator (<c>OFS</c>).</summary>
    public string OutputFieldSeparator { get; init; } = ",";

    /// <summary>Gets the output record separator (<c>ORS</c>).</summary>
    public string OutputRecordSeparator { get; init; } = "\n";

    /// <summary>Gets the flatten separator (<c>FLATSEP</c>).</summary>
    public string FlattenSeparator { get; init; } = ".";
}
