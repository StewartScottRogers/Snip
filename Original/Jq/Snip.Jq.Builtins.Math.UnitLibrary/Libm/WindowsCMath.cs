using System.Runtime.InteropServices;

namespace Snip.Jq.Builtins.Math.Libm;

/// <summary>
/// The Universal C Runtime's math functions, which jq-windows-amd64 calls. It has no <c>exp10</c>: jq's Windows build reports it missing, and 10 to the power comes from <c>pow</c>.
/// </summary>
internal static class WindowsCMath
{
    private const string Library = "ucrtbase.dll";

    /// <summary>Gets the library's functions.</summary>
    public static CMathLibrary Functions { get; } = new(Erf, Erfc, Expm1, Log1p, Lgamma, Tgamma, J0, J1, Y0, Y1, Exp2, Exp10, Jn, Yn, Hypot);

    [DllImport(Library, EntryPoint = "erf")]
    private static extern double Erf(double x);

    [DllImport(Library, EntryPoint = "erfc")]
    private static extern double Erfc(double x);

    [DllImport(Library, EntryPoint = "expm1")]
    private static extern double Expm1(double x);

    [DllImport(Library, EntryPoint = "log1p")]
    private static extern double Log1p(double x);

    [DllImport(Library, EntryPoint = "lgamma")]
    private static extern double Lgamma(double x);

    [DllImport(Library, EntryPoint = "tgamma")]
    private static extern double Tgamma(double x);

    [DllImport(Library, EntryPoint = "_j0")]
    private static extern double J0(double x);

    [DllImport(Library, EntryPoint = "_j1")]
    private static extern double J1(double x);

    [DllImport(Library, EntryPoint = "_y0")]
    private static extern double Y0(double x);

    [DllImport(Library, EntryPoint = "_y1")]
    private static extern double Y1(double x);

    [DllImport(Library, EntryPoint = "exp2")]
    private static extern double Exp2(double x);

    [DllImport(Library, EntryPoint = "_jn")]
    private static extern double Jn(int n, double x);

    [DllImport(Library, EntryPoint = "_yn")]
    private static extern double Yn(int n, double x);

    [DllImport(Library, EntryPoint = "_hypot")]
    private static extern double Hypot(double x, double y);

    private static double Exp10(double x) => double.Pow(10.0, x);
}
