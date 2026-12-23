namespace Snip.Miller.Dsl.Functions.CollectionsFunctions;

/// <summary>What Miller 6.24.0's collections functions share: how they read keys, children and equality.</summary>
internal static class CollectionValues
{
    /// <summary>Tells whether <paramref name="value"/> is a map or an array.</summary>
    /// <param name="value">The value.</param>
    /// <returns><see langword="true"/> for a map or an array.</returns>
    public static bool IsCollection(MillerValue value) => value.Kind is MillerValueKind.Map or MillerValueKind.Array;

    /// <summary>Tells whether <paramref name="value"/> can name a map key: a (non-empty) string or an int.</summary>
    /// <param name="value">The value.</param>
    /// <returns><see langword="true"/> for a string or an int.</returns>
    public static bool IsKey(MillerValue value) => value.Kind is MillerValueKind.String or MillerValueKind.Int;

    /// <summary>Gets a map's field values or an array's elements, in order.</summary>
    /// <param name="collection">A map or an array.</param>
    /// <returns>The children.</returns>
    public static IEnumerable<MillerValue> Children(MillerValue collection) =>
        collection.Kind == MillerValueKind.Map ? collection.MapValue.Select(field => field.Value) : collection.ArrayValue;

    /// <summary>Gets a map's fields, or an array's elements keyed by their 1-up index.</summary>
    /// <param name="collection">A map or an array.</param>
    /// <returns>The keyed children, in order.</returns>
    public static IEnumerable<KeyValuePair<string, MillerValue>> Entries(MillerValue collection) =>
        collection.Kind == MillerValueKind.Map
            ? collection.MapValue
            : collection.ArrayValue.Select((element, index) => KeyValuePair.Create((index + 1).ToString(System.Globalization.CultureInfo.InvariantCulture), element));

    /// <summary>
    /// Tells whether two values are equal as Miller's <c>mlrval.Equals</c> has it: numbers by value (a NaN
    /// equals any number), strings and empties by text, booleans and bytes by value, and any two arrays, any two
    /// maps, two errors, two nulls or two absents equal; values of other kinds never.
    /// </summary>
    /// <param name="left">One value.</param>
    /// <param name="right">The other.</param>
    /// <returns><see langword="true"/> when Miller counts them equal.</returns>
    public static bool AreEqual(MillerValue left, MillerValue right)
    {
        if (left.IsNumeric && right.IsNumeric)
        {
            return NumbersEqual(left, right);
        }

        if (IsText(left) && IsText(right))
        {
            return string.Equals(left.OutputText, right.OutputText, StringComparison.Ordinal);
        }

        return SameKindAndEqual(left, right);
    }

    private static bool SameKindAndEqual(MillerValue left, MillerValue right) => left.Kind == right.Kind && left.Kind switch
    {
        MillerValueKind.Boolean => left.BooleanValue == right.BooleanValue,
        MillerValueKind.Bytes => left.BytesValue.Span.SequenceEqual(right.BytesValue.Span),
        _ => true,
    };

    private static bool IsText(MillerValue value) => value.Kind == MillerValueKind.String || value.Kind == MillerValueKind.Empty;

    private static bool NumbersEqual(MillerValue left, MillerValue right)
    {
        if (left.Kind == MillerValueKind.Int && right.Kind == MillerValueKind.Int)
        {
            return left.IntValue == right.IntValue;
        }

        double a = ToDouble(left);
        double b = ToDouble(right);
        return !(a < b) && !(a > b);
    }

    private static double ToDouble(MillerValue number) => number.Kind == MillerValueKind.Int ? number.IntValue : number.FloatValue;
}
