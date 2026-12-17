namespace Snip.Miller.Dsl.Functions.HigherOrderFunctions;

/// <summary>
/// Miller's <c>sort</c> (<c>SortHOF</c> in <c>pkg/dsl/cst/hofs.go</c>): sorts a copy of an array or a map
/// by a flag string or by a comparator function literal, through Go's <c>sort.Slice</c>.
/// </summary>
internal static class SortFunction
{
    // Each table is indexed by SortOrder: numerical, lexical, case-folded, natural. Miller's natural
    // order folds case for a map's keys and values but not for an array's elements.
    private static readonly Func<MillerValue, MillerValue, bool>[] ArrayElementOrders = [CollatedLess, LexicalLess, CaseFoldLess, NaturalLess];
    private static readonly Func<MillerValue, MillerValue, bool>[] MapValueOrders = [CollatedLess, LexicalLess, CaseFoldLess, FoldedNaturalLess];
    private static readonly Func<string, string, bool>[] MapKeyOrders = [NumericalKeyLess, LexicalKeyLess, CaseFoldKeyLess, NaturalKeyLess];

    /// <summary>
    /// <c>sort(collection)</c>, <c>sort(collection, flags)</c> or <c>sort(collection, comparator)</c>; a
    /// non-collection gives <c>(error)</c>, and a second argument that is neither a string nor a function
    /// stops Miller.
    /// </summary>
    /// <param name="call">The call.</param>
    /// <returns>The sorted copy.</returns>
    public static MillerValue Sort(MillerFunctionCall call)
    {
        MillerValue input = call.Arguments[0];
        if (call.Arguments.Count == 1)
        {
            return SortByFlags(input, SortFlags.Decode(string.Empty));
        }

        if (call.TryGetCallback(1, out MillerFunctionCallback? comparator))
        {
            return SortByComparator(input, comparator);
        }

        MillerValue flags = call.Arguments[1];
        return flags.Kind is MillerValueKind.String or MillerValueKind.Empty
            ? SortByFlags(input, SortFlags.Decode(flags.OutputText))
            : throw new HigherOrderFunctionException($"mlr: sort: second argument must be a string or function; got {HigherOrderArguments.TypeName(flags)}.");
    }

    private static MillerValue SortByFlags(MillerValue input, SortFlags flags) => input.Kind switch
    {
        MillerValueKind.Array => SortArray(input.ArrayValue, Oriented(ValueLess(flags.Order, foldNaturalCase: false), flags.Reverse)),
        MillerValueKind.Map => SortMap(input.MapValue, Oriented(EntryLess(flags), flags.Reverse)),
        _ => MillerValue.Error,
    };

    private static MillerValue SortByComparator(MillerValue input, MillerFunctionCallback comparator) => input.Kind switch
    {
        MillerValueKind.Array => SortArray(input.ArrayValue, (left, right) => ComparatorNumber(comparator([left, right])) < 0),
        MillerValueKind.Map => SortMap(
            input.MapValue,
            (left, right) => ComparatorNumber(comparator([MillerValue.FromString(left.Key), left.Value, MillerValue.FromString(right.Key), right.Value])) < 0),
        _ => MillerValue.Error,
    };

    private static MillerValue SortArray(IReadOnlyList<MillerValue> elements, Func<MillerValue, MillerValue, bool> less)
    {
        MillerValue[] sorted = [.. elements.Select(element => element.DeepCopy())];
        GoSliceSorter<MillerValue>.Sort(sorted, less);
        return MillerValue.FromArray(sorted);
    }

    private static MillerValue SortMap(MillerMap map, Func<KeyValuePair<string, MillerValue>, KeyValuePair<string, MillerValue>, bool> less)
    {
        KeyValuePair<string, MillerValue>[] entries = [.. map];
        GoSliceSorter<KeyValuePair<string, MillerValue>>.Sort(entries, less);
        MillerMap sorted = new();
        foreach (KeyValuePair<string, MillerValue> entry in entries)
        {
            sorted.Put(entry.Key, entry.Value.DeepCopy());
        }

        return MillerValue.FromMap(sorted);
    }

    private static double ComparatorNumber(MillerValue returned) => returned.Kind switch
    {
        MillerValueKind.Int => returned.IntValue,
        MillerValueKind.Float => returned.FloatValue,
        _ => throw HigherOrderFunctionException.ComparatorReturnedNonNumber(MillerValueText.Describe(returned)),
    };

    private static Func<TItem, TItem, bool> Oriented<TItem>(Func<TItem, TItem, bool> less, bool reverse) =>
        reverse ? (left, right) => less(right, left) : less;

    private static Func<MillerValue, MillerValue, bool> ValueLess(SortOrder order, bool foldNaturalCase) =>
        foldNaturalCase ? MapValueOrders[(int)order] : ArrayElementOrders[(int)order];

    private static Func<KeyValuePair<string, MillerValue>, KeyValuePair<string, MillerValue>, bool> EntryLess(SortFlags flags)
    {
        if (flags.ByMapValue)
        {
            Func<MillerValue, MillerValue, bool> valueLess = ValueLess(flags.Order, foldNaturalCase: true);
            return (left, right) => valueLess(left.Value, right.Value);
        }

        Func<string, string, bool> keyLess = KeyLess(flags.Order);
        return (left, right) => keyLess(left.Key, right.Key);
    }

    private static Func<string, string, bool> KeyLess(SortOrder order) => MapKeyOrders[(int)order];

    private static bool CollatedLess(MillerValue left, MillerValue right) => MillerCollation.Compare(left, right) < 0;

    private static bool LexicalLess(MillerValue left, MillerValue right) =>
        string.CompareOrdinal(MillerValueText.Describe(left), MillerValueText.Describe(right)) < 0;

    private static bool CaseFoldLess(MillerValue left, MillerValue right) => string.CompareOrdinal(Folded(left), Folded(right)) < 0;

    private static bool NaturalLess(MillerValue left, MillerValue right) =>
        NaturalStringOrder.Precedes(MillerValueText.Describe(left), MillerValueText.Describe(right));

    private static bool FoldedNaturalLess(MillerValue left, MillerValue right) => NaturalStringOrder.Precedes(Folded(left), Folded(right));

    private static bool LexicalKeyLess(string left, string right) => string.CompareOrdinal(left, right) < 0;

    private static bool CaseFoldKeyLess(string left, string right) =>
        string.CompareOrdinal(left.ToLowerInvariant(), right.ToLowerInvariant()) < 0;

    private static bool NaturalKeyLess(string left, string right) =>
        NaturalStringOrder.Precedes(left.ToLowerInvariant(), right.ToLowerInvariant());

    private static bool NumericalKeyLess(string left, string right) =>
        GoFloatParser.TryParse(left, out double leftNumber) && GoFloatParser.TryParse(right, out double rightNumber)
            ? leftNumber < rightNumber
            : string.CompareOrdinal(left, right) < 0;

    private static string Folded(MillerValue value) => MillerValueText.Describe(value).ToLowerInvariant();
}
