namespace Snip.Miller.Dsl.Parser;

/// <summary>
/// Programs nested 5,000 deep, which the pinned mlr 6.24.0 all accepts, parsed, checked and printed on a thread
/// with a 256 KB stack. What they evaluate to is pinned in <c>Snip.Miller.Dsl.Evaluator.UnitTests</c>.
/// </summary>
[TestClass]
public sealed class DeeplyNestedProgramTests
{
    private const int Levels = 5000;

    [TestMethod]
    [DataRow("$y=", "(", "1", ")", DisplayName = "parentheses")]
    [DataRow("$y=", "-", "1", "", DisplayName = "unary operators")]
    [DataRow("$y=", "1**", "1", "", DisplayName = "powers")]
    [DataRow("$y=", "1**-", "1", "", DisplayName = "powers of a negative")]
    [DataRow("$y=", "true?1:", "2", "", DisplayName = "ternaries in the last operand")]
    [DataRow("$y=", "true?", "2", ":1", DisplayName = "ternaries in the middle operand")]
    [DataRow("$y=", "{\"a\":", "1", "}", DisplayName = "maps")]
    [DataRow("$y=", "[", "1", "]", DisplayName = "arrays")]
    [DataRow("$y=", "abs(", "1", ")", DisplayName = "function calls")]
    [DataRow("$y=", "$*[", "1", "]", DisplayName = "indices")]
    [DataRow("$y=1", "+1", "", "", DisplayName = "a left-associative chain")]
    [DataRow("", "if(true){", "$y=1", "}", DisplayName = "if blocks")]
    [DataRow("", "true{", "$y=1", "}", DisplayName = "pattern-action blocks")]
    [DataRow("f=", "func(a){return ", "1", "}", DisplayName = "function literals")]
    public void ParseAndValidate_DeeplyNestedProgram_GivesATreeThatDeep(string start, string open, string middle, string close)
    {
        string program = start + Repeat(open) + middle + Repeat(close);

        DslNode root = SmallStackThread.Run(() =>
        {
            DslNode parsed = DslParser.Parse(program);
            DslProgramValidator.Validate(parsed, DslProgramKind.Put);
            return parsed;
        });

        Assert.IsGreaterThan(Levels, DepthOf(root));
    }

    [TestMethod]
    public void Parse_UnclosedParentheses_GivesMlrsParseError()
    {
        DslParseException exception = SmallStackThread.Run(() =>
            Assert.ThrowsExactly<DslParseException>(() => DslParser.Parse("$y=" + Repeat("("))));

        Assert.AreEqual("mlr: parse error: unexpected EOF (\"\")", exception.ErrorLine);
    }

    [TestMethod]
    public void Print_DeepTree_PrintsEveryLevel()
    {
        const int levels = 2000;
        string printed = SmallStackThread.Run(() => DslSyntaxTreePrinter.Print(DslParser.Parse(string.Concat(Enumerable.Repeat("-", levels)) + "1")));

        string[] lines = printed.Split('\n');
        Assert.AreEqual(new string(' ', 4 * (levels + 1)) + "\"-\" [tt:op_minus] [nt:Operator]", lines[levels + 1]);
        Assert.AreEqual(new string(' ', 4 * (levels + 2)) + "\"1\" [tt:int_literal] [nt:int_literal]", lines[levels + 2]);
    }

    private static string Repeat(string text) => string.Concat(Enumerable.Repeat(text, Levels));

    private static int DepthOf(DslNode root)
    {
        int depth = 0;
        for (List<DslNode> level = [root]; level.Count > 0; level = [.. level.SelectMany(node => node.Children)])
        {
            depth++;
        }

        return depth;
    }
}
