using System.Numerics;

namespace Snip.Miller.Dsl.Functions.ArithmeticFunctions;

/// <summary>
/// Miller's bit operators on ints, <c>&amp;</c>, <c>|</c>, <c>^</c>, <c>~</c>, <c>&lt;&lt;</c>,
/// <c>&gt;&gt;</c> and <c>&gt;&gt;&gt;</c>, and <c>bitcount</c>, ported from <c>pkg/bifs/bits.go</c>.
/// A shift count that is 64 or more when read as unsigned (so any negative count) shifts every bit
/// out, as in Go.
/// </summary>
internal static class BitwiseFunctions
{
    private const ulong BitsInInt = 64;

    /// <summary>Adds the bit operators and <c>bitcount</c> to <paramref name="registry"/>.</summary>
    /// <param name="registry">The registry to add to.</param>
    public static void Register(MillerFunctionRegistry registry)
    {
        BinaryDispositionTable table = ArithmeticDispositions.Bitwise;
        registry.Register("&", table.ToFunction("&", NumericOperands.Ints(new IntOnlyOperation(And))));
        registry.Register("|", table.ToFunction("|", NumericOperands.Ints(new IntOnlyOperation(Or))));
        registry.Register("^", ArithmeticDispositions.ExclusiveOr.ToFunction("^", NumericOperands.Ints(new IntOnlyOperation(ExclusiveOr))));
        registry.Register("<<", table.ToFunction("<<", NumericOperands.Ints(new IntOnlyOperation(ShiftLeft))));

        // mlr 6.24.0 names each of these two shifts as the other one in the reason of a type error.
        registry.Register(">>", table.ToFunction(">>>", NumericOperands.Ints(new IntOnlyOperation(ShiftRightSigned))));
        registry.Register(">>>", table.ToFunction(">>", NumericOperands.Ints(new IntOnlyOperation(ShiftRightUnsigned))));

        registry.Register("~", ArithmeticDispositions.Complement.ToFunction("~", new UnaryOperation(Complement)));
        registry.Register("bitcount", ArithmeticDispositions.BitCount.ToFunction("bitcount", new UnaryOperation(CountBits)));
    }

    private static long And(long a, long b) => a & b;

    private static long Or(long a, long b) => a | b;

    private static long ExclusiveOr(long a, long b) => a ^ b;

    private static MillerValue Complement(MillerValue value) => MillerValue.FromInt(~value.IntValue);

    private static MillerValue CountBits(MillerValue value) => MillerValue.FromInt(BitOperations.PopCount(unchecked((ulong)value.IntValue)));

    private static long ShiftLeft(long value, long count) =>
        unchecked((ulong)count) >= BitsInInt ? 0 : value << (int)count;

    private static long ShiftRightSigned(long value, long count) =>
        value >> (int)Math.Min(unchecked((ulong)count), BitsInInt - 1);

    private static long ShiftRightUnsigned(long value, long count) =>
        unchecked((ulong)count) >= BitsInInt ? 0 : value >>> (int)count;
}
