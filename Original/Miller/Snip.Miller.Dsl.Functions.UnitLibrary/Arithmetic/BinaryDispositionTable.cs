namespace Snip.Miller.Dsl.Functions.ArithmeticFunctions;

/// <summary>
/// What a Miller binary operator gives for each pair of operand types, as the disposition
/// matrices in Miller 6.24.0's <c>pkg/bifs</c> lay it out: compute, the left or right operand, the
/// negated right operand, absent, empty, an int or float zero, or a type error.
/// </summary>
internal sealed class BinaryDispositionTable
{
    /// <summary>The value kinds in the order Miller's matrices list them.</summary>
    internal static readonly MillerValueKind[] MillerOrder =
    [
        MillerValueKind.Int,
        MillerValueKind.Float,
        MillerValueKind.Boolean,
        MillerValueKind.Empty,
        MillerValueKind.String,
        MillerValueKind.Array,
        MillerValueKind.Map,
        MillerValueKind.Error,
        MillerValueKind.Absent,
        MillerValueKind.Null,
        MillerValueKind.Bytes,
        MillerValueKind.Function,
    ];

    /// <summary>The disposition codes; a code's index is one more than its outcome's in <see cref="Outcomes"/>; 0 is compute and the last is a type error.</summary>
    private const string Codes = "c12navift";

    /// <summary>The index in <see cref="Codes"/> of a type error, whose value names the operator.</summary>
    private const int TypeErrorCode = 8;

    private static readonly BinaryOperation[] Outcomes =
    [
        new BinaryOperation(Left),
        new BinaryOperation(Right),
        new BinaryOperation(NegatedRight),
        new BinaryOperation(Absent),
        new BinaryOperation(Empty),
        new BinaryOperation(IntZero),
        new BinaryOperation(FloatZero),
    ];

    private readonly int[,] dispositions = new int[MillerOrder.Length, MillerOrder.Length];

    /// <summary>Initializes a new instance of the <see cref="BinaryDispositionTable"/> class.</summary>
    /// <param name="rowsInMillerOrder">
    /// One row per left operand kind and one character per right operand kind, both in <see cref="MillerOrder"/>:
    /// <c>c</c> compute, <c>1</c> the left operand, <c>2</c> the right operand, <c>n</c> the right operand
    /// negated, <c>a</c> absent, <c>v</c> empty, <c>i</c> int zero, <c>f</c> float zero, <c>t</c> type error.
    /// </param>
    public BinaryDispositionTable(params string[] rowsInMillerOrder)
    {
        for (int row = 0; row < MillerOrder.Length; row++)
        {
            for (int column = 0; column < MillerOrder.Length; column++)
            {
                this.dispositions[(int)MillerOrder[row], (int)MillerOrder[column]] = Codes.IndexOf(rowsInMillerOrder[row][column], StringComparison.Ordinal);
            }
        }
    }

    /// <summary>Gives the value Miller gives for <paramref name="left"/> and <paramref name="right"/>.</summary>
    /// <param name="name">The name Miller gives the operator in the reason of a type error.</param>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <param name="compute">The operation, called for the pairs the table marks to compute.</param>
    /// <returns>The value.</returns>
    public MillerValue Apply(string name, MillerValue left, MillerValue right, BinaryOperation compute)
    {
        int disposition = this.dispositions[(int)left.Kind, (int)right.Kind];
        return disposition switch
        {
            0 => compute(left, right),
            TypeErrorCode => MillerError.UnacceptableTypes(name, left, right),
            _ => Outcomes[disposition - 1](left, right),
        };
    }

    /// <summary>Makes the Miller function that applies this table to a call's two arguments.</summary>
    /// <param name="name">The name Miller gives the operator in the reason of a type error.</param>
    /// <param name="compute">The operation, called for the pairs the table marks to compute.</param>
    /// <returns>The function.</returns>
    public MillerFunction ToFunction(string name, BinaryOperation compute) =>
        call => this.Apply(name, call.Arguments[0], call.Arguments[1], compute);

    private static MillerValue Left(MillerValue left, MillerValue right) => left;

    private static MillerValue Right(MillerValue left, MillerValue right) => right;

    private static MillerValue NegatedRight(MillerValue left, MillerValue right) => NumericOperands.Negate(right);

    private static MillerValue Absent(MillerValue left, MillerValue right) => MillerValue.Absent;

    private static MillerValue Empty(MillerValue left, MillerValue right) => MillerValue.Empty;

    private static MillerValue IntZero(MillerValue left, MillerValue right) => MillerValue.FromInt(0);

    private static MillerValue FloatZero(MillerValue left, MillerValue right) => MillerValue.FromFloat(0);
}
