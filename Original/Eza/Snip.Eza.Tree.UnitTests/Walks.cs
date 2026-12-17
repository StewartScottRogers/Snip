using Snip.Eza.Sorting;

namespace Snip.Eza.Tree.UnitTests;

/// <summary>Builds walk options and draws walks as text, one name per line, as <c>eza -1</c> does without links' targets.</summary>
internal static class Walks
{
    public static EzaWalkOptions Options(int? level = null, bool follow = false, EzaFilterOptions? filter = null, bool reverse = false) =>
        new(new EzaEntryFilter(filter ?? new EzaFilterOptions(), windowsRules: false, _ => false), new EzaSortOptions { Field = SortField.Name, Reverse = reverse })
        {
            Level = level,
            FollowSymlinks = follow,
        };

    public static string Tree(IEzaDirectorySource source, EzaWalkOptions options, string argument = "r") =>
        Tree(new EzaTreeWalker(source, options).Walk(argument, FakeDirectorySource.Directory(argument)));

    public static string Tree(IEnumerable<TreeLine> lines) =>
        string.Join("\n", lines.Select(line => line.Branches + (line.Depth == 0 ? line.Path : line.Entry.Name)));

    public static string Recursion(IEzaDirectorySource source, EzaWalkOptions options, string argument = "r", bool headsArgument = false, bool followsOutput = false) =>
        string.Join("\n", EzaRecursionLayout.Lines(new EzaRecursionWalker(source, options).Walk(argument), headsArgument, followsOutput, entry => entry.Name));
}
