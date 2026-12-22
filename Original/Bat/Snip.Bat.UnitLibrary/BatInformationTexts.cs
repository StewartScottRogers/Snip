using System.Reflection;
using Snip.Bat.Options;

namespace Snip.Bat;

/// <summary>The texts bat 0.27.0 prints for <c>--version</c>, <c>--help</c>, <c>-h</c> and <c>--completion</c>, as the
/// pinned binary printed them with standard output not a terminal. The help and the completion scripts are bat's own
/// (MIT), embedded from <c>Assets/</c> with LF line endings.</summary>
internal static class BatInformationTexts
{
    /// <summary>What <c>--version</c> prints.</summary>
    public const string Version = "bat 0.27.0 (a1a7917)\n";

    private static readonly Assembly ResourceAssembly = typeof(BatInformationTexts).Assembly;

    /// <summary>Gets what <c>--help</c> prints.</summary>
    public static string LongHelp => ReadResource("LongHelp.txt");

    /// <summary>Gets what <c>-h</c> prints.</summary>
    public static string ShortHelp => ReadResource("ShortHelp.txt");

    /// <summary>The Rust sample <c>--list-themes</c> shows in each theme (bat's assets/theme_preview.rs). The Windows
    /// build embeds it with CRLF line endings.</summary>
    /// <param name="windows">Whether this is Windows.</param>
    /// <returns>The sample.</returns>
    public static string ThemePreview(bool windows) => WithPlatformLineEndings(ReadResource("ThemePreview.txt"), windows);

    /// <summary>What <c>--completion</c> prints: the shell's script, then a line feed. The Windows build embeds the
    /// scripts with CRLF line endings, so on Windows each line of the script ends in CRLF.</summary>
    /// <param name="shell">The shell.</param>
    /// <param name="windows">Whether this is Windows.</param>
    /// <returns>The text.</returns>
    public static string Completion(BatCompletionShell shell, bool windows)
    {
        string script = ReadResource(shell switch
        {
            BatCompletionShell.Bash => "Completion.bash.txt",
            BatCompletionShell.Fish => "Completion.fish.txt",
            BatCompletionShell.PowerShell => "Completion.ps1.txt",
            _ => "Completion.zsh.txt",
        });
        return WithPlatformLineEndings(script, windows) + "\n";
    }

    private static string WithPlatformLineEndings(string text, bool windows) =>
        windows ? text.Replace("\n", "\r\n", StringComparison.Ordinal) : text;

    // A checkout may turn the resources' line endings into CRLF; the texts are LF.
    private static string ReadResource(string name)
    {
        using Stream stream = ResourceAssembly.GetManifestResourceStream("Snip.Bat.Assets." + name)!;
        using StreamReader reader = new(stream);
        return reader.ReadToEnd().Replace("\r", string.Empty, StringComparison.Ordinal);
    }
}
