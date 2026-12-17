using System.Numerics;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Arguments.Common;

namespace Snip.Csvkit.Arguments.UnitTests.Common;

/// <summary>
/// Pins csvkit 2.2.0's <c>match_column_identifier</c> (<c>csvkit/cli.py</c> lines 487-512) and
/// <c>parse_column_identifiers</c> (lines 515-579), with <c>ColumnIdentifierError</c>'s texts read from them.
/// </summary>
[TestClass]
public sealed class ColumnIdentifiersTests
{
    private static readonly ColumnNames Names = new(["id", "name", "age"], isTuple: false);

    [TestMethod]
    [DataRow("name", 1, new[] { 1 })]
    [DataRow("2", 1, new[] { 1 })]
    [DataRow("2", 0, new[] { 2 })]
    [DataRow(" 2", 1, new[] { 1 })]
    [DataRow("1,3", 1, new[] { 0, 2 })]
    [DataRow("1,1", 1, new[] { 0, 0 })]
    [DataRow("2-3", 1, new[] { 1, 2 })]
    [DataRow("2:3", 1, new[] { 1, 2 })]
    [DataRow("1-2", 0, new[] { 1, 2 })]
    [DataRow("2-", 1, new[] { 1, 2 })]
    [DataRow("-2", 1, new[] { 0, 1 })]
    [DataRow(":", 1, new[] { 0, 1, 2 })]
    [DataRow("3-1", 1, new int[0])]
    [DataRow("", 1, new[] { 0, 1, 2 })]
    public void Parse_Identifiers_SelectsPositions(string identifiers, int offset, int[] expected)
    {
        IReadOnlyList<int> columns = ColumnIdentifiers.Parse(identifiers, Names, offset);

        CollectionAssert.AreEqual(expected, columns.ToArray());
    }

    [TestMethod]
    [DataRow(null, "age", new[] { 0, 1 })]
    [DataRow("1,2,3", "2", new[] { 0, 2 })]
    [DataRow(null, "2-3", new[] { 0 })]
    [DataRow(null, "2-", new[] { 0, 2 })]
    [DataRow(null, "unknown", new[] { 0, 1, 2 })]
    [DataRow("1,1,2", "1", new[] { 1 })]
    public void Parse_ExcludedIdentifiers_RemovesThem(string? identifiers, string excluded, int[] expected)
    {
        IReadOnlyList<int> columns = ColumnIdentifiers.Parse(identifiers, Names, 1, excluded);

        CollectionAssert.AreEqual(expected, columns.ToArray());
    }

    [TestMethod]
    public void Parse_NoColumnNames_IsEmpty()
    {
        IReadOnlyList<int> columns = ColumnIdentifiers.Parse("nope", new ColumnNames([], isTuple: false));

        Assert.IsEmpty(columns);
    }

    [TestMethod]
    [DataRow("nope", 1, "Column 'nope' is invalid. It is neither an integer nor a column name. Column names are: 'id', 'name', 'age'")]
    [DataRow("4", 1, "Column 4 is invalid. The last column is 'age' at index 3.")]
    [DataRow("3", 0, "Column 3 is invalid. The last column is 'age' at index 2.")]
    [DataRow("0", 1, "Column 0 is invalid. Columns are 1-based.")]
    [DataRow("2-9", 1, "Column 4 is invalid. The last column is 'age' at index 3.")]
    [DataRow("a-b", 1, "Invalid range %s. Ranges must be two integers separated by a - or : character.")]
    [DataRow("1-b", 1, "Invalid range %s. Ranges must be two integers separated by a - or : character.")]
    [DataRow("-5:2", 1, "Column -5 is invalid. Columns are 1-based.")]
    public void Parse_InvalidIdentifier_RaisesColumnIdentifierError(string identifiers, int offset, string message)
    {
        ColumnIdentifierException error = Assert.ThrowsExactly<ColumnIdentifierException>(() => ColumnIdentifiers.Parse(identifiers, Names, offset));

        Assert.AreEqual(message, error.Message);
        Assert.AreEqual("csvkit.exceptions.ColumnIdentifierError", error.TypeName);
    }

    [TestMethod]
    [DataRow("x-y", "Invalid range %s. Ranges must be two integers separated by a - or : character.")]
    [DataRow("2-9", "Column 4 is invalid. The last column is 'age' at index 3.")]
    public void Parse_InvalidExcludedRange_RaisesColumnIdentifierError(string excluded, string message)
    {
        ColumnIdentifierException error = Assert.ThrowsExactly<ColumnIdentifierException>(() => ColumnIdentifiers.Parse(null, Names, 1, excluded));

        Assert.AreEqual(message, error.Message);
    }

