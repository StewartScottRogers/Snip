using System.Text;
using Snip.Conformance.PseudoTerminal;
using Snip.Fzf.Terminal.Model;

namespace Snip.Conformance.Fzf.Interactive;

/// <summary>One run of the interactive finder, which <see cref="FzfFinderComparer"/> gives to fzf and to <c>snip fuzzy</c> alike.</summary>
/// <param name="arguments">The finder's own arguments, without <c>fuzzy</c>.</param>
internal sealed class FzfFinderCase(params string[] arguments)
{
    /// <summary>The size most cases use, that of a default terminal.</summary>
    public static readonly TerminalSize StandardSize = new(Columns: 80, Rows: 24);

    /// <summary>A size that leaves the list eight rows.</summary>
    public static readonly TerminalSize SmallSize = new(Columns: 40, Rows: 10);

    // The input Fzf.md was measured on; none of it names a real file.
    private static readonly byte[] FiveCandidates =
        Encoding.ASCII.GetBytes("src/main.rs\nsrc/sub/lib.rs\ndocs/readme.md\ndata.json\nMain.go\n");

    /// <summary>Gets the finder's own arguments.</summary>
    public IReadOnlyList<string> Arguments => arguments;

    /// <summary>Gets the terminal's size; <see cref="StandardSize"/> by default.</summary>
    public TerminalSize Size { get; init; } = StandardSize;

    /// <summary>Gets what the finder reads from standard input; the five candidates of Fzf.md by default.</summary>
    public ReadOnlyMemory<byte> Candidates { get; init; } = FiveCandidates;

    /// <summary>
    /// Gets what follows <see cref="Candidates"/> on standard input once the script creates the file
    /// <see cref="FzfFinderComparer.LateCandidatesSignal"/>; null, the default, when the input ends with them.
    /// </summary>
    public ReadOnlyMemory<byte>? LateCandidates { get; init; }

    /// <summary>Gets the environment variables both get beside those <see cref="PtyDriver"/> sets; none by default.</summary>
    public IReadOnlyDictionary<string, string?> Environment { get; init; } = new Dictionary<string, string?>();

    /// <summary>Gets a value indicating whether both are started with <c>SIGCHLD</c> ignored (ADR-0417). False by default.</summary>
    public bool StartsWithChildExitSignalIgnored { get; init; }

    /// <summary>
    /// Gets a value indicating whether the script ends with the finder still open, and it is then killed: the way to
    /// compare a <c>--height</c> screen, which the finder erases when it exits. False by default.
    /// </summary>
    public bool EndsWhileOpen { get; init; }
}
