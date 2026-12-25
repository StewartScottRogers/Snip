using Snip.Miller.Dsl.Functions;
using Snip.Miller.Records;

namespace Snip.Miller;

/// <summary>
/// Writes a map or array field as mlr 6.24.0 does in a format that has no nesting (CSV, DKVP, XTAB and the rest): as its
/// multi-line JSON text (the DSL's <c>json_stringify</c> with multi-line output). Auto-flatten leaves no such field;
/// <c>--no-auto-flatten</c>, <c>tee</c> and <c>emitf</c> do.
/// </summary>
/// <param name="functions">The built-in functions, for <c>json_stringify</c>.</param>
/// <param name="context">The functions' seams.</param>
internal sealed class MillerCollectionText(MillerFunctionRegistry functions, MillerFunctionContext context)
{
    private readonly MillerFunction jsonStringify = functions.Resolve("json_stringify", 2).Implementation!;

    /// <summary>Gives the record with every map or array field as its JSON text, or the record itself when it has none.</summary>
    /// <param name="record">The record.</param>
    /// <returns>The record to write.</returns>
    /// <exception cref="MillerAbsentTextException">A map or array field holds an absent.</exception>
    public MillerMap Render(MillerMap record)
    {
        if (!record.Any(field => IsCollection(field.Value)))
        {
            return record;
        }

        MillerMap rendered = new();
        foreach (KeyValuePair<string, MillerValue> field in record)
        {
            rendered.Put(field.Key, IsCollection(field.Value) ? this.Encode(field.Value) : field.Value);
        }

        return rendered;
    }

    private static bool IsCollection(MillerValue value) => value.Kind is MillerValueKind.Map or MillerValueKind.Array;

    private MillerValue Encode(MillerValue value) => MillerAbsentValues.IsIn(value)
        ? throw new MillerAbsentTextException()
        : MillerValue.FromString(this.jsonStringify(new MillerFunctionCall("json_stringify", [value, MillerValue.True], context)).OutputText);
}
