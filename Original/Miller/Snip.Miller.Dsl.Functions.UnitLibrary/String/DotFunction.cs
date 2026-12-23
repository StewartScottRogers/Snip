namespace Snip.Miller.Dsl.Functions.StringFunctions;

/// <summary>
/// Miller's <c>.</c> operator, as mlr 6.24.0 answers it: it joins the texts of two scalars. A map on the left gives
/// absent and an array on the left an error; a map or array on the right gives absent beside absent, empty or an
/// error, and an error otherwise. An error or a funct beside a scalar is an error. Bytes join only bytes, keep themselves
/// beside absent, empty or null, and are an error beside any other scalar. Otherwise absent and empty give way to the
/// other side.
/// </summary>
internal static class DotFunction
{
    /// <summary>Adds <c>.</c> to <paramref name="registry"/>.</summary>
    /// <param name="registry">The registry to add to.</param>
    public static void Register(MillerFunctionRegistry registry) =>
        registry.Register(".", call => Dot(call.Arguments[0], call.Arguments[1]));

    private static MillerValue Dot(MillerValue left, MillerValue right)
    {
        if (left.Kind == MillerValueKind.Map)
        {
            return MillerValue.Absent;
        }

        if (left.Kind == MillerValueKind.Array)
        {
            return MillerValue.Error;
        }

        if (MillerStringText.IsCollection(right))
        {
            return IsNothing(left) || left.Kind == MillerValueKind.Error ? MillerValue.Absent : MillerValue.Error;
        }

        return JoinScalars(left, right);
    }

    private static MillerValue JoinScalars(MillerValue left, MillerValue right)
    {
        if (IsErrorOrFunct(left) || IsErrorOrFunct(right))
        {
            return MillerValue.Error;
        }

        return left.Kind == MillerValueKind.Bytes || right.Kind == MillerValueKind.Bytes ? JoinBytes(left, right) : JoinTexts(left, right);
    }

    private static MillerValue JoinTexts(MillerValue left, MillerValue right)
    {
        if (IsNothing(right))
        {
            return KeepTextOf(left, right);
        }

        return IsNothing(left) ? KeepTextOf(right, left) : MillerValue.FromString(left.OutputText + right.OutputText);
    }

    /// <summary>Joins two scalars of which at least one is bytes.</summary>
    private static MillerValue JoinBytes(MillerValue left, MillerValue right)
    {
        if (GivesWayToBytes(right))
        {
            return left;
        }

        if (GivesWayToBytes(left))
        {
            return right;
        }

        return left.Kind == MillerValueKind.Bytes && right.Kind == MillerValueKind.Bytes
            ? MillerValue.FromBytes([.. left.BytesValue.Span, .. right.BytesValue.Span])
            : MillerValue.Error;
    }

    private static bool IsErrorOrFunct(MillerValue value) => value.Kind is MillerValueKind.Error or MillerValueKind.Function;

    private static bool IsNothing(MillerValue value) => value.Kind is MillerValueKind.Absent or MillerValueKind.Empty;

    private static bool GivesWayToBytes(MillerValue value) => IsNothing(value) || value.Kind == MillerValueKind.Null;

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
