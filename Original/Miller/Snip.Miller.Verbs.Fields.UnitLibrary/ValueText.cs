namespace Snip.Miller.Verbs.Fields;

/// <summary>Gives the text of any value as Go's <c>Mlrval.String</c> does: a map or an array is its JSON over several lines.</summary>
/// <param name="surroundings">Where the DSL's <c>json_stringify</c> comes from.</param>
internal sealed class ValueText(VerbSurroundings surroundings)
{
    private readonly VerbBuiltInFunction encodeJson = surroundings.FindFunction("json_stringify", 2);

    /// <summary>Gives the text of a value.</summary>
    /// <param name="value">The value.</param>
    /// <returns>Its text.</returns>
    public string Of(MillerValue value) =>
        value.Kind is MillerValueKind.Map or MillerValueKind.Array ? this.encodeJson(value, MillerValue.True).OutputText : value.OutputText;
}
