using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace Snip.Jq.Builtins.Math.Libm;

/// <summary>
/// glibc's math functions, which jq-linux-amd64 calls.
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Runs only on Linux; coverage is measured on Windows only.")]
internal static class LinuxCMath
{
    private const string Library = "libm.so.6";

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

    [DllImport(Library, EntryPoint = "j0")]
    private static extern double J0(double x);

    [DllImport(Library, EntryPoint = "j1")]
    private static extern double J1(double x);

    [DllImport(Library, EntryPoint = "y0")]
    private static extern double Y0(double x);

    [DllImport(Library, EntryPoint = "y1")]
    private static extern double Y1(double x);

    [DllImport(Library, EntryPoint = "exp2")]
    private static extern double Exp2(double x);

    [DllImport(Library, EntryPoint = "jn")]
    private static extern double Jn(int n, double x);

    [DllImport(Library, EntryPoint = "yn")]
    private static extern double Yn(int n, double x);

    [DllImport(Library, EntryPoint = "hypot")]
    private static extern double Hypot(double x, double y);

    [DllImport(Library, EntryPoint = "exp10")]
    private static extern double Exp10(double x);
}
