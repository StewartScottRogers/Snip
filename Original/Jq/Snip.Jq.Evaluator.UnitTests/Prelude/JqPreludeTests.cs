using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Evaluator.UnitTests.Core;
using Snip.Jq.Evaluator.UnitTests.Engine;

namespace Snip.Jq.Evaluator.UnitTests.Prelude;

/// <summary>
/// How the builtin.jq prelude is bound: only the definitions whose calls resolve against the catalogue, before the
/// program's own definitions, which shadow them as in jq.
/// </summary>
[TestClass]
public sealed partial class JqPreludeTests
{
    [TestMethod]
    [DataRow("map(. + 1)", "[1,2]", "[2,3]")]
    [DataRow("[limit(2; .[])]", "[1,2,3]", "[1,2]")]
    [DataRow("[path(first(.a, .b))]", "null", "[[\"a\"]]")]
    public void Run_EmptyCatalogue_DefinitionsNeedingNoBuiltinWork(string program, string input, string expected)
    {
        string actual = JqProgramRunner.Run(program, input);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    public void Compile_EmptyCatalogue_DefinitionNeedingAMissingBuiltinIsNotDefined()
    {
        JqCompilation compilation = new JqCompiler(new JqBuiltinCatalogue()).Compile("sort_by(.)", []);

        Assert.AreEqual(
            "jq: error: sort_by/1 is not defined at <top-level>, line 1, column 1:\n    sort_by(.)\n    ^^^^^^^\njq: 1 compile error\n",
            compilation.RenderErrors("\n"));
    }

    [TestMethod]
    public void Run_ProgramDefinesAPreludeName_ProgramsDefinitionWins()
    {
        string actual = CoreProgramRunner.Run("def map(f): \"mine\"; map(.), sort_by(.)", "[2,1]");

        Assert.AreEqual("\"mine\"\n[1,2]", actual);
    }
}
