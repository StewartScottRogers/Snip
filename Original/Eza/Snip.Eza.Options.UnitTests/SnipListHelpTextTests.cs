using System.Text.RegularExpressions;

namespace Snip.Eza.Options;

/// <summary>Checks that <c>snip list --help</c>'s text covers <see cref="EzaOptionTable"/> exactly, on each platform.</summary>
[TestClass]
public sealed class SnipListHelpTextTests
{
    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void For_EitherPlatform_ListsEveryOptionOnceWithItsNamesAndValueAndNoOther(bool windowsRules)
    {
        string[] expected = [.. EzaOptionTable.For(windowsRules).Options.Select(spec => (spec.Short is char name ? $"-{name}, " : string.Empty) + spec.Display)];

        string[] listed = [.. Regex.Matches(SnipListHelpText.For(windowsRules), @"^ {2}(?:-\S, | {4})(--.+?)(?: {2,}.*)?$", RegexOptions.Multiline)
            .Select(match => Regex.Replace(match.Value.Trim(), " {2,}.*$", string.Empty))];

        CollectionAssert.AreEquivalent(expected, listed);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void For_EitherPlatform_MentionsNoLongNameTheTableLacks(bool windowsRules)
    {
        string[] known = [.. EzaOptionTable.For(windowsRules).Options.Select(spec => spec.Long)];

        string[] mentioned = [.. Regex.Matches(SnipListHelpText.For(windowsRules), "--([a-z][a-z-]*)").Select(match => match.Groups[1].Value)];

        CollectionAssert.IsSubsetOf(mentioned.Distinct().ToArray(), known);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void For_EitherPlatform_NamesEveryPossibleValue(bool windowsRules)
    {
        string text = SnipListHelpText.For(windowsRules);

        foreach (EzaOptionSpec spec in EzaOptionTable.For(windowsRules).Options.Where(spec => spec.ShownValues.Count > 0))
        {
            StringAssert.Contains(text, $"Values: {string.Join(", ", spec.ShownValues)}\n", spec.Long);
        }
    }

    [TestMethod]
    public void For_InodeSortField_IsNamedOffWindowsOnly()
    {
        StringAssert.Contains(SnipListHelpText.For(windowsRules: false), "created, inode, type");
        Assert.DoesNotContain("created, inode, type", SnipListHelpText.For(windowsRules: true));
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void For_EitherPlatform_FitsLinesOf110ColumnsWithoutTrailingSpaces(bool windowsRules)
    {
        foreach (string line in SnipListHelpText.For(windowsRules).Split('\n').Where(line => !line.Contains("Values: ", StringComparison.Ordinal)))
        {
            Assert.IsLessThanOrEqualTo(110, line.Length, line);
            Assert.AreEqual(line.TrimEnd(), line);
        }
    }
}
