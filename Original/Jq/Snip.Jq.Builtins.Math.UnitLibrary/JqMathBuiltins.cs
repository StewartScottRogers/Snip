using Snip.Jq.Builtins.Math.Calling;
using Snip.Jq.Builtins.Math.Functions;
using Snip.Jq.Builtins.Math.Libm;
using Snip.Jq.Evaluator.Catalogue;

namespace Snip.Jq.Builtins.Math;

/// <summary>
/// Registers jq-1.8.2's math builtins in a catalogue: the libm functions of src/libm.h, <c>abs</c>,
/// <c>have_decnum</c> and <c>have_literal_numbers</c>. <c>infinite</c>, <c>nan</c>, <c>isinfinite</c>, <c>isnan</c>,
/// <c>isnormal</c> and <c>tonumber</c> are Snip.Jq.Evaluator's core builtins.
/// </summary>
public static class JqMathBuiltins
{
    /// <summary>Adds the math builtins of the platform this process runs on.</summary>
    /// <param name="catalogue">The catalogue to fill.</param>
    public static void Register(JqBuiltinCatalogue catalogue) => Register(catalogue, CurrentPlatform(OperatingSystem.IsWindows(), OperatingSystem.IsMacOS()));

    /// <summary>Adds the math builtins as a platform's jq-1.8.2 build has them.</summary>
    /// <param name="catalogue">The catalogue to fill.</param>
    /// <param name="platform">The platform.</param>
    public static void Register(JqBuiltinCatalogue catalogue, JqMathPlatform platform)
    {
        ArgumentNullException.ThrowIfNull(catalogue);
        foreach (IJqBuiltin builtin in CommonBuiltins().Concat(PlatformBuiltins(platform)))
        {
            catalogue.Register(builtin);
        }
    }

    /// <summary>Gets the platform for the operating system.</summary>
    /// <param name="isWindows">Whether it is Windows.</param>
    /// <param name="isMacOS">Whether it is macOS.</param>
    /// <returns>The platform; Linux for anything but Windows and macOS.</returns>
    internal static JqMathPlatform CurrentPlatform(bool isWindows, bool isMacOS)
    {
        if (isWindows)
        {
            return JqMathPlatform.Windows;
        }

        return isMacOS ? JqMathPlatform.MacOS : JqMathPlatform.Linux;
    }

    private static IEnumerable<IJqBuiltin> CommonBuiltins()
    {
        return
        [
            new JqAcosBuiltin(), new JqAcoshBuiltin(), new JqAsinBuiltin(), new JqAsinhBuiltin(), new JqAtanBuiltin(),
            new JqAtan2Builtin(), new JqAtanhBuiltin(), new JqCbrtBuiltin(), new JqCosBuiltin(), new JqCoshBuiltin(),
            new JqExpBuiltin(), new JqExp2Builtin(), new JqFloorBuiltin(), new JqHypotBuiltin(), new JqJ0Builtin(),
            new JqJ1Builtin(), new JqLogBuiltin(), new JqLog10Builtin(), new JqLog2Builtin(), new JqPowBuiltin(),
            new JqRemainderBuiltin(), new JqSinBuiltin(), new JqSinhBuiltin(), new JqSqrtBuiltin(), new JqTanBuiltin(),
            new JqTanhBuiltin(), new JqTgammaBuiltin(), new JqY0Builtin(), new JqY1Builtin(), new JqJnBuiltin(),
            new JqYnBuiltin(), new JqCeilBuiltin(), new JqCopysignBuiltin(), new JqErfBuiltin(), new JqErfcBuiltin(),
            new JqExpm1Builtin(), new JqFabsBuiltin(), new JqFdimBuiltin(), new JqFmaBuiltin(), new JqFmaxBuiltin(),
            new JqFminBuiltin(), new JqFmodBuiltin(), new JqLgammaBuiltin(), new JqLog1pBuiltin(), new JqLogbBuiltin(),
            new JqNearbyintBuiltin(), new JqNextafterBuiltin(), new JqNexttowardBuiltin(), new JqRintBuiltin(),
            new JqRoundBuiltin(), new JqTruncBuiltin(), new JqLdexpBuiltin(), new JqModfBuiltin(), new JqAbsBuiltin(),
            new JqHaveDecnumBuiltin("have_decnum"), new JqHaveDecnumBuiltin("have_literal_numbers"),
        ];
    }

    private static IEnumerable<IJqBuiltin> PlatformBuiltins(JqMathPlatform platform)
    {
        if (platform == JqMathPlatform.Windows)
        {
            return
            [
                new JqMissingLibmBuiltin("exp10", 0), new JqMissingLibmBuiltin("gamma", 0), new JqMissingLibmBuiltin("significand", 0),
                new JqMissingLibmBuiltin("lgamma_r", 0), new JqMissingLibmBuiltin("drem", 2), new JqMissingLibmBuiltin("scalb", 2),
                new JqFrexpBuiltin(-1), new JqScalblnBuiltin(longIs64Bits: false),
            ];
        }

        Func<double, double> gamma = platform == JqMathPlatform.MacOS ? CMathLibrary.Current.Tgamma : CMathLibrary.Current.Lgamma;
        return
        [
            new JqExp10Builtin(), new JqGammaBuiltin(gamma), new JqSignificandBuiltin(), new JqLgammaRBuiltin(),
            new JqDremBuiltin(), new JqScalbBuiltin(), new JqFrexpBuiltin(0), new JqScalblnBuiltin(longIs64Bits: true),
        ];
    }
}
