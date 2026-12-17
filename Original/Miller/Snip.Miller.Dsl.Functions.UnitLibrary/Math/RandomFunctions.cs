namespace Snip.Miller.Dsl.Functions.MathFunctions;

/// <summary>
/// Miller's <c>urand</c>, <c>urand32</c>, <c>urandint</c>, <c>urandrange</c> and <c>urandelement</c>, ported
/// from <c>pkg/bifs/random.go</c>, drawing from the context's <see cref="MillerFunctionContext.RandomSource"/>.
/// </summary>
internal static class RandomFunctions
{
    /// <summary>Adds the <c>urand</c> family to <paramref name="registry"/>.</summary>
    /// <param name="registry">The registry to add to.</param>
    public static void Register(MillerFunctionRegistry registry)
    {
        registry.Register("urand", call => MillerValue.FromFloat(call.Context.RandomSource.NextFloat64()));
        registry.Register("urand32", call => MillerValue.FromInt(call.Context.RandomSource.NextUInt32()));
        registry.Register("urandint", UniformInt);
        registry.Register("urandrange", UniformRange);
        registry.Register("urandelement", UniformElement);
    }

    /// <summary>An int between the two int endpoints, both included, in either order.</summary>
    private static MillerValue UniformInt(MillerFunctionCall call)
    {
        MillerValue? notLegit = MathArguments.FirstNotLegit(call.Arguments);
        if (notLegit is not null)
        {
            return notLegit;
        }

        if (!MathArguments.AllInts(call.Arguments))
        {
            return MillerValue.Error;
        }

        long a = call.Arguments[0].IntValue;
        long b = call.Arguments[1].IntValue;
        long low = Math.Min(a, b);
        long high = unchecked(Math.Max(a, b) + 1);
        double drawn = low + ((double)unchecked(high - low) * call.Context.RandomSource.NextFloat64());
        return MillerValue.FromInt(GoConversions.ToInt64(Math.Floor(drawn)));
    }

    /// <summary>A float on [a, b) for numbers a and b.</summary>
    private static MillerValue UniformRange(MillerFunctionCall call)
    {
        MillerValue? notLegit = MathArguments.FirstNotLegit(call.Arguments);
        if (notLegit is not null)
        {
            return notLegit;
        }

        if (!MathArguments.AllNumeric(call.Arguments))
        {
            return MillerValue.Error;
        }

        double a = ArithmeticFunctions.NumericOperands.ToDouble(call.Arguments[0]);
        double b = ArithmeticFunctions.NumericOperands.ToDouble(call.Arguments[1]);
        return MillerValue.FromFloat(a + ((b - a) * call.Context.RandomSource.NextFloat64()));
    }

    /// <summary>A copy of a random element of a non-empty array; anything else is an error.</summary>
    private static MillerValue UniformElement(MillerFunctionCall call)
    {
        MillerValue array = call.Arguments[0];
        if (array.Kind != MillerValueKind.Array || array.ArrayValue.Count == 0)
        {
            return MillerValue.Error;
        }

        IReadOnlyList<MillerValue> elements = array.ArrayValue;
        long index = call.Context.RandomSource.NextInt63() % elements.Count;
        return elements[(int)index].DeepCopy();
    }
}
