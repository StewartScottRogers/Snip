using Snip.Miller.Verbs.Stats.Values;
using System.Globalization;

namespace Snip.Miller.Verbs.Stats.Stats2;

/// <summary>
/// The bivariate formulas of mlr 6.24.0's <c>lib/stats.go</c> and <c>lib/mlrmath.go</c>: least
/// squares, covariance, the 2x2 covariance matrix, its eigensystem by Jacobi rotation, regression by
/// principal components, and logistic regression by Newton-Raphson. Each keeps Go's order of
/// floating-point operations so the digits match.
/// </summary>
internal static class BivariateMath
{
    private const double JacobiTolerance = 1e-12;
    private const int JacobiMaximumIterations = 20;

    /// <summary>Fits <c>y = m x + b</c> by ordinary least squares.</summary>
    /// <param name="count">The count of points.</param>
    /// <param name="sumX">The sum of x.</param>
    /// <param name="sumX2">The sum of x squared.</param>
    /// <param name="sumXY">The sum of x times y.</param>
    /// <param name="sumY">The sum of y.</param>
    /// <returns>The slope and intercept.</returns>
    public static (double M, double B) LinearRegressionOls(long count, double sumX, double sumX2, double sumXY, double sumY)
    {
        double n = count;
        double d = (n * sumX2) - (sumX * sumX);
        double m = ((n * sumXY) - (sumX * sumY)) / d;
        double b = ((-sumX * sumXY) + (sumX2 * sumY)) / d;
        return (m, b);
    }

    /// <summary>Gives the sample covariance.</summary>
    /// <param name="count">The count of points.</param>
    /// <param name="sumX">The sum of x.</param>
    /// <param name="sumY">The sum of y.</param>
    /// <param name="sumXY">The sum of x times y.</param>
    /// <returns>The covariance.</returns>
    public static double Covariance(long count, double sumX, double sumY, double sumXY)
    {
        double n = count;
        double meanX = sumX / n;
        double meanY = sumY / n;
        double numerator = sumXY - (meanX * sumY) - (meanY * sumX) + (n * meanX * meanY);
        return numerator / (n - 1);
    }

    /// <summary>Gives the sample covariance matrix.</summary>
    /// <param name="count">The count of points.</param>
    /// <param name="sums">The sums of x, x squared, y, y squared and x times y.</param>
    /// <returns>The matrix, row by row.</returns>
    public static double[,] CovarianceMatrix(long count, BivariateSums sums)
    {
        double n = count;
        double denominator = n - 1;
        double[,] q = new double[2, 2];
        q[0, 0] = (sums.SumX2 - (sums.SumX * sums.SumX / n)) / denominator;
        q[0, 1] = (sums.SumXY - (sums.SumX * sums.SumY / n)) / denominator;
        q[1, 0] = q[0, 1];
        q[1, 1] = (sums.SumY2 - (sums.SumY * sums.SumY / n)) / denominator;
        return q;
    }

    /// <summary>Finds a real symmetric 2x2 matrix's eigenvalues and eigenvectors by Jacobi rotation, the dominant first.</summary>
    /// <param name="matrix">The matrix.</param>
    /// <returns>The eigensystem.</returns>
    /// <exception cref="VerbRuntimeException">Jacobi iteration did not converge, as mlr reports it.</exception>
    public static Eigensystem RealSymmetricEigensystem(double[,] matrix)
    {
        double[,] l = (double[,])matrix.Clone();
        double[,] v = { { 1.0, 0.0 }, { 0.0, 1.0 } };
        for (int iteration = 0; iteration < JacobiMaximumIterations; iteration++)
        {
            double sum = Math.Abs(l[1, 0]);
            if (Math.Abs(sum * sum) < JacobiTolerance)
            {
                return Order(l, v);
            }

            Rotate(l, v);
        }

        throw new VerbRuntimeException($"mlr: Jacobi eigensolver: max iterations ({JacobiMaximumIterations}) exceeded.  Non-symmetric input?\n", 1);
    }

    /// <summary>Fits a line through the means along the dominant eigenvector.</summary>
    /// <param name="system">The covariance matrix's eigensystem.</param>
    /// <param name="meanX">The mean of x.</param>
    /// <param name="meanY">The mean of y.</param>
    /// <returns>The slope, intercept and quality (1 minus the eigenvalues' ratio).</returns>
    public static (double M, double B, double Quality) LinearRegressionPca(Eigensystem system, double meanX, double meanY)
    {
        double abs1 = Math.Abs(system.Value1);
        double abs2 = Math.Abs(system.Value2);
        double quality = 1.0;
        if (abs1 == 0.0)
        {
            quality = 0.0;
        }
        else if (abs2 > 0.0)
        {
            quality = 1.0 - (abs2 / abs1);
        }

        double m = system.Vector1Y / system.Vector1X;
        double b = meanY - (m * meanX);
        return (m, b, quality);
    }

