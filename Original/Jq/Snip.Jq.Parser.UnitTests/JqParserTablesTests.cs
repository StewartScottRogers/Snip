namespace Snip.Jq.Parser.UnitTests;

/// <summary>
/// Checks the parser's tables and numbers against the grammar they are derived from.
/// </summary>
[TestClass]
public sealed class JqParserTablesTests
{
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    public void JqParserTables_AreThoseTheGrammarDerives()
    {
        DerivedParserTables derived = new(new Grammar(JqGrammar.Tokens, JqGrammar.Precedences, JqGrammar.Rules));
        if (!JqParserTables.ActionRows.SequenceEqual([.. derived.ActionRows.SelectMany(row => row)]))
        {
            TestContext.WriteLine(derived.ToSource());
        }

        CollectionAssert.AreEqual(derived.ActionRowOfState, JqParserTables.ActionRowOfState.ToArray());
        CollectionAssert.AreEqual(derived.ActionRows.SelectMany(row => row).ToArray(), JqParserTables.ActionRows.ToArray());
        CollectionAssert.AreEqual(derived.GotoRowOfState, JqParserTables.GotoRowOfState.ToArray());
        CollectionAssert.AreEqual(derived.GotoRows.SelectMany(row => row).ToArray(), JqParserTables.GotoRows.ToArray());
        CollectionAssert.AreEqual(derived.RuleLeft, JqParserTables.RuleLeft.ToArray());
        CollectionAssert.AreEqual(derived.RuleLength, JqParserTables.RuleLength.ToArray());
    }

    [TestMethod]
    public void JqTerminals_AreNumberedAndNamedAsTheGrammarDeclaresThem()
    {
        for (int terminal = 0; terminal < JqGrammar.Tokens.Length; terminal++)
        {
            Assert.AreEqual(JqGrammar.Tokens[terminal], JqTerminals.NameOf(terminal));
        }
    }
}
