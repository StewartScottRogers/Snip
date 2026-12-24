namespace Snip.Miller.Dsl.Evaluator.Runtime;

/// <summary>
/// One entry of the record (<c>$x</c>, <c>${x y}</c>, <c>$[expr]</c>) or of the out-of-stream
/// variables (<c>@x</c>, <c>@[expr]</c>) as an assignment target, as Go's
/// <c>DirectFieldValueLvalueNode</c> and its kin.
/// </summary>
/// <param name="mapOf">Gives the record or the out-of-stream variables; <see langword="null"/> when there is no record.</param>
/// <param name="name">Gives the entry's name: a string, or an int that stands for its text; <c>unset</c> takes the text of any value.</param>
internal sealed class DslMapEntryAssignable(Func<DslState, MillerMap?> mapOf, DslEvaluable name) : IDslAssignable
{
    /// <inheritdoc/>
    public void Assign(DslState state, MillerValue value) =>
        DslIndexing.PutCopyWithIndex(RequireMap(mapOf(state)), name(state), value);

    /// <inheritdoc/>
    public void AssignIndexed(DslState state, MillerValue value, IReadOnlyList<MillerValue> indices) =>
        DslIndexing.PutIndexedOnMap(RequireMap(mapOf(state)), [name(state), .. indices], value);

    /// <inheritdoc/>
    public void Unassign(DslState state)
    {
        MillerMap? map = mapOf(state);
        map?.Remove(state.Text.Of(name(state)));
    }

    /// <inheritdoc/>
    public void UnassignIndexed(DslState state, IReadOnlyList<MillerValue> indices)
    {
        MillerMap? map = mapOf(state);
        if (map is not null)
        {
            DslIndexing.RemoveIndexedOnMap(map, [name(state), .. indices]);
        }
    }

    /// <summary>Gives the map assigned into, or stops when there is no current record.</summary>
    /// <param name="map">The record or the out-of-stream variables.</param>
    /// <returns>The map.</returns>
    /// <exception cref="DslRuntimeException">There is no current record.</exception>
    internal static MillerMap RequireMap(MillerMap? map) =>
        map ?? throw new DslRuntimeException("there is no current record to assign to");
}
