using Snip.Miller.Dsl.Parser;

namespace Snip.Miller.Dsl.Evaluator;

/// <summary>
/// Programs nested 5,000 deep run on a thread with a 256 KB stack. Each answer is the pinned mlr 6.24.0's
/// for the same program over <c>x=3</c>.
/// </summary>
[TestClass]
public sealed class DeeplyNestedProgramTests
{
    private const int Levels = 5000;

    [TestMethod]
    [DataRow("$y=", "(", "1", ")", "", "x=3,y=1", DisplayName = "parentheses")]
    [DataRow("$y=", "-", "1", "", "", "x=3,y=1", DisplayName = "unary operators")]
    [DataRow("$y=", "1**", "1", "", "", "x=3,y=1", DisplayName = "powers")]
    [DataRow("$y=", "1**-", "1", "", "", "x=3,y=1", DisplayName = "powers of a negative")]
    [DataRow("$y=", "false?1:", "2", "", "", "x=3,y=2", DisplayName = "ternaries in the last operand")]
    [DataRow("$y=", "true?", "2", ":1", "", "x=3,y=2", DisplayName = "ternaries in the middle operand")]
    [DataRow("if(false){$y=1}", "elif(false){$y=2}", "else{$y=3}", "", "", "x=3,y=3", DisplayName = "an elif chain")]
    [DataRow("", "if(true){", "$y=1", "}", "", "x=3,y=1", DisplayName = "if blocks")]
    [DataRow("", "true{", "$y=1", "}", "", "x=3,y=1", DisplayName = "pattern-action blocks")]
    [DataRow("$y={\"a\":", "{\"a\":", "1", "}", "}[\"b\"]", "x=3", DisplayName = "maps")]
    [DataRow("$y=[", "[", "1", "]", "][2]", "x=3", DisplayName = "arrays")]
    [DataRow("$y=", "abs(", "1", ")", "", "x=3,y=1", DisplayName = "function calls")]
    [DataRow("$y=", "$*[", "\"x\"", "]", "", "x=3,y=(error)", DisplayName = "an index inside an index")]
    [DataRow("$y=$z", "[1]", "", "", "", "x=3", DisplayName = "an index after an index")]
    [DataRow("@y", "[1]", "=1;", "", "$y=2", "x=3,y=2", DisplayName = "an indexed assignment")]
    [DataRow("@y", "[1]", "=1;unset @y", "[1]", ";$y=2", "x=3,y=2", DisplayName = "an indexed unset")]
    [DataRow("$y=1", "+1", "", "", "", "x=3,y=5001", DisplayName = "a chain of +")]
    [DataRow("$y=true", "&&true", "", "", "", "x=3,y=true", DisplayName = "a chain of &&")]
    [DataRow("$y=$z", "??$z", "??3", "", "", "x=3,y=3", DisplayName = "a chain of ??")]
    [DataRow("$y=1;f=", "func(a){return ", "1", "}", "", "x=3,y=1", DisplayName = "function literals")]
    public void Put_DeeplyNestedProgram_AnswersAsMlr(string start, string open, string middle, string close, string end, string expected)
    {
        (string output, string error, int exitCode) = RunOnSmallStack("put", start + Repeat(open) + middle + Repeat(close) + end);

        Assert.AreEqual(expected + "\n", output);
        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    [DataRow("func f(n) {return n<=0 ? 0 : 1+f(n-1)} $y=f(5000)", "x=3,y=5000", DisplayName = "a function")]
    [DataRow("func f(n) {if (n<=0) {return 0} return 1+f(n-1)} $y=f(5000)", "x=3,y=5000", DisplayName = "a function with an if block")]
    [DataRow("subr s(n) {if (n>0) {call s(n-1)}} call s(5000); $y=1", "x=3,y=1", DisplayName = "a subroutine")]
    public void Put_FunctionCallingItselfDeeply_AnswersAsMlr(string program, string expected)
    {
        (string output, string error, int exitCode) = RunOnSmallStack("put", program);

        Assert.AreEqual(expected + "\n", output);
        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Filter_DeeplyNestedCondition_AnswersAsMlr()
    {
        (string output, string error, int exitCode) = RunOnSmallStack("filter", Repeat("!") + "true");

        Assert.AreEqual("x=3\n", output);
        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void PrintParex_DeeplyNestedProgram_PrintsEveryLevel()
    {
        (string oneLine, _, _) = RunOnSmallStack("put", "$y=" + Repeat("-") + "1", "-D", "-X");
        (string multiLine, _, _) = RunOnSmallStack("put", "$y=" + string.Concat(Enumerable.Repeat("-", 1000)) + "1", "-d", "-X");

        Assert.AreEqual("(block (= $y " + Repeat("(- ") + "1" + Repeat(")") + "))\n\n", oneLine);
        Assert.Contains(new string(' ', 4004) + "(- 1)\n", multiLine);
    }

    [TestMethod]
    public void Warnings_DeeplyNestedLocal_WarnsAsMlr()
    {
        (_, string error, int exitCode) = RunOnSmallStack("put", "$y=" + Repeat("(") + "z" + Repeat(")"), "-w");

        Assert.AreEqual("Variable name z might not have been assigned yet at DSL expression line 1 column 5004.\n", error);
        Assert.AreEqual(0, exitCode);
    }

    private static string Repeat(string text) => string.Concat(Enumerable.Repeat(text, Levels));

    private static (string Output, string Error, int ExitCode) RunOnSmallStack(string verb, string program, params string[] flags) =>
        SmallStackThread.Run(() => DslRun.Run([verb, .. flags, program], "x=3\n"));
}
