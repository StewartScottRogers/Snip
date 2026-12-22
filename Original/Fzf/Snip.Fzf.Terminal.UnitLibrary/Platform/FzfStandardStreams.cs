using Snip.StandardStreams;

namespace Snip.Fzf.Terminal.Platform;

/// <summary>
/// The process's standard output and error for whatever runs beside the finder: <see cref="ProcessStandardStreams"/>, which off
/// Windows does not make .NET send the terminal <c>ESC[?1h ESC=</c>, as a stream of <see cref="Console"/> does (ADR-0180).
/// </summary>
public static class FzfStandardStreams
{
    /// <summary>Opens standard output.</summary>
    /// <returns>The stream, unbuffered; disposing it leaves standard output open.</returns>
    public static Stream OpenOutput() => ProcessStandardStreams.OpenOutput();

    /// <summary>Opens standard error.</summary>
    /// <returns>The stream, unbuffered; disposing it leaves standard error open.</returns>
    public static Stream OpenError() => ProcessStandardStreams.OpenError();
}
