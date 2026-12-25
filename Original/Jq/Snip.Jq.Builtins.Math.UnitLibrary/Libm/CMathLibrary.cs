namespace Snip.Jq.Builtins.Math.Libm;

/// <summary>
/// The platform C library's math functions that the BCL does not expose, called as jq calls them: jq links the
/// platform's C library (the Universal C Runtime on Windows, glibc on Linux, libSystem on macOS) and passes each
/// double straight to it, so calling the same library gives jq's own bits (ADR-0149), save where ADR-0407 says otherwise.
/// </summary>
/// <param name="Erf">C's <c>erf</c>.</param>
/// <param name="Erfc">C's <c>erfc</c>.</param>
/// <param name="Expm1">C's <c>expm1</c>.</param>
/// <param name="Log1p">C's <c>log1p</c>.</param>
/// <param name="Lgamma">C's <c>lgamma</c>.</param>
/// <param name="Tgamma">C's <c>tgamma</c>.</param>
/// <param name="J0">C's <c>j0</c>.</param>
/// <param name="J1">C's <c>j1</c>.</param>
/// <param name="Y0">C's <c>y0</c>.</param>
/// <param name="Y1">C's <c>y1</c>.</param>
/// <param name="Exp2">C's <c>exp2</c>.</param>
/// <param name="Exp10">C's <c>exp10</c>; 10 to the power from <c>pow</c> where the library has none (Windows).</param>
/// <param name="Jn">C's <c>jn</c>.</param>
/// <param name="Yn">C's <c>yn</c>.</param>
/// <param name="Hypot">C's <c>hypot</c>.</param>
internal sealed record CMathLibrary(
    Func<double, double> Erf,
    Func<double, double> Erfc,
    Func<double, double> Expm1,
    Func<double, double> Log1p,
    Func<double, double> Lgamma,
    Func<double, double> Tgamma,
    Func<double, double> J0,
    Func<double, double> J1,
    Func<double, double> Y0,
    Func<double, double> Y1,
    Func<double, double> Exp2,
    Func<double, double> Exp10,
    Func<int, double, double> Jn,
    Func<int, double, double> Yn,
    Func<double, double, double> Hypot)
{
    /// <summary>Gets the C library of the platform this process runs on.</summary>
    public static CMathLibrary Current { get; } = For(OperatingSystem.IsWindows(), OperatingSystem.IsMacOS());

    /// <summary>Gets the C library of an operating system.</summary>
    /// <param name="isWindows">Whether it is Windows.</param>
    /// <param name="isMacOS">Whether it is macOS.</param>
    /// <returns>The Universal C Runtime, libSystem, or for anything else glibc's libm.</returns>
    public static CMathLibrary For(bool isWindows, bool isMacOS)
    {
        if (isWindows)
        {
            return WindowsCMath.Functions;
        }

        return isMacOS ? MacOSCMath.Functions : LinuxCMath.Functions;
    }
}
