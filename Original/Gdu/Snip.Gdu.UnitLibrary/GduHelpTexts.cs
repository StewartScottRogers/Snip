using System.Globalization;

namespace Snip.Gdu;

/// <summary>
/// The texts gdu 6.0.0's cobra commands print, measured from the pinned binary and embedded under
/// <c>Assets/</c>: the help of <c>gdu</c>, <c>gdu help</c>, <c>gdu completion</c> and each shell's
/// completion command, and each shell's completion script.
/// </summary>
internal static class GduHelpTexts
{
    /// <summary>The shells <c>gdu completion</c> writes a script for.</summary>
    public static IReadOnlyList<string> Shells { get; } = ["bash", "fish", "powershell", "zsh"];

    /// <summary>gdu's root help (<c>gdu --help</c>, <c>gdu help</c>), naming the machine's processor count as <c>--max-cores</c>'s cap.</summary>
    /// <param name="processorCount">The machine's processor count (Go's <c>runtime.NumCPU</c>).</param>
    public static string Root(int processorCount) =>
        Read("Help.gdu.txt").Replace("%CORES%", processorCount.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal);

    /// <summary>The help of the <c>help</c> command.</summary>
    public static string Help => Read("Help.help.txt");

    /// <summary>The help of the <c>completion</c> command.</summary>
    public static string Completion => Read("Help.completion.txt");

    /// <summary>The help of <c>completion &lt;shell&gt;</c>.</summary>
    /// <param name="shell">One of <see cref="Shells"/>.</param>
    public static string Shell(string shell) => Read($"Help.{shell}.txt");

    /// <summary>
    /// The completion script for <paramref name="shell"/>; without descriptions it asks
    /// <c>__completeNoDesc</c> instead of <c>__complete</c>, the one line cobra changes.
    /// </summary>
    /// <param name="shell">One of <see cref="Shells"/>.</param>
    /// <param name="withDescriptions">False under <c>--no-descriptions</c>.</param>
    public static string Script(string shell, bool withDescriptions)
    {
        string script = Read($"Completion.{shell}.txt");
        if (withDescriptions)
        {
            return script;
        }

        const string Request = " __complete ";
        int at = script.IndexOf(Request, StringComparison.Ordinal);
        return string.Concat(script.AsSpan(0, at), " __completeNoDesc ", script.AsSpan(at + Request.Length));
    }

    // A checkout may turn the assets' line feeds into CRLF; gdu prints line feeds only.
    private static string Read(string name)
    {
        using Stream stream = typeof(GduHelpTexts).Assembly.GetManifestResourceStream("Snip.Gdu.Assets." + name)!;
        using StreamReader reader = new(stream);
        return reader.ReadToEnd().Replace("\r\n", "\n", StringComparison.Ordinal);
    }
}
