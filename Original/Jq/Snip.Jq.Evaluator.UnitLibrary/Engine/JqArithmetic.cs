using System.Text;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Engine;

/// <summary>
/// jq's arithmetic operators on values, with jq-1.8.2's results and error messages. Each operator is a table from the
/// kinds of its operands to the operation; kinds the table lacks raise jq's type error.
/// </summary>
internal static class JqArithmetic
{
    private static readonly Dictionary<(JqValueKind, JqValueKind), Func<JqValue, JqValue, CancellationToken, JqValue>> Additions = new()
    {
        [(JqValueKind.Number, JqValueKind.Number)] = (left, right, _) => new JqNumber(Number(left) + Number(right)),
        [(JqValueKind.String, JqValueKind.String)] = (left, right, _) => new JqString(Text(left) + Text(right)),
        [(JqValueKind.Array, JqValueKind.Array)] = (left, right, _) => new JqArray(Elements(left).Concat(Elements(right))),
        [(JqValueKind.Object, JqValueKind.Object)] = (left, right, _) => new JqObject(Members((JqObject)left).Concat(Members((JqObject)right))),
    };

    private static readonly Dictionary<(JqValueKind, JqValueKind), Func<JqValue, JqValue, CancellationToken, JqValue>> Subtractions = new()
    {
        [(JqValueKind.Number, JqValueKind.Number)] = (left, right, _) => new JqNumber(Number(left) - Number(right)),
        [(JqValueKind.Array, JqValueKind.Array)] = (left, right, cancellation) => new JqArray(Elements(left).Where(element => !IsElement(element, Elements(right), cancellation))),
    };

    private static readonly Dictionary<(JqValueKind, JqValueKind), Func<JqValue, JqValue, CancellationToken, JqValue>> Multiplications = new()
    {
        [(JqValueKind.Number, JqValueKind.Number)] = (left, right, _) => new JqNumber(Number(left) * Number(right)),
        [(JqValueKind.String, JqValueKind.Number)] = (left, right, cancellation) => Repeat(Text(left), Number(right), cancellation),
        [(JqValueKind.Number, JqValueKind.String)] = (left, right, cancellation) => Repeat(Text(right), Number(left), cancellation),
        [(JqValueKind.Object, JqValueKind.Object)] = (left, right, cancellation) => DeepMerge((JqObject)left, (JqObject)right, cancellation),
    };

    private static readonly Dictionary<(JqValueKind, JqValueKind), Func<JqValue, JqValue, CancellationToken, JqValue>> Divisions = new()
    {
        [(JqValueKind.Number, JqValueKind.Number)] = DivideNumbers,
        [(JqValueKind.String, JqValueKind.String)] = (left, right, cancellation) => new JqArray(JqTextSearch.Split(Text(left), Text(right), cancellation).Select(piece => (JqValue)new JqString(piece))),
    };

    private static readonly Dictionary<(JqValueKind, JqValueKind), Func<JqValue, JqValue, CancellationToken, JqValue>> Remainders = new()
    {
        [(JqValueKind.Number, JqValueKind.Number)] = Remainder,
    };

    /// <summary>Adds: numbers, strings, arrays, objects (right wins), and <c>null</c> as the identity.</summary>
    public static JqValue Add(JqValue left, JqValue right, CancellationToken cancellation)
    {
        if (left.Kind == JqValueKind.Null)
        {
            return right;
        }

        return right.Kind == JqValueKind.Null ? left : Apply(Additions, left, right, "added", cancellation);
    }

    /// <summary>Subtracts: numbers, and arrays less every element equal to one on the right.</summary>
    public static JqValue Subtract(JqValue left, JqValue right, CancellationToken cancellation) => Apply(Subtractions, left, right, "subtracted", cancellation);

    /// <summary>Multiplies: numbers, a string repeated a number of times, and objects merged recursively.</summary>
    public static JqValue Multiply(JqValue left, JqValue right, CancellationToken cancellation) => Apply(Multiplications, left, right, "multiplied", cancellation);

    /// <summary>Divides: numbers, and a string split on a separator.</summary>
    public static JqValue Divide(JqValue left, JqValue right, CancellationToken cancellation) => Apply(Divisions, left, right, "divided", cancellation);

    /// <summary>Takes the remainder of numbers truncated to integers, by the divisor's magnitude.</summary>
    public static JqValue Modulo(JqValue left, JqValue right, CancellationToken cancellation) => Apply(Remainders, left, right, "divided (remainder)", cancellation);

    /// <summary>
    /// Negates a number. One that still has its literal keeps the literal's digits (<c>-1.10</c>), and a zero literal
    /// negates to an unsigned zero (<c>-0</c> is <c>0</c>); a computed zero negates to <c>-0</c>.
    /// </summary>
    public static JqValue Negate(JqValue value) => value is JqNumber number
        ? NegateNumber(number)
        : throw new JqError($"{JqValueText.Describe(value)} cannot be negated");

