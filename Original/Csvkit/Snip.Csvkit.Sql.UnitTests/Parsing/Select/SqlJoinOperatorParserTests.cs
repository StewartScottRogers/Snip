using Snip.Csvkit.Sql.Ast.Statements;
using static Snip.Csvkit.Sql.UnitTests.Parsing.Select.SelectTrees;

namespace Snip.Csvkit.Sql.UnitTests.Parsing.Select;

/// <summary>
/// Join operators, from sqlite.org <c>syntax/join-operator.html</c> and <c>lang_select.html</c> section 2.2 (SQLite
/// 3.50.4). The page draws the usual spellings; which other word sequences SQLite takes, and its error for the rest,
/// were observed with the sqlite3 3.50.4 shell for every sequence of one to three join words (each row here is one of
/// them).
/// </summary>
[TestClass]
public sealed class SqlJoinOperatorParserTests
{
    [TestMethod]
    [DataRow("t, u", SqlJoinKind.Comma, false, DisplayName = "Comma")]
    [DataRow("t JOIN u", SqlJoinKind.Inner, false, DisplayName = "JOIN")]
    [DataRow("t INNER JOIN u", SqlJoinKind.Inner, false, DisplayName = "INNER JOIN")]
    [DataRow("t CROSS JOIN u", SqlJoinKind.Cross, false, DisplayName = "CROSS JOIN")]
    [DataRow("t LEFT JOIN u", SqlJoinKind.Left, false, DisplayName = "LEFT JOIN")]
    [DataRow("t LEFT OUTER JOIN u", SqlJoinKind.Left, false, DisplayName = "LEFT OUTER JOIN")]
    [DataRow("t RIGHT JOIN u", SqlJoinKind.Right, false, DisplayName = "RIGHT JOIN")]
    [DataRow("t RIGHT OUTER JOIN u", SqlJoinKind.Right, false, DisplayName = "RIGHT OUTER JOIN")]
    [DataRow("t FULL JOIN u", SqlJoinKind.Full, false, DisplayName = "FULL JOIN")]
    [DataRow("t FULL OUTER JOIN u", SqlJoinKind.Full, false, DisplayName = "FULL OUTER JOIN")]
    [DataRow("t NATURAL JOIN u", SqlJoinKind.Inner, true, DisplayName = "NATURAL JOIN")]
    [DataRow("t NATURAL INNER JOIN u", SqlJoinKind.Inner, true, DisplayName = "NATURAL INNER JOIN")]
    [DataRow("t NATURAL LEFT OUTER JOIN u", SqlJoinKind.Left, true, DisplayName = "NATURAL LEFT OUTER JOIN")]
    [DataRow("t NATURAL CROSS JOIN u", SqlJoinKind.Cross, true, DisplayName = "NATURAL CROSS JOIN (observed)")]
    [DataRow("t CROSS NATURAL JOIN u", SqlJoinKind.Cross, true, DisplayName = "CROSS NATURAL JOIN (observed)")]
    [DataRow("t LEFT RIGHT JOIN u", SqlJoinKind.Full, false, DisplayName = "LEFT RIGHT is FULL (observed)")]
    [DataRow("t LEFT LEFT JOIN u", SqlJoinKind.Left, false, DisplayName = "LEFT LEFT (observed)")]
    [DataRow("t OUTER LEFT JOIN u", SqlJoinKind.Left, false, DisplayName = "OUTER LEFT (observed)")]
    [DataRow("t natural natural join u", SqlJoinKind.Inner, true, DisplayName = "natural natural, lower case (observed)")]
    [DataRow("t CROSS INNER JOIN u", SqlJoinKind.Cross, false, DisplayName = "CROSS INNER (observed)")]
    public void Parse_JoinOperator_GivesTheKind(string from, SqlJoinKind kind, bool isNatural)
    {
        SqlTableSource? source = FromOf("SELECT * FROM " + from);

        Assert.AreEqual(new SqlJoinSource(Table("t"), kind, isNatural, Table("u"), null, []), source);
    }

    [TestMethod]
    [DataRow("t LEFT INNER JOIN u", "unknown join type: LEFT INNER", DisplayName = "Inner and outer (observed)")]
    [DataRow("t inner left join u", "unknown join type: inner left", DisplayName = "As written (observed)")]
    [DataRow("t OUTER JOIN u", "unknown join type: OUTER", DisplayName = "Outer without a side (observed)")]
    [DataRow("t NATURAL NATURAL OUTER JOIN u", "unknown join type: NATURAL NATURAL OUTER", DisplayName = "Three words, outer without a side (observed)")]
    [DataRow("t LEFT foo JOIN u", "unknown join type: LEFT foo", DisplayName = "A name (observed)")]
    [DataRow("t LEFT foo bar JOIN u", "unknown join type: LEFT foo bar", DisplayName = "Two names (observed)")]
    [DataRow("t LEFT 'x' JOIN u", "unknown join type: LEFT 'x'", DisplayName = "A string (observed)")]
    [DataRow("t LEFT \"x\" JOIN u", "unknown join type: LEFT \"x\"", DisplayName = "A quoted name (observed)")]
    [DataRow("t LEFT KEY JOIN u", "unknown join type: LEFT KEY", DisplayName = "Another name keyword (observed)")]
    [DataRow("t LEFT INNER JOIN u WHERE", "unknown join type: LEFT INNER", DisplayName = "Before a later syntax error (observed)")]
    [DataRow("t NATURAL LEFT OUTER INNER JOIN u", "near \"INNER\": syntax error", DisplayName = "A fourth word (observed)")]
    [DataRow("t LEFT", "incomplete input", DisplayName = "No JOIN (observed)")]
    [DataRow("t LEFT 1 JOIN u", "near \"1\": syntax error", DisplayName = "Not a word (observed)")]
    public void Parse_UnknownJoinType_IsSqlitesError(string from, string message)
    {
        string error = SelectErrorOf("SELECT * FROM " + from);

        Assert.AreEqual(message, error);
    }
}
