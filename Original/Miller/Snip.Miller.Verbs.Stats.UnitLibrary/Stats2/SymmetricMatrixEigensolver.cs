namespace Snip.Miller.Verbs.Stats.Stats2;

/// <summary>
/// Finds the eigenvalues and eigenvectors of the real symmetric matrix [[a, b], [b, d]] in closed form,
/// in the order and with the signs measured from mlr 6.24.0 (ADR-0276).
/// </summary>
/// <remarks>
/// With mean = (a + d) / 2, half = (d - a) / 2 and radius = sqrt(half² + b²), the eigenvalues are
/// mean ± radius. The eigenvector of the eigenvalue e nearer to d is (s, c) with s / c = b / (e - a), and
/// e - a is half + radius, or half - radius when half is negative: either way a sum of two numbers of
/// one sign, so nothing cancels. The other eigenvector is (c, -s), at right angles to it.
/// </remarks>
internal static class SymmetricMatrixEigensolver
{
    /// <summary>mlr answers an off-diagonal below this size, whatever the diagonal's, as if it were zero.</summary>
    private const double SmallestOffDiagonal = 1e-6;

    /// <summary>Finds the eigensystem, the eigenvalue of larger magnitude first.</summary>
    /// <param name="a">The first diagonal entry.</param>
    /// <param name="b">The off-diagonal entry.</param>
    /// <param name="d">The second diagonal entry.</param>
    /// <returns>The eigensystem.</returns>
    /// <exception cref="VerbRuntimeException">An entry is not finite and the off-diagonal is not negligible; the text is mlr's.</exception>
    public static Eigensystem Solve(double a, double b, double d)
    {
        if (Math.Abs(b) < SmallestOffDiagonal)
        {
            // Equal sizes, and a diagonal entry that is not a number, put the second axis first, as mlr does.
            return Math.Abs(a) > Math.Abs(d)
                ? new Eigensystem(a, d, 1.0, 0.0, 0.0, 1.0)
                : new Eigensystem(d, a, 0.0, 1.0, 1.0, 0.0);
        }

        double largest = Math.Max(Math.Abs(b), Math.Max(Math.Abs(a), Math.Abs(d)));
        if (!double.IsFinite(largest))
        {
            throw new VerbRuntimeException("mlr: Jacobi eigensolver: max iterations (20) exceeded.  Non-symmetric input?\n", 1);
        }

        // A power of two brings the largest entry into [1, 2) without rounding it, so no square overflows.
        int exponent = Math.ILogB(largest);
        return SolveScaled(Math.ScaleB(a, -exponent), Math.ScaleB(b, -exponent), Math.ScaleB(d, -exponent), exponent);
    }

    private static Eigensystem SolveScaled(double a, double b, double d, int exponent)
    {
        double mean = (a + d) / 2.0;
        double half = (d - a) / 2.0;
        double radius = Math.Sqrt((half * half) + (b * b));

        // side is 1 when the eigenvalue nearer to d is the greater. With a = d neither is nearer, and mlr's signs
        // are those of s < 0.
        double side = half == 0.0 ? -Math.Sign(b) : Math.Sign(half);
        double ratio = side * b / (Math.Abs(half) + radius);
        double c = 1.0 / Math.Sqrt(1.0 + (ratio * ratio));
        double s = ratio * c;

        // The eigenvalue away from zero adds two numbers of one sign. The other is the determinant divided by it,
        // since mean - radius would cancel when the points lie close to a line.
        double direction = mean == 0.0 ? side : Math.Sign(mean);
        double outer = direction * (Math.Abs(mean) + radius);
        double inner = Determinant(a, b, d) / outer;
        double value1 = Math.ScaleB(outer, exponent);
        double value2 = Math.ScaleB(inner, exponent);
        return direction == side
            ? new Eigensystem(value1, value2, s, c, c, -s)
            : new Eigensystem(value1, value2, c, -s, s, c);
    }

    /// <summary>Gives <c>a d - b²</c>, adding back what rounding b² lost.</summary>
    private static double Determinant(double a, double b, double d)
    {
        double square = b * b;
        double lost = Math.FusedMultiplyAdd(b, b, -square);
        return Math.FusedMultiplyAdd(a, d, -square) - lost;
    }
}
