using System.Numerics;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.UnitTests.Table;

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
        using StringWriter error = new();

        IReadOnlyList<string> names = AgateColumnNames.Deduplicate(["abc", "abc", "cde", "abc"], new AgateWarnings(error, false));

        CollectionAssert.AreEqual(new[] { "abc", "abc_2", "cde", "abc_3" }, names.ToArray());
        Assert.AreEqual(
            "agate/utils.py:288: DuplicateColumnWarning: Column name \"abc\" already exists in Table. Column will be renamed to \"abc_2\".\n  warn_duplicate_column(new_value, final_value)\n"
            + "agate/utils.py:288: DuplicateColumnWarning: Column name \"abc\" already exists in Table. Column will be renamed to \"abc_3\".\n  warn_duplicate_column(new_value, final_value)\n",
            error.ToString());
    }

    [TestMethod]
    public void Deduplicate_NameEqualToALaterRename_RenamesTheRenameAgain()
    {
        IReadOnlyList<string> names = AgateColumnNames.Deduplicate(["a", "a", "a_2"], new AgateWarnings(TextWriter.Null, false));

        CollectionAssert.AreEqual(new[] { "a", "a_2", "a_2_2" }, names.ToArray());
    }

    [TestMethod]
    public void Deduplicate_FalseNames_TakeLetterNames()
    {
        using StringWriter error = new();

        IReadOnlyList<string> names = AgateColumnNames.Deduplicate([null, 0.0, "c", "", false, BigInteger.Zero, PythonDecimal.Parse("0.00")], new AgateWarnings(error, false));

        CollectionAssert.AreEqual(new[] { "a", "b", "c", "d", "e", "f", "g" }, names.ToArray());
        StringAssert.StartsWith(error.ToString(), "agate/utils.py:272: UnnamedColumnWarning: Column 0 has no name. Using \"a\".\n  warn_unnamed_column(i, new_value)\n");
    }

    [TestMethod]
    [DataRow(7)]
    [DataRow(1.5)]
    [DataRow(true)]
    public void Deduplicate_TrueNameThatIsNotAString_RaisesValueError(object name)
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => AgateColumnNames.Deduplicate([name], new AgateWarnings(TextWriter.Null, false)));

        Assert.AreEqual("ValueError", error.TypeName);
        Assert.AreEqual("Column names must be strings or None.", error.Message);
    }

    [TestMethod]
    public void IsTrue_OtherValues_AreTrue()
    {
        Assert.IsTrue(AgateColumnNames.IsTrue(BigInteger.One));
        Assert.IsTrue(AgateColumnNames.IsTrue(PythonDecimal.Parse("NaN")));
        Assert.IsTrue(AgateColumnNames.IsTrue(PythonDecimal.Parse("0.1")));
        Assert.IsTrue(AgateColumnNames.IsTrue(new PythonDate(new DateOnly(2020, 1, 1))));
    }

    [TestMethod]
    [DataRow(new string[0], "()")]
    [DataRow(new[] { "a" }, "('a',)")]
    [DataRow(new[] { "a", "b" }, "('a', 'b')")]
    public void TupleStr_Names_WritesPythonsTuple(string[] names, string expected)
    {
        Assert.AreEqual(expected, AgateColumnNames.TupleStr(names));
    }
}
