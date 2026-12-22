using System.Diagnostics.CodeAnalysis;
using Snip.Fzf.Terminal.Platform.Unix;

namespace Snip.Fzf.Terminal.Platform;

/// <summary>
/// The process's standard output and error for whatever runs beside the finder. Off Windows, the first write to a stream of
/// <see cref="Console"/>, even an empty one or one to a file, makes .NET set the terminal up for itself and send it the terminfo
/// string <c>keypad_xmit</c> (<c>ESC[?1h ESC=</c>), which fzf never writes and which changes what the cursor keys send to a shell
/// afterwards. These streams write to the descriptors themselves.
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Only chooses the real standard streams by platform; DescriptorStreamTests cover the stream.")]
public static class FzfStandardStreams
{
    /// <summary>Opens standard output.</summary>
    /// <returns>The stream, unbuffered; disposing it leaves standard output open.</returns>
    public static Stream OpenOutput() => OperatingSystem.IsWindows() ? Console.OpenStandardOutput() : new DescriptorStream(StandardDescriptor.Output);

    /// <summary>Opens standard error.</summary>
    /// <returns>The stream, unbuffered; disposing it leaves standard error open.</returns>
    public static Stream OpenError() => OperatingSystem.IsWindows() ? Console.OpenStandardError() : new DescriptorStream(StandardDescriptor.Error);
}