    [TestMethod]
    public void Match_DigitName_IsReadAsANumber()
    {
        ColumnNames names = new(["b", "3"], isTuple: false);

        ColumnIdentifierException error = Assert.ThrowsExactly<ColumnIdentifierException>(() => ColumnIdentifiers.Match(names, "3", 1));

        Assert.AreEqual("Column 3 is invalid. The last column is '3' at index 2.", error.Message);
    }

    [TestMethod]
    public void Match_SuperscriptDigitName_IsNeitherANameNorAnInteger()
    {
        ColumnNames names = new(["\u00B2"], isTuple: false);

        ColumnIdentifierException error = Assert.ThrowsExactly<ColumnIdentifierException>(() => ColumnIdentifiers.Match(names, "\u00B2", 1));

        Assert.AreEqual("Column '\u00B2' is invalid. It is neither an integer nor a column name. Column names are: '\u00B2'", error.Message);
    }

    [TestMethod]
    [DataRow("\u00BD", 0)]
    [DataRow("\u2469", 1)]
    public void Match_NonDigitNumberName_IsMatchedByName(string identifier, int expected)
    {
        ColumnNames names = new(["\u00BD", "\u2469"], isTuple: false);

        int position = ColumnIdentifiers.Match(names, identifier, 1);

        Assert.AreEqual(expected, position);
    }

    [TestMethod]
    public void Match_EmptyIdentifier_IsNeitherANameNorAnInteger()
    {
        ColumnIdentifierException error = Assert.ThrowsExactly<ColumnIdentifierException>(() => ColumnIdentifiers.Parse("1,,2", Names));

        Assert.AreEqual("Column '' is invalid. It is neither an integer nor a column name. Column names are: 'id', 'name', 'age'", error.Message);
    }

    [TestMethod]
    public void Match_OneDefaultHeader_QuotesTheTupleWithItsTrailingComma()
    {
        ColumnIdentifierException error = Assert.ThrowsExactly<ColumnIdentifierException>(() => ColumnIdentifiers.Match(DefaultHeaders.Make(1), "zz", 1));

        Assert.AreEqual("Column 'zz' is invalid. It is neither an integer nor a column name. Column names are: 'a',", error.Message);
    }

    [TestMethod]
    public void Match_NonStringNames_QuotesThemAsPythonDoes()
    {
        ColumnNames names = new([1.5, null, "it's"], isTuple: false);

        ColumnIdentifierException error = Assert.ThrowsExactly<ColumnIdentifierException>(() => ColumnIdentifiers.Match(names, "1.5", 1));

        Assert.AreEqual("Column '1.5' is invalid. It is neither an integer nor a column name. Column names are: 1.5, None, \"it's\"", error.Message);
    }

    [TestMethod]
    [DataRow(null, "None")]
    [DataRow(2.0, "2.0")]
    public void Match_OutOfRangeAfterNonStringName_NamesItAsStr(object? last, string expected)
    {
        ColumnNames names = new(["a", last], isTuple: false);

        ColumnIdentifierException error = Assert.ThrowsExactly<ColumnIdentifierException>(() => ColumnIdentifiers.Match(names, new BigInteger(3), 1));

        Assert.AreEqual($"Column 3 is invalid. The last column is '{expected}' at index 2.", error.Message);
    }

    [TestMethod]
    [DataRow(false, "list index out of range")]
    [DataRow(true, "tuple index out of range")]
    public void Match_NoColumns_RaisesIndexError(bool isTuple, string message)
    {
        ColumnNames names = new([], isTuple);

        PythonException error = Assert.ThrowsExactly<PythonException>(() => ColumnIdentifiers.Match(names, BigInteger.One, 1));

        Assert.AreEqual("IndexError", error.TypeName);
        Assert.AreEqual(message, error.Message);
    }

    [TestMethod]
    public void Members_NullArguments_Throw()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => ColumnIdentifiers.Match(null!, "a", 1));
        Assert.ThrowsExactly<ArgumentNullException>(() => ColumnIdentifiers.Match(Names, null!, 1));
        Assert.ThrowsExactly<ArgumentNullException>(() => ColumnIdentifiers.Match(null!, BigInteger.One, 1));
        Assert.ThrowsExactly<ArgumentNullException>(() => ColumnIdentifiers.Parse("a", null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => new ColumnNames(null!, false));
    }
}
