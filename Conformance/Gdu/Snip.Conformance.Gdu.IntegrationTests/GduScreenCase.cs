using Snip.Fzf.Terminal.Model;

namespace Snip.Conformance.Gdu;

/// <summary>What <see cref="GduScreens"/> gives the pinned gdu and <c>snip disk</c> alike.</summary>
/// <param name="Tree">The files; both programs run in its root.</param>
/// <param name="Arguments">The options and roots, without <c>disk</c>.</param>
internal sealed record GduScreenCase(FixtureTreeBuilder Tree, params string[] Arguments)
{
    /// <summary>The text of a config file that disables deleting, viewing and starting programs.</summary>
    public const string KeysTurnedOff = "no-delete: true\nno-view-file: true\nno-spawn-shell: true\n";

    /// <summary>The text of a config file that disables deleting and viewing, for a case with <see cref="HasStandInShell"/>.</summary>
    public const string OnlyLaunchingTurnedOn = "no-delete: true\nno-view-file: true\n";

    /// <summary>Gets a value indicating whether both get <see cref="StandInShell"/> as their shell, which <see cref="GduScreens.RunShellAsync"/> needs.</summary>
    public bool HasStandInShell { get; init; }

    /// <summary>
    /// Gets the name of an export to write in the tree's root before both programs start, or null for none. It names the tree's
    /// directory <c>t</c> by its absolute path, as gdu's exports do, and lists one file there that the disk does not have,
    /// <c>exported-only.txt</c>.
    /// </summary>
    public string? ExportOfTree { get; init; }

    /// <summary>Gets the terminal's size; <see cref="GduScreens.StandardSize"/> by default.</summary>
    public TerminalSize Size { get; init; } = new(Columns: 80, Rows: 24);

    /// <summary>Gets the text of the config file, by default one that disables deleting, viewing and starting programs.</summary>
    public string Configuration { get; init; } = KeysTurnedOff;
}
