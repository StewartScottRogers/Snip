using Snip.Eza.Metadata;
using Snip.Eza.Render.Colours.Theme;
using Snip.Eza.Render.Grid;
using Snip.Eza.Render.Names;
using Snip.Eza.Settings;
using Snip.Eza.Tree;

namespace Snip.Eza.Listing;

/// <summary>
/// Adds what the long and tree views print about an entry besides its row. Measured on eza 0.23.5 (Linux):
/// <c>-M</c>/<c>--mounts</c> prints <c> [SOURCE (TYPE)]</c>, uncoloured, after the name of an entry a file system is mounted on,
/// and <c>-@</c>/<c>--extended</c> prints each extended attribute on a line of its own below the entry, drawn as a branch of a
/// tree before the entries below it, the branch painted <c>xx</c> and the attribute <c>xa</c>. A directory mounted on has its
/// name painted <c>mp</c> in every view.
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
            Entry = row.Entry with { Name = row.Entry.Name with { IsMountPoint = kind == EntryKind.Directory } },
            Suffix = settings.ShowsMounts ? $" [{mount.Source} ({mount.FileSystemType})]" : string.Empty,
        };
    }

    private IReadOnlyList<GridCell> AttributeLines(IReadOnlyList<ExtendedAttribute> attributes, string branches, bool hasEntriesBelow)
    {
        string indent = IndentBelow(branches);
        return
        [
            .. attributes.Select((attribute, index) => AttributeLine(
                indent + (index < attributes.Count - 1 || hasEntriesBelow ? EzaTreeWalker.MiddleBranch : EzaTreeWalker.LastBranch),
                ExtendedAttributeFormatter.Format(attribute))),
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

    private GridCell AttributeLine(string branch, string attribute)
    {
        AnsiStyle branchStyle = theme?["xx"] ?? AnsiStyle.Plain;
        AnsiStyle attributeStyle = theme?["xa"] ?? AnsiStyle.Plain;
        string text = branchStyle.Prefix + branch + AnsiStyle.Infix(branchStyle, attributeStyle) + attribute + AnsiStyle.Infix(attributeStyle, AnsiStyle.Plain);
        return new GridCell(text, NameWidth.Of(branch + attribute));
    }
}