    private static JqNumber NegateNumber(JqNumber number)
    {
        if (number.Literal is null)
        {
            return new JqNumber(-number.Value);
        }

        string magnitude = number.Literal.TrimStart('-');
        bool losesSign = number.Literal.StartsWith('-') || IsZeroLiteral(magnitude);
        JqNumber.TryParseLiteral(Encoding.ASCII.GetBytes(losesSign ? magnitude : "-" + magnitude), out JqNumber? negated);
        return negated!;
    }

    // Read from the digits, because a literal such as 1E-1000 is not zero although its double is.
    private static bool IsZeroLiteral(string magnitude) => magnitude.Split('E')[0].All(character => character is '0' or '.');

    private static JqValue Apply(Dictionary<(JqValueKind, JqValueKind), Func<JqValue, JqValue, CancellationToken, JqValue>> operations, JqValue left, JqValue right, string verb, CancellationToken cancellation)
    {
        return operations.TryGetValue((left.Kind, right.Kind), out Func<JqValue, JqValue, CancellationToken, JqValue>? operation)
            ? operation(left, right, cancellation)
            : throw Cannot(left, right, verb);
    }

    private static JqError Cannot(JqValue left, JqValue right, string verb)
    {
        return new JqError($"{JqValueText.Describe(left)} and {JqValueText.Describe(right)} cannot be {verb}");
    }

    private static double Number(JqValue value) => ((JqNumber)value).Value;

    private static string Text(JqValue value) => ((JqString)value).Value;

    private static IReadOnlyList<JqValue> Elements(JqValue value) => ((JqArray)value).Elements;

    private static JqValue DivideNumbers(JqValue left, JqValue right, CancellationToken cancellation)
    {
        return Number(right) == 0
            ? throw Cannot(left, right, "divided because the divisor is zero")
            : new JqNumber(Number(left) / Number(right));
    }

    private static JqValue Remainder(JqValue left, JqValue right, CancellationToken cancellation)
    {
        long divisor = Math.Abs((long)Number(right));
        return divisor == 0
            ? throw Cannot(left, right, "divided (remainder) because the divisor is zero")
            : new JqNumber((long)Number(left) % divisor);
    }

    private static IEnumerable<KeyValuePair<string, JqValue>> Members(JqObject value)
    {
        return value.Keys.Select(key => new KeyValuePair<string, JqValue>(key, Member(value, key)));
    }

    private static JqValue Member(JqObject value, string key)
    {
        value.TryGetValue(key, out JqValue? member);
        return member!;
    }

    private static JqValue Repeat(string text, double count, CancellationToken cancellation)
    {
        if (count < 0 || double.IsNaN(count))
        {
            return JqValue.Null;
        }

        return new JqString(string.Concat(Enumerable.Repeat(text, (int)Math.Min(count, int.MaxValue)).Select(copy =>
        {
            cancellation.ThrowIfCancellationRequested();
            return copy;
        })));
    }

    private static bool IsElement(JqValue wanted, IReadOnlyList<JqValue> elements, CancellationToken cancellation)
    {
        cancellation.ThrowIfCancellationRequested();
        return elements.Any(element => JqValueEquality.AreEqual(wanted, element, cancellation));
    }

    // Both objects merged, the right one winning, and where both hold an object under a key, those merged in the same
    // way. The merges in progress are kept on a heap stack.
    private static JqObject DeepMerge(JqObject left, JqObject right, CancellationToken cancellation)
    {
        Stack<Merge> open = new([new Merge(left, right, string.Empty)]);
        while (true)
        {
            cancellation.ThrowIfCancellationRequested();
            Merge merge = open.Peek();
            if (merge.Next < merge.Right.Count)
            {
                MergeNextMember(merge, open);
                continue;
            }

            JqObject merged = new(Members(merge.Left).Concat(merge.Members));
            open.Pop();
            if (open.Count == 0)
            {
                return merged;
            }

            open.Peek().Members.Add(new KeyValuePair<string, JqValue>(merge.Key, merged));
        }
    }

    private static void MergeNextMember(Merge merge, Stack<Merge> open)
    {
        string key = merge.Right.Keys[merge.Next++];
        JqValue value = Member(merge.Right, key);
        if (merge.Left.TryGetValue(key, out JqValue? existing) && existing is JqObject a && value is JqObject b)
        {
            JqDepthLimit.Check(open.Count, "Object merge too deep");
            open.Push(new Merge(a, b, key));
        }
        else
        {
            merge.Members.Add(new KeyValuePair<string, JqValue>(key, value));
        }
    }

    // One object merge in progress: the key it goes under in the merge around it, and the right members done so far.
    private sealed class Merge(JqObject left, JqObject right, string key)
    {
        public JqObject Left { get; } = left;

        public JqObject Right { get; } = right;

        public string Key { get; } = key;

        public int Next { get; set; }

        public List<KeyValuePair<string, JqValue>> Members { get; } = [];
    }
}
