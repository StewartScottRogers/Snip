using Snip.Miller.Dsl.Functions.ArithmeticFunctions;

namespace Snip.Miller.Dsl.Functions.MathFunctions;

/// <summary>
/// Miller's variadic <c>min</c> and <c>max</c>, ported from <c>pkg/bifs/arithmetic.go</c>: each argument
/// that is an array gives its own min or max, each map the min or max of its values, and the results
/// fold through <see cref="MathDispositions.Min"/> or <see cref="MathDispositions.Max"/>.
/// </summary>
internal static class MinMaxFunctions
{
    private static readonly Extremum Minimum = new(MathDispositions.Min, Minimal);

    private static readonly Extremum Maximum = new(MathDispositions.Max, Maximal);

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
        MillerValueKind.String => string.CompareOrdinal(left.OutputText, right.OutputText) < 0 ? left : right,
        _ => MinimalNumber(left, right),
    };

    /// <summary>Miller's <c>max_b_bb</c>, <c>max_s_ss</c> and the numeric <c>max_*</c>.</summary>
    private static MillerValue Maximal(MillerValue left, MillerValue right) => left.Kind switch
    {
        MillerValueKind.Boolean => right.BooleanValue ? right : left,
        MillerValueKind.String => string.CompareOrdinal(left.OutputText, right.OutputText) > 0 ? left : right,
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

    /// <summary>One of <c>min</c> and <c>max</c>: its table and its compute operation.</summary>
    private sealed class Extremum(BinaryDispositionTable table, BinaryOperation compute)
    {
        /// <summary>Miller's <c>BIF_min_variadic</c>: empty for no values.</summary>
        public MillerValue OfAll(IReadOnlyList<MillerValue> values)
        {
            if (values.Count == 0)
            {
                return MillerValue.Empty;
            }

            MillerValue result = this.OfOne(values[0]);
            foreach (MillerValue value in values)
            {
                result = table.Apply(this.OfOne(result), this.OfOne(value), compute);
            }

            return result;
        }

        /// <summary>Miller's <c>bif_min_unary</c>: recurses into an array or a map; an error or a funct is a type error.</summary>
        private MillerValue OfOne(MillerValue value) => value.Kind switch
        {
            MillerValueKind.Array => this.OfAll(value.ArrayValue),
            MillerValueKind.Map => this.OfMapValues(value.MapValue),
            MillerValueKind.Error or MillerValueKind.Function => MillerValue.Error,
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
                result = table.Apply(result, entry.Value, compute);
            }

            return result;
        }
    }
}
