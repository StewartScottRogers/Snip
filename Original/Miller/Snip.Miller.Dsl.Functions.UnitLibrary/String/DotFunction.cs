namespace Snip.Miller.Dsl.Functions.StringFunctions;

/// <summary>
/// Miller's <c>.</c> operator, ported from <c>dot_dispositions</c> in <c>pkg/bifs/strings.go</c>: it joins the
/// texts of two scalars. Absent and empty give way to the other side; a map, an array or an error on either
/// side is an error, except that a map or array beside absent, empty or an error gives absent.
/// </summary>
internal static class DotFunction
{
    /// <summary>Adds <c>.</c> to <paramref name="registry"/>.</summary>
    /// <param name="registry">The registry to add to.</param>
    public static void Register(MillerFunctionRegistry registry) =>
        registry.Register(".", call => Dot(call.Arguments[0], call.Arguments[1]));

    private static MillerValue Dot(MillerValue left, MillerValue right)
    {
        if (IsCollectionBesideNothing(left, right) || IsCollectionBesideNothing(right, left))
        {
            return MillerValue.Absent;
        }

        if (IsUnjoinable(left) || IsUnjoinable(right))
        {
            return MillerValue.Error;
        }

        return JoinScalars(left, right);
    }

    private static MillerValue JoinScalars(MillerValue left, MillerValue right)
    {
        if (IsNothing(right))
        {
            return KeepTextOf(left, right);
        }

        return IsNothing(left) ? KeepTextOf(right, left) : MillerValue.FromString(left.OutputText + right.OutputText);
    }

    private static bool IsCollectionBesideNothing(MillerValue collection, MillerValue other) =>
        MillerStringText.IsCollection(collection) && (IsNothing(other) || other.Kind == MillerValueKind.Error);

    private static bool IsUnjoinable(MillerValue value) =>
        value.Kind is MillerValueKind.Error or MillerValueKind.Map or MillerValueKind.Array;

    private static bool IsNothing(MillerValue value) => value.Kind is MillerValueKind.Absent or MillerValueKind.Empty;

    /// <summary>
    /// The value beside absent or empty: a number or boolean becomes its text, a string stays itself, and two
    /// of absent and empty give empty unless both are absent.
    /// </summary>
    private static MillerValue KeepTextOf(MillerValue kept, MillerValue nothing)
    {
        if (IsNothing(kept))
        {
            return kept.Kind == MillerValueKind.Absent && nothing.Kind == MillerValueKind.Absent ? MillerValue.Absent : MillerValue.Empty;
        }

        return kept.Kind == MillerValueKind.String ? kept : MillerValue.FromString(kept.OutputText);
    }
}
