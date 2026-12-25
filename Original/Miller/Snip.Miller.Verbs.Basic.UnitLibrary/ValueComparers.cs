using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Basic;

/// <summary>The value orders <c>sort</c> takes (Miller's <c>mlrval/mlrval_sort.go</c> and <c>mlrval_cmp.go</c>).</summary>
internal static class ValueComparers
{
    /// <summary>Lexical ascending: compares the values' texts.</summary>
    public static int LexicalAscending(MillerValue left, MillerValue right) => MillerTextEncoding.CompareBytes(MillerValueString.KeyOf(left), MillerValueString.KeyOf(right));

    /// <summary>Lexical descending.</summary>
    public static int LexicalDescending(MillerValue left, MillerValue right) => LexicalAscending(right, left);

    /// <summary>Case-folded ascending: compares the texts with strings lower-cased.</summary>
    public static int CaseFoldAscending(MillerValue left, MillerValue right) => MillerTextEncoding.CompareBytes(Folded(left), Folded(right));

    /// <summary>Case-folded descending.</summary>
    public static int CaseFoldDescending(MillerValue left, MillerValue right) => CaseFoldAscending(right, left);

    /// <summary>Numeric ascending: numbers by value, then booleans, then strings and empties by text, then the rest (Miller's collation).</summary>
    public static int NumericAscending(MillerValue left, MillerValue right)
    {
        int leftRank = Rank(left);
        int rightRank = Rank(right);
        if (leftRank != rightRank)
        {
            return leftRank < rightRank ? -1 : 1;
        }

        return leftRank switch
        {
            0 => CompareNumbers(left, right),
            1 => left.BooleanValue.CompareTo(right.BooleanValue),
            2 => Math.Sign(MillerTextEncoding.CompareBytes(left.OutputText, right.OutputText)),
            _ => 0,
        };
    }

    /// <summary>Numeric descending.</summary>
    public static int NumericDescending(MillerValue left, MillerValue right) => -NumericAscending(left, right);

    /// <summary>
    /// Miller's <c>NaturalAscendingComparator</c>, which (because it answers 1 when natsort says the
    /// left precedes) orders natural-descending; <c>sort -tr</c> uses it.
    /// </summary>
    public static int NaturalAscending(MillerValue left, MillerValue right)
    {
        string leftText = MillerValueString.KeyOf(left);
        string rightText = MillerValueString.KeyOf(right);
        if (leftText == rightText)
        {
            return 0;
        }

        if (leftText.Length == 0)
        {
            return 1;
        }

        if (rightText.Length == 0)
        {
            return -1;
        }

        return NaturalOrder.Precedes(leftText, rightText) ? 1 : -1;
    }

    /// <summary>Miller's <c>NaturalDescendingComparator</c>, which orders natural-ascending; <c>sort -t</c> uses it.</summary>
    public static int NaturalDescending(MillerValue left, MillerValue right) => NaturalAscending(right, left);

    private static string Folded(MillerValue value)
    {
        string text = MillerValueString.KeyOf(value);
        return value.Kind is MillerValueKind.String ? MillerTextEncoding.WithoutLoneBytes(text).ToLowerInvariant() : text;
    }

    private static int Rank(MillerValue value) => value.Kind switch
    {
        MillerValueKind.Int or MillerValueKind.Float => 0,
        MillerValueKind.Boolean => 1,
        MillerValueKind.Empty or MillerValueKind.String => 2,
        MillerValueKind.Array => 3,
        MillerValueKind.Map => 4,
        MillerValueKind.Error => 5,
        MillerValueKind.Null => 6,
        _ => 7,
    };

    private static int CompareNumbers(MillerValue left, MillerValue right)
    {
        if (left.Kind == MillerValueKind.Int && right.Kind == MillerValueKind.Int)
        {
            return left.IntValue.CompareTo(right.IntValue);
        }

        double leftNumber = AsDouble(left);
        double rightNumber = AsDouble(right);
        return leftNumber < rightNumber ? -1 : (leftNumber > rightNumber ? 1 : 0);
    }

    private static double AsDouble(MillerValue value) => value.Kind == MillerValueKind.Int ? value.IntValue : value.FloatValue;
}
