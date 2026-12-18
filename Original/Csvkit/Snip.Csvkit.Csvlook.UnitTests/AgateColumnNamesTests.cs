using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.Csvlook.UnitTests;

/// <summary>agate 1.14.2's <c>letter_name</c> and <c>deduplicate</c> (agate/utils.py lines 210-291).</summary>
[TestClass]
public sealed class AgateColumnNamesTests
{
    [TestMethod]
    [DataRow(0, "a", DisplayName = "0 is a")]
    [DataRow(25, "z", DisplayName = "25 is z")]
    [DataRow(26, "aa", DisplayName = "26 is aa")]
    [DataRow(30, "ee", DisplayName = "30 is ee (the docstring)")]
    public void LetterName_Index_RepeatsTheLetter(int index, string expected)
    {
        Assert.AreEqual(expected, AgateColumnNames.LetterName(index));
    }

    [TestMethod]
    public void Deduplicate_NoneAndZeroFloat_UseLetterNames()
    {
        List<PythonWarning> warnings = [];

        IReadOnlyList<string> names = AgateColumnNames.Deduplicate([null, 0.0, "c"], warnings.Add);

        CollectionAssert.AreEqual(new[] { "a", "b", "c" }, names.ToArray());
        Assert.HasCount(2, warnings);
        Assert.AreEqual("Column 1 has no name. Using \"b\".", warnings[1].Message);
    }

    [TestMethod]
    public void Deduplicate_NonZeroFloat_RaisesValueError()
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => AgateColumnNames.Deduplicate([1.5], _ => { }));

        Assert.AreEqual("Column names must be strings or None.", error.Message);
    }
}
