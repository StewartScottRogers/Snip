namespace Snip.Miller.Dsl.Evaluator.Runtime;

/// <summary>The whole record (<c>$*</c>) or all out-of-stream variables (<c>@*</c>, <c>unset all</c>) as an assignment target.</summary>
/// <param name="mapOf">Gives the record or the out-of-stream variables; <see langword="null"/> when there is no record.</param>
internal sealed class DslWholeMapAssignable(Func<DslState, MillerMap?> mapOf) : IDslAssignable
{
    /// <inheritdoc/>
    public void Assign(DslState state, MillerValue value) =>
        DslIndexing.PutIndexedOnMap(DslMapEntryAssignable.RequireMap(mapOf(state)), [], value);

    /// <inheritdoc/>
    public void AssignIndexed(DslState state, MillerValue value, IReadOnlyList<MillerValue> indices) =>
        DslIndexing.PutIndexedOnMap(DslMapEntryAssignable.RequireMap(mapOf(state)), indices, value);

    /// <inheritdoc/>
    public void Unassign(DslState state)
    {
        MillerMap? map = mapOf(state);
        foreach (string name in map?.Names.ToList() ?? [])
        {
            map!.Remove(name);
        }
    }

    /// <inheritdoc/>
    public void UnassignIndexed(DslState state, IReadOnlyList<MillerValue> indices)
    {
        MillerMap? map = mapOf(state);
        if (map is not null)
        {
            DslIndexing.RemoveIndexedOnMap(map, indices);
        }
    }
}
