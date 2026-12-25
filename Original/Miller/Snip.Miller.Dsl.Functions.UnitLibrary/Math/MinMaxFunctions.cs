using Snip.Miller.Dsl.Functions.ArithmeticFunctions;

namespace Snip.Miller.Dsl.Functions.MathFunctions;

/// <summary>
/// Miller's variadic <c>min</c> and <c>max</c>, ported from <c>pkg/bifs/arithmetic.go</c>: each argument
/// that is an array gives its own min or max, each map the min or max of its values, and the results
/// fold through <see cref="MathDispositions.Min"/> or <see cref="MathDispositions.Max"/>.
/// </summary>
internal static class MinMaxFunctions
{
    private static readonly Extremum Minimum = new("min", MathDispositions.Min, Minimal);

    private static readonly Extremum Maximum = new("max", MathDispositions.Max, Maximal);

    /// <summary>Adds <c>min</c> and <c>max</c> to <paramref name="registry"/>.</summary>
    /// <param name="registry">The registry to add to.</param>
    public static void Register(MillerFunctionRegistry registry)
    {
        registry.Register("min", call => Minimum.OfAll(call.Arguments));
        registry.Register("max", call => Maximum.OfAll(call.Arguments));
    }

    /// <summary>Miller's <c>min_b_bb</c>, <c>min_s_ss</c> and the numeric <c>min_*</c>.</summary>
    private static MillerValue Minimal(MillerValue left, MillerValue right) => left.Kind switch
    {
        MillerValueKind.Boolean => left.BooleanValue ? right : left,
        MillerValueKind.String => MillerTextEncoding.CompareBytes(left.OutputText, right.OutputText) < 0 ? left : right,
        _ => MinimalNumber(left, right),
    };

    /// <summary>Miller's <c>max_b_bb</c>, <c>max_s_ss</c> and the numeric <c>max_*</c>.</summary>
    private static MillerValue Maximal(MillerValue left, MillerValue right) => left.Kind switch
    {
        MillerValueKind.Boolean => right.BooleanValue ? right : left,
        MillerValueKind.String => MillerTextEncoding.CompareBytes(left.OutputText, right.OutputText) > 0 ? left : right,
        _ => MaximalNumber(left, right),
    };

    /// <summary>The lesser int of two ints, else Go's <c>math.Min</c> of the two as floats.</summary>
    private static MillerValue MinimalNumber(MillerValue left, MillerValue right)
    {
        if (left.Kind != MillerValueKind.Int || right.Kind != MillerValueKind.Int)
        {
            return MillerValue.FromFloat(Math.Min(NumericOperands.ToDouble(left), NumericOperands.ToDouble(right)));
        }

        return left.IntValue < right.IntValue ? left : right;
    }

    /// <summary>The greater int of two ints, else Go's <c>math.Max</c> of the two as floats.</summary>
    private static MillerValue MaximalNumber(MillerValue left, MillerValue right)
    {
        if (left.Kind != MillerValueKind.Int || right.Kind != MillerValueKind.Int)
        {
            return MillerValue.FromFloat(Math.Max(NumericOperands.ToDouble(left), NumericOperands.ToDouble(right)));
        }

        return left.IntValue > right.IntValue ? left : right;
    }

    /// <summary>One of <c>min</c> and <c>max</c>: its name, its table and its compute operation.</summary>
    private sealed class Extremum(string name, BinaryDispositionTable table, BinaryOperation compute)
    {
        /// <summary>
        /// Miller's <c>BIF_min_variadic</c>: empty for no values. An array among the values gives its own extremum first;
        /// the arrays part-way through are on the heap, not the call stack, so they may nest to any depth.
        /// </summary>
        public MillerValue OfAll(IReadOnlyList<MillerValue> values)
        {
            Stack<ArrayFold> open = new([new ArrayFold(values)]);
            while (true)
            {
                ArrayFold innermost = open.Peek();
                if (innermost.Taken < innermost.Values.Count)
                {
                    this.FoldNext(innermost, open);
                    continue;
                }

                open.Pop();
                if (open.Count == 0)
                {
                    return innermost.Extremum ?? MillerValue.Empty;
                }

                this.Fold(open.Peek(), innermost.Extremum ?? MillerValue.Empty);
            }
        }

        private void FoldNext(ArrayFold fold, Stack<ArrayFold> open)
        {
            MillerValue value = fold.Values[fold.Taken++];
            if (value.Kind == MillerValueKind.Array)
            {
                open.Push(new ArrayFold(value.ArrayValue));
                return;
            }

            this.Fold(fold, this.OfOne(value));
        }

        /// <summary>Folds in one value's extremum; the first folds with itself, as Miller's does.</summary>
        private void Fold(ArrayFold fold, MillerValue extremum) =>
            fold.Extremum = table.Apply(name, fold.Extremum ?? extremum, extremum, compute);

        /// <summary>Miller's <c>bif_min_unary</c> of a value that is not an array; an error, a funct or bytes is a type error.</summary>
        private MillerValue OfOne(MillerValue value) => value.Kind switch
        {
            MillerValueKind.Map => this.OfMapValues(value.MapValue),
            MillerValueKind.Error or MillerValueKind.Function or MillerValueKind.Bytes => MillerError.UnacceptableTypes(name, value),
            _ => value,
        };

        /// <summary>Miller's <c>BIF_min_within_map_values</c>: the values fold without recursing.</summary>
        private MillerValue OfMapValues(MillerMap map)
        {
            if (map.Count == 0)
            {
                return MillerValue.Empty;
            }

            MillerValue result = map.Get(map.Names[0]);
            foreach (KeyValuePair<string, MillerValue> entry in map)
            {
                result = table.Apply(name, result, entry.Value, compute);
            }

            return result;
        }
    }

    /// <summary>The values of a call or of an array inside it, and the extremum of those folded so far.</summary>
    private sealed class ArrayFold(IReadOnlyList<MillerValue> values)
    {
        public IReadOnlyList<MillerValue> Values => values;

        public int Taken { get; set; }

        public MillerValue? Extremum { get; set; }
    }
}
