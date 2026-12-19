using Snip.Miller.Options;

namespace Snip.Miller;

/// <summary>
/// The main flags <c>Snip.Miller.Options</c> accepts but the run does not yet honour. Rather than run as if they were
/// not given, <c>snip data</c> answers that they are not yet ported (exit 2), so nothing is described as working before
/// it does (ADR-0168).
/// </summary>
internal static class MillerUnportedOptions
{
    /// <summary>One check per flag, in the order they are reported: the flag's name when it was given, else null.</summary>
    private static readonly Func<MillerOptions, string?>[] Checks =
    [
        options => options.DoInPlace ? "-I" : null,
        options => options.Reader.Prepipe is null ? null : Prepipe(options.Reader),
        options => options.Reader.FileInputEncoding == MillerFileInputEncoding.Default ? null : "--gzin, --bz2in, --zin and --zstdin",
        options => options.TypeInference is MillerTypeInference.StringOnly or MillerTypeInference.IntAsFloat ? "-S and -A" : null,
        options => options.DslPreloadFileNames.Count > 0 ? "--load and --mload" : null,
        options => options.NrProgressMod > 0 ? "--nr-progress-mod" : null,
        options => options.Colorization == MillerColorization.Always ? "-C" : null,
        options => options.Writer.FloatOutputFormat.Length > 0 ? "--ofmt" : null,
        options => options.Writer.NoAutoUnsparsify ? "--no-auto-unsparsify" : null,
        options => options.ErrorsJson ? "--errors-json" : null,
        options => options.PrintElapsedTime ? "--time" : null,
    ];

    /// <summary>Names the first flag given that the run does not yet honour.</summary>
    /// <param name="options">The main options.</param>
    /// <returns>The flag, such as <c>-I</c>, or <see langword="null"/> when every flag given is honoured.</returns>
    public static string? Find(MillerOptions options) => Checks.Select(check => check(options)).FirstOrDefault(flag => flag is not null);

    private static string Prepipe(MillerReaderOptions reader) => reader.PrepipeIsRaw ? "--prepipex" : "--prepipe";
}
