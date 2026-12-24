namespace Snip.Miller.Dsl.Functions.ArithmeticFunctions;

/// <summary>An operation of Miller's modular arithmetic on two ints and a non-zero modulus.</summary>
/// <param name="a">The first operand.</param>
/// <param name="b">The second operand.</param>
/// <param name="modulus">The modulus.</param>
/// <returns>The result.</returns>
internal delegate long ModularOperation(long a, long b, long modulus);

/// <summary>
/// Miller's modular arithmetic on ints, <c>madd</c>, <c>msub</c>, <c>mmul</c> and <c>mexp</c>, ported
/// from <c>pkg/bifs/arithmetic.go</c>: the first error, absent or JSON null argument is given back, any other non-int is a
/// type error, as are a zero modulus and a negative <c>mexp</c> exponent.
/// </summary>
internal static class ModularFunctions
{
    /// <summary>Adds <c>madd</c>, <c>msub</c>, <c>mmul</c> and <c>mexp</c> to <paramref name="registry"/>.</summary>
    /// <param name="registry">The registry to add to.</param>
    public static void Register(MillerFunctionRegistry registry)
    {
        registry.Register("madd", ToFunction("madd", new ModularOperation(AddModulo)));
        registry.Register("msub", ToFunction("msub", new ModularOperation(SubtractModulo)));
        registry.Register("mmul", ToFunction("mmul", new ModularOperation(MultiplyModulo)));
        MillerFunction raise = ToFunction("mexp", new ModularOperation(RaiseModulo));
        registry.Register("mexp", call => IsNegativeInt(call.Arguments[1])
            ? MillerError.Because($"mexp: negative exponent disallowed; got {call.Arguments[1].IntValue}")
            : raise(call));
    }

    private static MillerFunction ToFunction(string name, ModularOperation operation) => call => Apply(name, call.Arguments, operation);

    private static bool IsNegativeInt(MillerValue value) => value.Kind == MillerValueKind.Int && value.IntValue < 0;

    private static MillerValue Apply(string name, IReadOnlyList<MillerValue> arguments, ModularOperation operation)
    {
        MillerValue? notLegit = FindErrorAbsentOrNull(arguments);
        if (notLegit is not null)
        {
            return notLegit;
        }

        if (!AreAllInts(arguments))
        {
            return MillerError.UnacceptableTypes(name, arguments[0], arguments[1], arguments[2]);
        }

        if (arguments[2].IntValue == 0)
        {
            return MillerError.Because($"{name}: zero modulus");
        }

        return MillerValue.FromInt(operation(arguments[0].IntValue, arguments[1].IntValue, arguments[2].IntValue));
    }

    private static MillerValue? FindErrorAbsentOrNull(IReadOnlyList<MillerValue> arguments)
    {
        foreach (MillerValue argument in arguments)
        {
            if (argument.Kind is MillerValueKind.Error or MillerValueKind.Absent or MillerValueKind.Null)
            {
                return argument;
            }
        }

        return null;
    }

    private static bool AreAllInts(IReadOnlyList<MillerValue> arguments)
    {
        foreach (MillerValue argument in arguments)
        {
            if (argument.Kind != MillerValueKind.Int)
            {
                return false;
            }
        }

        return true;
    }

    private static long AddModulo(long a, long b, long modulus) => Reduce(unchecked(a + b), modulus);

    private static long SubtractModulo(long a, long b, long modulus) => Reduce(unchecked(a - b), modulus);

    private static long MultiplyModulo(long a, long b, long modulus) => Reduce(unchecked(a * b), modulus);

    /// <summary>Miller's <c>imodexp</c>: repeated squaring, with the base and 1 reduced first.</summary>
    private static long RaiseModulo(long baseValue, long exponent, long modulus)
    {
        long power = Reduce(baseValue, modulus);
        long result = Reduce(1, modulus);
        for (ulong remaining = unchecked((ulong)exponent); remaining != 0; remaining >>= 1)
        {
            if ((remaining & 1) == 1)
            {
                result = Reduce(unchecked(result * power), modulus);
            }

            power = Reduce(unchecked(power * power), modulus);
        }

        return result;
    }

    /// <summary>Miller's <c>mlrmod</c>: Go's remainder, plus the modulus when it is negative.</summary>
    private static long Reduce(long value, long modulus)
    {
        long remainder = modulus == -1 ? 0 : value % modulus;
        return remainder < 0 ? remainder + modulus : remainder;
    }
}
