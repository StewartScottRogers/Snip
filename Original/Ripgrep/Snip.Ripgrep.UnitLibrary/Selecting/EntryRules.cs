using Snip.Ignore;
using Snip.Ripgrep.Options.FileTypes;

namespace Snip.Ripgrep.Selecting;

/// <summary>
/// Decides which walked entries rg skips. A <c>-g</c> glob that matches settles it. Otherwise an ignore file or a file
/// type can reject the entry, and only then does being hidden skip it, unless an ignore file or a type keeps it.
/// </summary>
/// <param name="overrides">The <c>-g</c> and <c>--iglob</c> globs.</param>
/// <param name="types">The <c>-t</c> and <c>-T</c> selections.</param>
/// <param name="includesHidden">Whether hidden entries are searched (<c>--hidden</c>).</param>
internal sealed class EntryRules(OverrideGlobs overrides, FileTypeMatcher types, bool includesHidden)
{
    /// <summary>Whether rg skips the entry, and with a directory everything below it.</summary>
    /// <param name="parent">The ignore rules of the directory it is in.</param>
    /// <param name="path">Its path, as the walk gives it.</param>
    /// <param name="name">Its name.</param>
    /// <param name="isDirectory">Whether it is a directory.</param>
    /// <param name="hasHiddenAttribute">Whether the file system marks it hidden, as Windows can.</param>
    public bool IsSkipped(IgnoreDirectory parent, string path, string name, bool isDirectory, bool hasHiddenAttribute) =>
        overrides.Judge(path, isDirectory) switch
        {
            OverrideVerdict.Selected => false,
            OverrideVerdict.Rejected => true,
            _ => IsSkippedByRules(parent.Match(name, isDirectory), types.Judge(path, isDirectory), hasHiddenAttribute || name.StartsWith('.')),
        };

    private bool IsSkippedByRules(IgnoreMatch ignore, FileTypeVerdict type, bool isHidden)
    {
        if (ignore == IgnoreMatch.Ignored || type == FileTypeVerdict.Rejected)
        {
            return true;
        }

        bool isKept = ignore == IgnoreMatch.Whitelisted || type == FileTypeVerdict.Selected;
        return isHidden && !isKept && !includesHidden;
    }
}
