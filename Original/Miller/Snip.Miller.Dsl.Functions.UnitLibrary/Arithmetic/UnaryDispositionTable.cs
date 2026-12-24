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
    /// <summary>The disposition codes; a code's index is one more than its outcome's in <see cref="Outcomes"/>; 0 is compute and the last is a type error.</summary>
    private const string Codes = "czvant";

    /// <summary>The index in <see cref="Codes"/> of a type error, whose value names the operator.</summary>
    private const int TypeErrorCode = 5;

    private static readonly UnaryOperation[] Outcomes =
    [
        new UnaryOperation(IntZero),
        new UnaryOperation(Empty),
        new UnaryOperation(Absent),
        new UnaryOperation(Null),
    ];

    private readonly int[] dispositions = DispositionsByKind(codesInMillerOrder);

    /// <summary>Gives the value Miller gives for <paramref name="operand"/>.</summary>
    /// <param name="name">The name Miller gives the operator in the reason of a type error.</param>
    /// <param name="operand">The operand.</param>
    /// <param name="compute">The operation, called for the kinds the table marks to compute.</param>
    /// <returns>The value.</returns>
    public MillerValue Apply(string name, MillerValue operand, UnaryOperation compute)
    {
        int disposition = this.dispositions[(int)operand.Kind];
        return disposition switch
        {
            0 => compute(operand),
            TypeErrorCode => MillerError.UnacceptableTypes(name, operand),
            _ => Outcomes[disposition - 1](operand),
        };
    }

    /// <summary>Makes the Miller function that applies this table to a call's one argument.</summary>
    /// <param name="name">The name Miller gives the operator in the reason of a type error.</param>
    /// <param name="compute">The operation, called for the kinds the table marks to compute.</param>
    /// <returns>The function.</returns>
    public MillerFunction ToFunction(string name, UnaryOperation compute) =>
        call => this.Apply(name, call.Arguments[0], compute);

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
}
