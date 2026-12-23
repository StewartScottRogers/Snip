using Snip.Ripgrep.Options.Flags;

namespace Snip.Ripgrep;

/// <summary>
/// The texts rg 16.0.0 prints for <c>--help</c>, <c>--version</c> and <c>--generate</c>, captured from the pinned Windows
/// x64 binary and embedded under <c>Assets/</c>. That binary ends some lines with a carriage return and a line feed,
/// because it was built from a Windows checkout; there an asset has U+240D, which git leaves alone.
/// </summary>
internal static class RipgrepTexts
{
    /// <summary>The text of <c>-h</c>, <c>--help</c>, <c>-V</c>, <c>--version</c> or <c>--pcre2-version</c>.</summary>
    /// <param name="mode">Which was given.</param>
    /// <param name="isWindows">Whether to end lines as the Windows binary does, rather than all with a line feed.</param>
    public static string For(RipgrepSpecialMode mode, bool isWindows) => Read(isWindows, "Help." + mode switch
    {
        RipgrepSpecialMode.ShortHelp => "short",
        RipgrepSpecialMode.LongHelp => "long",
        RipgrepSpecialMode.ShortVersion => "version-short",
        RipgrepSpecialMode.LongVersion => "version-long",
        _ => "version-pcre2",
    });

    /// <summary>The manual page or completion script of <c>--generate</c>.</summary>
    /// <param name="kind">Which was asked for.</param>
    /// <param name="isWindows">Whether to end lines as the Windows binary does, rather than all with a line feed.</param>
    public static string For(RipgrepGenerateKind kind, bool isWindows) => Read(isWindows, "Generate." + kind switch
    {
        RipgrepGenerateKind.Man => "man",
        RipgrepGenerateKind.CompleteBash => "bash",
        RipgrepGenerateKind.CompleteZsh => "zsh",
        RipgrepGenerateKind.CompleteFish => "fish",
        RipgrepGenerateKind.CompletePowerShell => "powershell",
        _ => "nushell",
    });

    // A checkout may turn the assets' line feeds into CRLF, so only the marks tell where rg has one.
    private static string Read(bool isWindows, string name)
    {
        using Stream stream = typeof(RipgrepTexts).Assembly.GetManifestResourceStream($"Snip.Ripgrep.Assets.{name}.txt")!;
        using StreamReader reader = new(stream);
        return reader.ReadToEnd().Replace("\r\n", "\n", StringComparison.Ordinal).Replace("\u240D", isWindows ? "\r" : string.Empty, StringComparison.Ordinal);
    }
}
