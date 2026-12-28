using System.Reflection;
using Snip.Bat.Options;

namespace Snip.Bat;

/// <summary>The texts bat 0.27.0 prints for <c>--version</c>, <c>--help</c>, <c>-h</c>, <c>--completion</c> and <c>cache --help</c>, and the config file it generates, as the
/// pinned binary printed them with standard output not a terminal. They are bat's own
/// (MIT), embedded from <c>Assets/</c> with LF line endings.</summary>
internal static class BatInformationTexts
{
    /// <summary>What <c>--version</c> prints.</summary>
    public const string Version = "bat 0.27.0 (a1a7917)\n";

    private static readonly Assembly ResourceAssembly = typeof(BatInformationTexts).Assembly;

    // What follows the last option where the cache subcommand is offered.
    private const string CacheNote = "\nYou can use 'bat cache' to customize syntaxes and themes. See 'bat cache --help' for more\ninformation\n";

    /// <summary>What <c>--help</c> prints.</summary>
    /// <param name="hasCacheSubcommand">Whether <c>cache</c> is a subcommand here: the text ends with a note on it.</param>
    /// <returns>The text.</returns>
    public static string LongHelp(bool hasCacheSubcommand)
    {
        string text = ReadResource("LongHelp.txt");
        return hasCacheSubcommand ? text : text.Replace(CacheNote, string.Empty, StringComparison.Ordinal);
    }

    /// <summary>Gets what <c>-h</c> prints.</summary>
    public static string ShortHelp => ReadResource("ShortHelp.txt");

    /// <summary>Gets the config file <c>--generate-config-file</c> writes.</summary>
    public static string DefaultConfig => ReadResource("DefaultConfig.txt");

    /// <summary>The help of the <c>cache</c> subcommand.</summary>
    /// <param name="shortHelp">Whether to give the short form.</param>
    /// <param name="command">The command as the usage line names it.</param>
    /// <returns>The text.</returns>
    public static string CacheHelp(bool shortHelp, string command) =>
        ReadResource(shortHelp ? "CacheShortHelp.txt" : "CacheLongHelp.txt").Replace("Usage: cache ", $"Usage: {command} ", StringComparison.Ordinal);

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
