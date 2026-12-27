using System.Text;
using Snip.Eza.Git.Repos;
using Snip.Eza.Git.Status;
using Snip.Eza.Render.Colours.Environment;
using Snip.Eza.Render.Colours.Theme;
using Snip.Eza.Render.Grid;
using Snip.Eza.Render.Names;

namespace Snip.Eza.Listing;

/// <summary>
/// Paints the <c>--git</c> and <c>--git-repos</c> cells, measured on eza 0.23.5 by setting each colour key apart. A status
/// letter is <c>ga</c> (N), <c>gm</c> (M), <c>gd</c> (D), <c>gt</c> (T), <c>gi</c> (I) or <c>gc</c> (U), and its two letters
/// run into each other's style; a clean repository is <c>Gc</c>, a changed one <c>Gd</c>, the branch <c>main</c> or
/// <c>master</c> <c>Gm</c> and any other, or a detached HEAD, <c>Go</c>. Every <c>-</c> is <c>xx</c>.
/// </summary>
/// <param name="colours">The colours, or <see langword="null"/> when colouring is off.</param>
/// <param name="outputIsTerminal">Whether standard output is a terminal, where a branch's C1 controls are written as escapes.</param>
internal sealed class EzaGitCells(ColourScheme? colours, bool outputIsTerminal = false)
{
    private const string PunctuationKey = "xx";

    // The styles eza gives these keys when no variable sets them; EzaTheme leaves them plain.
    private static readonly Dictionary<string, AnsiStyle> DefaultStyles = new(StringComparer.Ordinal)
    {
        ["ga"] = new AnsiStyle(AnsiAttributes.None, "32"),
        ["gm"] = new AnsiStyle(AnsiAttributes.None, "34"),
        ["gd"] = new AnsiStyle(AnsiAttributes.None, "31"),
        ["gt"] = new AnsiStyle(AnsiAttributes.None, "35"),
        ["gi"] = new AnsiStyle(AnsiAttributes.Dimmed),
        ["gc"] = new AnsiStyle(AnsiAttributes.None, "31"),
        ["Gm"] = new AnsiStyle(AnsiAttributes.None, "32"),
        ["Go"] = new AnsiStyle(AnsiAttributes.None, "33"),
        ["Gc"] = new AnsiStyle(AnsiAttributes.None, "32"),
        ["Gd"] = new AnsiStyle(AnsiAttributes.Bold, "33"),
    };

    private static readonly Dictionary<GitStatusCode, string> StatusKeys = new()
    {
        [GitStatusCode.Unmodified] = PunctuationKey,
        [GitStatusCode.Conflicted] = "gc",
        [GitStatusCode.TypeChange] = "gt",
        [GitStatusCode.Deleted] = "gd",
        [GitStatusCode.Modified] = "gm",
        [GitStatusCode.New] = "ga",
        [GitStatusCode.Ignored] = "gi",
    };

    private static readonly Dictionary<GitRepositoryState, string> StateKeys = new()
    {
        [GitRepositoryState.NotRepository] = PunctuationKey,
        [GitRepositoryState.Clean] = "Gc",
        [GitRepositoryState.Changed] = "Gd",
    };

    private static readonly Dictionary<GitRepositoryBranchKind, string> BranchKeys = new()
    {
        [GitRepositoryBranchKind.None] = PunctuationKey,
        [GitRepositoryBranchKind.MainOrMaster] = "Gm",
        [GitRepositoryBranchKind.Other] = "Go",
        [GitRepositoryBranchKind.Detached] = "Go",
    };

    /// <summary>Paints a <c>--git</c> cell.</summary>
    /// <param name="status">The entry's status.</param>
    /// <returns>The cell, two characters wide.</returns>
    public GridCell Status(GitStatus status)
    {
        AnsiStyle staged = StyleOf(StatusKeys[status.Staged]);
        AnsiStyle unstaged = StyleOf(StatusKeys[status.Unstaged]);
        string text = new StringBuilder(staged.Prefix)
            .Append(GitStatus.Letter(status.Staged))
            .Append(AnsiStyle.Infix(staged, unstaged))
            .Append(GitStatus.Letter(status.Unstaged))
            .Append(AnsiStyle.Infix(unstaged, AnsiStyle.Plain))
            .ToString();
        return new GridCell(text, status.Text.Length);
    }

    /// <summary>Paints a <c>--git-repos</c> cell: the repository's state and its branch.</summary>
    /// <param name="summary">The entry's summary.</param>
    /// <returns>The cell.</returns>
    public GridCell StateAndBranch(GitRepositorySummary summary)
    {
        GridCell branch = Branch(summary);
        string state = StyleOf(StateKeys[summary.State]).Paint(summary.StateText);
        return new GridCell(state + " " + branch.Text, summary.StateText.Length + 1 + branch.DisplayWidth);
    }

    /// <summary>Paints a directory's <c>--git-repos-no-status</c> cell: its branch alone.</summary>
    /// <param name="summary">The directory's summary.</param>
    /// <returns>The cell.</returns>
    public GridCell Branch(GitRepositorySummary summary)
    {
        // git takes a C1 control in a branch name; a terminal can take it for a command (ADR-0415).
        string branch = outputIsTerminal ? ControlCharacters.Escape(summary.BranchText, true) : summary.BranchText;
        return new GridCell(StyleOf(BranchKeys[summary.BranchKind]).Paint(branch), NameWidth.Of(branch));
    }

    private AnsiStyle StyleOf(string key)
    {
        if (colours is null)
        {
            return AnsiStyle.Plain;
        }

        return colours.SetsKey(key) ? colours.Theme[key] : DefaultStyles.GetValueOrDefault(key) ?? colours.Theme[key];
    }
}
