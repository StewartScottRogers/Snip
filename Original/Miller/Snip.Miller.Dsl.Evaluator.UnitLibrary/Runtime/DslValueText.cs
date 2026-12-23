namespace Snip.Miller.Dsl.Evaluator.Runtime;

/// <summary>
/// The text mlr 6.24.0's <c>Mlrval.String()</c> gives a value: a scalar's output text, absent as
/// <c>(absent)</c>, and a map or an array as multi-line JSON (through the <c>json_stringify</c>
/// built-in, which writes Miller's JSON). JSON has no text for a funct or an absent, so mlr stops at the
/// first one a map or an array holds.
/// </summary>
/// <param name="functions">The registry that holds <c>json_stringify</c>.</param>
/// <param name="context">The context the built-in is called with.</param>
internal sealed class DslValueText(MillerFunctionRegistry functions, MillerFunctionContext context)
{
    private readonly MillerFunction jsonStringify = functions.Resolve("json_stringify", 2).Implementation!;

    /// <summary>Gives the text of <paramref name="value"/>.</summary>
    /// <param name="value">The value.</param>
    /// <returns>Its text.</returns>
    /// <exception cref="MillerDslException">The value is a map or an array that holds a funct or an absent.</exception>
    public string Of(MillerValue value) => value.Kind switch
    {
        MillerValueKind.Absent => "(absent)",
        MillerValueKind.Map or MillerValueKind.Array => this.OfCollection(value),
        _ => value.OutputText,
    };

    /// <summary>Gives the text <c>print</c> writes for <paramref name="value"/>: as <see cref="Of"/>, but nothing for absent.</summary>
    /// <param name="value">The value.</param>
    /// <returns>Its text.</returns>
    public string ForPrint(MillerValue value) => value.Kind == MillerValueKind.Absent ? string.Empty : this.Of(value);

    /// <summary>
    /// Looks at every value a map or an array holds, in the order JSON writes them; those part-way through are on the
    /// heap, not the call stack, so it may nest to any depth.
    /// </summary>
    private static void StopAtFirstValueWithoutJson(MillerValue collection)
    {
        Stack<IEnumerator<MillerValue>> open = new([ItemsOf(collection).GetEnumerator()]);
        while (open.TryPeek(out IEnumerator<MillerValue>? innermost))
        {
            if (!innermost.MoveNext())
            {
                open.Pop().Dispose();
                continue;
            }

            StopAtScalarWithoutJson(innermost.Current);
            if (innermost.Current.Kind is MillerValueKind.Map or MillerValueKind.Array)
            {
                open.Push(ItemsOf(innermost.Current).GetEnumerator());
            }
        }
    }

    private static IEnumerable<MillerValue> ItemsOf(MillerValue collection) =>
        collection.Kind == MillerValueKind.Map ? collection.MapValue.Select(entry => entry.Value) : collection.ArrayValue;

    private static void StopAtScalarWithoutJson(MillerValue value)
    {
        switch (value.Kind)
        {
            case MillerValueKind.Function:
                throw MillerDslException.ForMessage("internal coding error detected");
            case MillerValueKind.Absent:
                throw MillerDslException.ForMessage("internal coding error: absent-values should not have been assigned");
        }
    }

    private string OfCollection(MillerValue collection)
    {
        StopAtFirstValueWithoutJson(collection);
        return this.jsonStringify(new MillerFunctionCall("json_stringify", [collection, MillerValue.True], context)).OutputText;
    }
}
