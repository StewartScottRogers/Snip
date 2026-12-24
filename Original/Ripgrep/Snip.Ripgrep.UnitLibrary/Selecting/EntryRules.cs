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
            _ => IsSkippedByRules(parent.Match(name, isDirectory), types.Judge(path, isDirectory), IsHidden(name, hasHiddenAttribute)),
        };

    /// <summary>The rule that makes <see cref="IsSkipped"/> answer as it does, for <c>--debug</c>; null when no rule is about the entry.</summary>
    /// <param name="parent">The ignore rules of the directory it is in.</param>
    /// <param name="nameFile">Names the file of an ignore rule as rg does.</param>
    /// <param name="path">Its path, as the walk gives it.</param>
    /// <param name="name">Its name.</param>
    /// <param name="isDirectory">Whether it is a directory.</param>
    /// <param name="hasHiddenAttribute">Whether the file system marks it hidden, as Windows can.</param>
    public EntryDecision? Explain(IgnoreDirectory parent, Func<IgnoreRule, string> nameFile, string path, string name, bool isDirectory, bool hasHiddenAttribute)
    {
        if (overrides.Explain(path, isDirectory) is EntryDecision settled)
        {
            return settled;
        }

        EntryDecision? byFile = ExplainFile(parent.FindDecidingRule(name, isDirectory), nameFile);
        if (byFile is not null && byFile.IsSkipped)
        {
            return byFile;
        }

        // A type that keeps the entry is named rather than a line that does.
        return ExplainType(path, isDirectory) ?? byFile ?? ExplainHidden(IsHidden(name, hasHiddenAttribute));
    }

    private static bool IsHidden(string name, bool hasHiddenAttribute) => hasHiddenAttribute || name.StartsWith('.');

    private static EntryDecision? ExplainFile(IgnoreRule? rule, Func<IgnoreRule, string> nameFile) =>
        rule is null ? null : new EntryDecision(!rule.IsWhitelist, MatchText.ForIgnoreFile(rule.Glob, rule.IsWhitelist, nameFile(rule)));

    private EntryDecision? ExplainHidden(bool isHidden) =>
        isHidden && !includesHidden ? new EntryDecision(IsSkipped: true, MatchText.Hidden) : null;

    private EntryDecision? ExplainType(string path, bool isDirectory)
    {
        FileTypeVerdict verdict = types.Judge(path, isDirectory);
        if (verdict == FileTypeVerdict.NoOpinion)
        {
            return null;
        }

        string rule = types.FindDecidingType(path) is FileTypeDefinition type ? MatchText.ForType(type) : MatchText.NoType;
        return new EntryDecision(verdict == FileTypeVerdict.Rejected, rule);
    }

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
