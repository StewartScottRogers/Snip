namespace Snip.Miller.Options;

/// <summary>
/// What the command-line parser reaches outside itself through: the environment (for
/// <c>MLRRC</c>, <c>HOME</c>, <c>XDG_CONFIG_HOME</c>, <c>MLR_OFMT</c> and
/// <c>MLR_FAIL_ON_DATA_ERROR</c>), files (<c>.mlrrc</c>, <c>-s</c> and <c>--files</c>) and
/// the verbs, which measure their own arguments.
/// </summary>
/// <param name="ReadEnvironmentVariable">Gives an environment variable's value, or <see langword="null"/> when unset.</param>
/// <param name="ReadFile">Reads a whole file.</param>
/// <param name="ScanVerb">Measures a verb's arguments.</param>
public sealed record MillerOptionSeams(
    Func<string, string?> ReadEnvironmentVariable,
    Func<string, MillerFileRead> ReadFile,
    MillerVerbScanner ScanVerb);
