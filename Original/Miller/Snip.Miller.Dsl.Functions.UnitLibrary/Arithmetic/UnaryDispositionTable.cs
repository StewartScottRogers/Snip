namespace Snip.Miller.Dsl.Functions.ArithmeticFunctions;

/// <summary>
/// What a Miller unary operator gives for each operand type, as the disposition vectors in
/// Miller 6.24.0's <c>pkg/bifs</c> lay it out: compute, int zero, empty, absent, null or a type error.
/// </summary>
/// <param name="codesInMillerOrder">
/// One character per operand kind in <see cref="BinaryDispositionTable.MillerOrder"/>:
/// <c>c</c> compute, <c>z</c> int zero, <c>v</c> empty, <c>a</c> absent, <c>n</c> null, <c>t</c> type error.
/// </param>
internal sealed class UnaryDispositionTable(string codesInMillerOrder)
{
    /// <summary>The disposition codes; a code's index is its outcome's index in <see cref="Outcomes"/>, and 0 is compute.</summary>
    private const string Codes = "czvant";

    private static readonly UnaryOperation[] Outcomes =
    [
        new UnaryOperation(TypeError),
        new UnaryOperation(IntZero),
        new UnaryOperation(Empty),
        new UnaryOperation(Absent),
        new UnaryOperation(Null),
        new UnaryOperation(TypeError),
    ];

    private readonly int[] dispositions = DispositionsByKind(codesInMillerOrder);

    /// <summary>Gives the value Miller gives for <paramref name="operand"/>.</summary>
    /// <param name="operand">The operand.</param>
    /// <param name="compute">The operation, called for the kinds the table marks to compute.</param>
    /// <returns>The value.</returns>
    public MillerValue Apply(MillerValue operand, UnaryOperation compute)
    {
        int disposition = this.dispositions[(int)operand.Kind];
        return disposition == 0 ? compute(operand) : Outcomes[disposition](operand);
    }

    /// <summary>Makes the Miller function that applies this table to a call's one argument.</summary>
    /// <param name="compute">The operation, called for the kinds the table marks to compute.</param>
    /// <returns>The function.</returns>
    public MillerFunction ToFunction(UnaryOperation compute) =>
        call => this.Apply(call.Arguments[0], compute);

    private static int[] DispositionsByKind(string codesInMillerOrder)
    {
        int[] byKind = new int[BinaryDispositionTable.MillerOrder.Length];
        for (int index = 0; index < byKind.Length; index++)
        {
            byKind[(int)BinaryDispositionTable.MillerOrder[index]] = Codes.IndexOf(codesInMillerOrder[index], StringComparison.Ordinal);
        }

        return byKind;
    }

    private static MillerValue IntZero(MillerValue operand) => MillerValue.FromInt(0);

    private static MillerValue Empty(MillerValue operand) => MillerValue.Empty;

    private static MillerValue Absent(MillerValue operand) => MillerValue.Absent;

    private static MillerValue Null(MillerValue operand) => MillerValue.Null;

    private static MillerValue TypeError(MillerValue operand) => MillerValue.Error;
}
