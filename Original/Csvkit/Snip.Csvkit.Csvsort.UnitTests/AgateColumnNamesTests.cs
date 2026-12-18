namespace Snip.Csvkit.Csvsort.UnitTests;

/// <summary>agate 1.14.2's <c>letter_name</c> and <c>deduplicate</c> (<c>agate/utils.py</c> lines 210-292).</summary>
[TestClass]
public sealed class AgateColumnNamesTests
{
    [TestMethod]
    [DataRow(0, "a")]
    [DataRow(25, "z")]
    [DataRow(26, "aa")]
    [DataRow(30, "ee")]
    [DataRow(52, "aaa")]
    public void LetterName_Index_RepeatsTheLetter(int index, string expected)
    {
        string name = AgateColumnNames.LetterName(index);

        Assert.AreEqual(expected, name);
    }

    [TestMethod]
    public void Deduplicate_RepeatedNames_NumbersThemFromTwo()
    {
        List<string> warnings = [];

        IReadOnlyList<string> names = AgateColumnNames.Deduplicate(["abc", "abc", "cde", "abc"], warnings.Add);

        CollectionAssert.AreEqual(new[] { "abc", "abc_2", "cde", "abc_3" }, names.ToArray());
        Assert.HasCount(2, warnings);
        StringAssert.Contains(warnings[1], "Column name \"abc\" already exists in Table. Column will be renamed to \"abc_3\".");
    }

    [TestMethod]
    public void Deduplicate_NameEqualToALaterRename_RenamesTheRenameAgain()
    {
        IReadOnlyList<string> names = AgateColumnNames.Deduplicate(["a", "a", "a_2"], _ => { });

        CollectionAssert.AreEqual(new[] { "a", "a_2", "a_2_2" }, names.ToArray());
    }

    [TestMethod]
    public void Deduplicate_NullAndZeroNames_TakeLetterNames()
    {
        List<string> warnings = [];

        IReadOnlyList<string> names = AgateColumnNames.Deduplicate([null, 0.0, "c"], warnings.Add);

        CollectionAssert.AreEqual(new[] { "a", "b", "c" }, names.ToArray());
        StringAssert.Contains(warnings[0], "Column 0 has no name. Using \"a\".");
    }

    [TestMethod]
    public void Deduplicate_NameOfAnotherType_RaisesValueError()
    {
        Assert.ThrowsExactly<Agate.Csv.PythonException>(() => AgateColumnNames.Deduplicate([7], _ => { }));
    }

    [TestMethod]
    public void Deduplicate_NonZeroFloatName_RaisesValueError()
    {
        Agate.Csv.PythonException error = Assert.ThrowsExactly<Agate.Csv.PythonException>(() => AgateColumnNames.Deduplicate([1.5], _ => { }));

        Assert.AreEqual("ValueError", error.TypeName);
        Assert.AreEqual("Column names must be strings or None.", error.Message);
    }
}
