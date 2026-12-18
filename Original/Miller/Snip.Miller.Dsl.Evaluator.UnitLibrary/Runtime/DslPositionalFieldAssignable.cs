namespace Snip.Miller.Dsl.Evaluator.Runtime;

/// <summary>
/// A record field by position as an assignment target: <c>$[[n]]</c> renames the field at position
/// <c>n</c>, <c>$[[[n]]]</c> replaces its value (Go's <c>PositionalFieldNameLvalueNode</c> and
/// <c>PositionalFieldValueLvalueNode</c>). A position out of range changes nothing.
/// </summary>
/// <param name="position">Gives the 1-up position, negative from the end.</param>
/// <param name="byValue">Whether this is <c>$[[[n]]]</c> (the value) rather than <c>$[[n]]</c> (the name).</param>
internal sealed class DslPositionalFieldAssignable(DslEvaluable position, bool byValue) : IDslAssignable
{
    private string Brackets => byValue ? "$[[[...]]]" : "$[[...]]";

    /// <inheritdoc/>
    public void Assign(DslState state, MillerValue value)
    {
        MillerMap record = DslMapEntryAssignable.RequireMap(state.Record);
        MillerValue index = position(state);
        if (index.Kind != MillerValueKind.Int)
        {
            throw new DslRuntimeException($"positional index for {this.Brackets} assignment must be integer; got {index.TypeName}");
        }

        string? name = DslCollectionAccess.NameAt(record, index.IntValue);
        if (name is null)
        {
            return;
        }

        if (byValue)
        {
            record.Put(name, value.DeepCopy());
            return;
        }

        RenameAt(record, name, value);
    }

    /// <inheritdoc/>
    public void AssignIndexed(DslState state, MillerValue value, IReadOnlyList<MillerValue> indices)
    {
        if (!byValue)
        {
            throw new DslRuntimeException("$[[...]] = ... expressions are not indexable");
        }

        MillerMap record = DslMapEntryAssignable.RequireMap(state.Record);
        DslIndexing.PutIndexedOnMap(record, [position(state), .. indices], value);
    }

    /// <inheritdoc/>
    public void Unassign(DslState state)
    {
        MillerValue index = position(state);
        MillerMap? record = state.Record;
        string? name = record is not null && index.Kind == MillerValueKind.Int ? DslCollectionAccess.NameAt(record, index.IntValue) : null;
        if (name is not null)
        {
            record!.Remove(name);
        }
    }

    /// <inheritdoc/>
    public void UnassignIndexed(DslState state, IReadOnlyList<MillerValue> indices)
    {
        MillerValue index = position(state);
        if (state.Record is not null)
        {
            DslIndexing.RemoveIndexedOnMap(state.Record, [index, .. indices]);
        }
    }

    private static void RenameAt(MillerMap record, string oldName, MillerValue newNameValue)
    {
        if (newNameValue.Kind is not (MillerValueKind.String or MillerValueKind.Int))
        {
            return;
        }

        string newName = newNameValue.OutputText;
        if (newName == oldName)
        {
            return;
        }

        record.Remove(newName);
        record.Rename(oldName, newName);
    }
}
