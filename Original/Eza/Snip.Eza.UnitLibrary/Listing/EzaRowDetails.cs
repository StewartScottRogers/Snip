using Snip.Eza.Metadata;
using Snip.Eza.Render.Colours.Theme;
using Snip.Eza.Render.Grid;
using Snip.Eza.Render.Names;
using Snip.Eza.Settings;
using Snip.Eza.Tree;

namespace Snip.Eza.Listing;

/// <summary>
/// Adds what the long and tree views print about an entry besides its row. Measured on eza 0.23.5 (Linux):
/// <c>-M</c>/<c>--mounts</c> prints <c> [SOURCE (TYPE)]</c>, uncoloured, after the name (and target) of an entry a file system is mounted on,
/// and <c>-@</c>/<c>--extended</c> prints each extended attribute on a line of its own below the entry, drawn as a branch of a
/// tree before the entries below it, the branch painted <c>xx</c> and the attribute <c>xa</c>. A directory mounted on has its
/// name painted <c>mp</c> in every view, and so does one a link leads to where the link's target is shown. In a tree a directory that cannot be read has the reason in angle brackets as its only
/// child, painted <c>or</c>, on Linux and Windows. At a terminal the control characters of an attribute's name and of a
/// mount's source and type are written as escapes, which eza sends as they are (ADR-0415).
/// </summary>
/// <param name="settings">The run's settings.</param>
/// <param name="mounts">Finds the file system mounted on an entry.</param>
internal sealed class EzaRowDetails(EzaSettings settings, EzaMountPoints mounts)
{
    private const int BranchLength = 4;

    private readonly EzaTheme? theme = settings.Render.Colours?.Theme;

    /// <summary>Adds the details to a row.</summary>
    /// <param name="row">The row.</param>
    /// <param name="path">The entry's path.</param>
    /// <param name="branches">The branches drawn before the entry in a tree, empty elsewhere.</param>
    /// <param name="hasEntriesBelow">Whether a tree draws entries below this one.</param>
    /// <returns>The row with its details.</returns>
    public EzaRow AddTo(EzaRow row, string path, string branches = "", bool hasEntriesBelow = false)
    {
        EzaRow detailed = settings.ShowsExtendedAttributes
            ? row with { LinesBelow = AttributeLines(row.Entry.Metadata.ExtendedAttributes, branches, hasEntriesBelow) }
            : row;
        EntryKind kind = row.Entry.Metadata.Kind;
        MountPoint? mount = settings.ShowsMounts || theme is not null ? mounts.On(kind, path) : null;
        return mount is null ? detailed : detailed with
        {
            Entry = row.Entry with { Name = OnMountPoint(row.Entry.Name) },
            Suffix = settings.ShowsMounts ? $" [{Shown(mount.Source)} ({Shown(mount.FileSystemType)})]" : string.Empty,
        };
    }

    /// <summary>Adds the line a tree draws below a directory that could not be read, after its attributes.</summary>
    /// <param name="row">The directory's row, with its details.</param>
    /// <param name="branches">The branches drawn before the directory.</param>
    /// <param name="reason">Why it could not be read, such as <c>Permission denied (os error 13)</c>.</param>
    /// <returns>The row with the line.</returns>
    public EzaRow AddReadFailure(EzaRow row, string branches, string reason) =>
        row with { LinesBelow = [.. row.LinesBelow, LineBelow(IndentBelow(branches) + EzaTreeWalker.LastBranch, $"<{reason}>", "or")] };

    // Text eza writes as it is, but which a terminal could take for a command (ADR-0415).
    private string Shown(string text) => settings.Render.Names.OutputIsTerminal ? ControlCharacters.Escape(text, true) : text;

    // Measured: only a directory is painted as mounted on, and a link's target as the directory it is.
    private static EntryName OnMountPoint(EntryName name) => name with
    {
        IsMountPoint = name.Kind == EntryKind.Directory,
        LinkTarget = name.LinkTarget is { Kind: EntryKind.Directory } target ? target with { IsMountPoint = true } : name.LinkTarget,
    };

    private IReadOnlyList<GridCell> AttributeLines(IReadOnlyList<ExtendedAttribute> attributes, string branches, bool hasEntriesBelow)
    {
        string indent = IndentBelow(branches);
        return
        [
            .. attributes.Select((attribute, index) => LineBelow(
                indent + (index < attributes.Count - 1 || hasEntriesBelow ? EzaTreeWalker.MiddleBranch : EzaTreeWalker.LastBranch),
                ExtendedAttributeFormatter.Format(attribute with { Name = Shown(attribute.Name) }),
                "xa")),
        ];
    }

    private static string IndentBelow(string branches)
    {
        if (branches.Length == 0)
        {
            return branches;
        }

        bool last = branches.EndsWith(EzaTreeWalker.LastBranch, StringComparison.Ordinal);
        return branches[..^BranchLength] + (last ? EzaTreeWalker.EmptyIndent : EzaTreeWalker.ContinuingIndent);
    }

    private GridCell LineBelow(string branch, string text, string styleKey)
    {
        AnsiStyle branchStyle = theme?["xx"] ?? AnsiStyle.Plain;
        AnsiStyle textStyle = theme?[styleKey] ?? AnsiStyle.Plain;
        string painted = branchStyle.Prefix + branch + AnsiStyle.Infix(branchStyle, textStyle) + text + AnsiStyle.Infix(textStyle, AnsiStyle.Plain);
        return new GridCell(painted, NameWidth.Of(branch + text));
    }
}
