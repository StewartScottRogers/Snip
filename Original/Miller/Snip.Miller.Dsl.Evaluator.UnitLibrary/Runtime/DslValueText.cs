namespace Snip.Miller.Dsl.Evaluator.Runtime;

/// <summary>
/// The text mlr 6.24.0's <c>Mlrval.String()</c> gives a value: a scalar's output text, absent as
/// <c>(absent)</c>, and a map or an array as multi-line JSON (through the <c>json_stringify</c>
/// built-in, which writes Miller's JSON).
/// </summary>
/// <param name="functions">The registry that holds <c>json_stringify</c>.</param>
/// <param name="context">The context the built-in is called with.</param>
internal sealed class DslValueText(MillerFunctionRegistry functions, MillerFunctionContext context)
{
    private readonly MillerFunction jsonStringify = functions.Resolve("json_stringify", 2).Implementation!;

    /// <summary>Gives the text of <paramref name="value"/>.</summary>
    /// <param name="value">The value.</param>
    /// <returns>Its text.</returns>
    public string Of(MillerValue value) => value.Kind switch
    {
        MillerValueKind.Absent => "(absent)",
        MillerValueKind.Map or MillerValueKind.Array => this.jsonStringify(new MillerFunctionCall("json_stringify", [value, MillerValue.True], context)).OutputText,
        _ => value.OutputText,
    };

    /// <summary>Gives the text <c>print</c> writes for <paramref name="value"/>: as <see cref="Of"/>, but nothing for absent.</summary>
    /// <param name="value">The value.</param>
    /// <returns>Its text.</returns>
    public string ForPrint(MillerValue value) => value.Kind == MillerValueKind.Absent ? string.Empty : this.Of(value);
}