    /// <summary>Fits <c>p = 1 / (1 + exp(-m x - b))</c> by Newton-Raphson from m = -0.001, b = 0.002.</summary>
    /// <param name="xs">The x values.</param>
    /// <param name="ys">The 0/1 y values.</param>
    /// <returns>The slope and intercept.</returns>
    /// <exception cref="VerbRuntimeException">The iteration did not converge in 100 steps, as mlr reports it.</exception>
    public static (double M, double B) LogisticRegression(IReadOnlyList<double> xs, IReadOnlyList<double> ys)
    {
        double m0 = -0.001;
        double b0 = 0.002;
        for (int iterations = 1; ; iterations++)
        {
            (double m, double b, double ell0) = NewtonStep(xs, ys, m0, b0);
            double ell = 0.0;
            for (int i = 0; i < xs.Count; i++)
            {
                ell += GoMath.Log(Q(xs[i], m, b)) + (ys[i] * ((m0 * xs[i]) + b0));
            }

            double dell = Math.Max(ell, ell0);
            double error = dell != 0.0 ? Math.Abs(ell - ell0) / dell : 0.0;
            if (iterations > 100)
            {
                throw new VerbRuntimeException(
                    $"mlr_logistic_regression: Newton-Raphson convergence failed after {iterations} iterations. m={GoExponent(m)}, b={GoExponent(b)}.\n",
                    1);
            }

            if (error < 1e-9)
            {
                return (m, b);
            }

            m0 = m;
            b0 = b;
        }
    }

    private static (double M, double B, double Ell0) NewtonStep(IReadOnlyList<double> xs, IReadOnlyList<double> ys, double m0, double b0)
    {
        double dldm = 0.0;
        double dldb = 0.0;
        double d2ldm2 = 0.0;
        double d2ldmdb = 0.0;
        double d2ldb2 = 0.0;
        double ell0 = 0.0;
        for (int i = 0; i < xs.Count; i++)
        {
            double xi = xs[i];
            double yi = ys[i];
            double pi = P(xi, m0, b0);
            double qi = Q(xi, m0, b0);
            dldm += xi * (yi - pi);
            dldb += yi - pi;
            double piqi = pi * qi;
            double xipiqi = xi * piqi;
            double xi2piqi = xi * xipiqi;
            d2ldm2 -= xi2piqi;
            d2ldmdb -= xipiqi;
            d2ldb2 -= piqi;
            ell0 += GoMath.Log(qi) + (yi * ((m0 * xi) + b0));
        }

        double d = (d2ldm2 * d2ldb2) - (d2ldmdb * d2ldmdb);
        double hinvA = d2ldb2 / d;
        double hinvB = -d2ldmdb / d;
        double hinvC = -d2ldmdb / d;
        double hinvD = d2ldm2 / d;
        double gradientM = (hinvA * dldm) + (hinvB * dldb);
        double gradientB = (hinvC * dldm) + (hinvD * dldb);
        return (m0 - gradientM, b0 - gradientB, ell0);
    }

    /// <summary>Formats as Go's <c>%e</c>: six decimals and a signed exponent of at least two digits; NaN and the infinities as Go spells them.</summary>
    /// <param name="value">The number.</param>
    /// <returns>Its text.</returns>
    public static string GoExponent(double value) => double.IsFinite(value) || double.IsNaN(value)
        ? value.ToString("0.000000e+00", CultureInfo.InvariantCulture)
        : (value > 0 ? "+Inf" : "-Inf");

    private static double P(double x, double m, double b) => 1.0 / (1.0 + GoMath.Exp((-m * x) - b));

    private static double Q(double x, double m, double b) => 1.0 / (1.0 + GoMath.Exp((m * x) + b));

    private static void Rotate(double[,] l, double[,] v)
    {
        double numerator = l[0, 0] - l[1, 1];
        double denominator = l[0, 1] + l[1, 0];
        if (Math.Abs(denominator) < JacobiTolerance)
        {
            return;
        }

        double theta = numerator / denominator;
        double signTheta = theta < 0 ? -1.0 : 1.0;
        double t = signTheta / (Math.Abs(theta) + Math.Sqrt((theta * theta) + 1));
        double c = 1.0 / Math.Sqrt((t * t) + 1);
        double s = t * c;
        double[,] p = { { c, -s }, { s, c } };
        double[,] transposeTimesL = Multiply(p, l, transposeLeft: true);
        Copy(Multiply(transposeTimesL, p, transposeLeft: false), l);
        Copy(Multiply(v, p, transposeLeft: false), v);
    }

    private static double[,] Multiply(double[,] a, double[,] b, bool transposeLeft)
    {
        double[,] product = new double[2, 2];
        for (int i = 0; i < 2; i++)
        {
            for (int j = 0; j < 2; j++)
            {
                double sum = 0.0;
                for (int k = 0; k < 2; k++)
                {
                    sum += (transposeLeft ? a[k, i] : a[i, k]) * b[k, j];
                }

                product[i, j] = sum;
            }
        }

        return product;
    }

    private static void Copy(double[,] source, double[,] destination) => Array.Copy(source, destination, source.Length);

    private static Eigensystem Order(double[,] l, double[,] v)
    {
        double value1 = l[0, 0];
        double value2 = l[1, 1];
        return Math.Abs(value1) > Math.Abs(value2)
            ? new Eigensystem(value1, value2, v[0, 0], v[1, 0], v[0, 1], v[1, 1])
            : new Eigensystem(value2, value1, v[0, 1], v[1, 1], v[0, 0], v[1, 0]);
    }
}
