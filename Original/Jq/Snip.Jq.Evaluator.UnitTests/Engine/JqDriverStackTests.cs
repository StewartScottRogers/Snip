using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Evaluator.UnitTests.Core;

namespace Snip.Jq.Evaluator.UnitTests.Engine;

/// <summary>
/// Recursion outside tail position runs on the heap (ADR-0412): each program runs on a thread with .NET's default stack
/// size, which overflowed at 1,000 to 1,500 levels before, and gives the output measured from jq-1.8.2
/// (<c>jq -nc PROGRAM</c>, BL-302). There is one program for each kind of node that consumes a sub-generator's outputs.
/// </summary>
[TestClass]
public sealed class JqDriverStackTests
{
    [TestMethod]
    [DataRow("def f: if . == 0 then 0 else (. - 1 | f) + 1 end; 1000000 | f", "1000000")]
    [DataRow("def f: if . == 0 then [] else [. - 1 | f] end; 100000 | f | length", "1")]
    public void Run_AMillionOperandsOrAHundredThousandArraysDeep_GivesJqsOutputOnADefaultStack(string program, string expected)
    {
        string actual = DefaultStackRunner.Run(program);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    [DataRow("def f: if . == 0 then 0 else -(. - 1 | f) end; 20000 | f", "0")]
    [DataRow("def f: if . == 0 then 0 else (. - 1 | f) | . + 1 end; 20000 | f", "20000")]
    [DataRow("def f: if . == 0 then 0 else (. - 1 | f) as $x | $x + 1 end; 20000 | f", "20000")]
    [DataRow("def f: if . == 0 then true else if (. - 1 | f) then true else false end end; 20000 | f", "true")]
    [DataRow("def f: if . == 0 then true else (. - 1 | f) and true end; 20000 | f", "true")]
    [DataRow("def f: if . == 0 then false else (. - 1 | f) or false end; 20000 | f", "false")]
    [DataRow("def f: if . == 0 then 3 else (. - 1 | f) // 1 end; 20000 | f", "3")]
    [DataRow("def f: if . == 0 then {} else {a: (. - 1 | f)} end; 20000 | f | length", "1")]
    [DataRow("def f: if . == 0 then \"\" else \"\\(. - 1 | f)\" end; 20000 | f", "\"\"")]
    [DataRow("def f: if . == 0 then 0 else reduce (. - 1 | f) as $x (1; . + $x) end; 20000 | f", "20000")]
    [DataRow("def f: if . == 0 then 0 else reduce 1 as $x (.; . - 1 | f) end; 20000 | f", "0")]
    [DataRow("def f: if . == 0 then 0 else foreach (. - 1 | f) as $x (1; . + $x) end; 20000 | f", "20000")]
    [DataRow("def f: if . == 0 then 0 else last(. - 1 | f) + 1 end; 20000 | f", "20000")]
    [DataRow("def f: if . == 0 then 0 else first(. - 1 | f) + 1 end; 20000 | f", "20000")]
    [DataRow("def f: if . == 0 then 0 else [limit(1; . - 1 | f)][0] + 1 end; 20000 | f", "20000")]
    [DataRow("def f: if . == 0 then 0 else (. - 1 | try f catch 9) + 1 end; 20000 | f", "20000")]
    [DataRow("def f: if . == 0 then 0 else ([.] | .[0] |= (. - 1 | f)) | .[0] end; 20000 | f", "0")]
    [DataRow("def f: if . == 0 then 0 else [.] | (.[0] = (.[0] - 1 | f)) | .[0] end; 20000 | f", "0")]
    [DataRow("def f($n): if $n == 0 then 0 else f($n - 1) + 1 end; f(20000)", "20000")]
    [DataRow("def g($x): $x; def f: if . == 0 then 0 else g(. - 1 | f) end; 20000 | f", "0")]
    [DataRow("def f: if . == 0 then 0 else ([5] | .[1 - 1:(1 | . + 0)] | .[0]) + ([[0]] | .[0][0]) + (. - 1 | f) end; 10 | f", "50")]
    [DataRow("def f: if . == 0 then error(\"deep\") else (. - 1 | f) + 1 end; try (20000 | f) catch .", "\"deep\"")]
    [DataRow("def f: if . == 0 then 1, 2 else (. - 1 | f) + 1 end; [20000 | f]", "[20001,20002]")]
    [DataRow("def f: if . == 0 then 1, 2 else (. - 1 | f) + 1 end; [20000 | first(f)]", "[20001]")]
    [DataRow("def f: if . == 0 then 1, 2 else (. - 1 | f) + 1 end; try (20000 | f | error) catch .", "20001")]
    [DataRow("def f: if . == 0 then ([1] | . as [$a] ?// $a | $a) else (. - 1 | f) | . end; [20000 | f | if . == 1 then error(\"x\") else . end]", "[[1]]")]
    [DataRow("label $out | def f: if . == 0 then break $out else (. - 1 | f) + 1 end; 1, (20000 | f), 2", "1")]
    [DataRow("def f: if . == null then . else (.a | f) | . end; reduce range(20000) as $_ (null; {a: .}) | path(f) | length", "20000")]
    [DataRow("def f: if .a == null then . else (.a | f) end; reduce range(20000) as $_ (null; {a: .}) | path(f) | length", "19999")]
    [DataRow("def f: if . == 0 then 0 else getpath([]) | . - 1 | f end; path(5 | empty), (20000 | f)", "0")]
    [DataRow("[limit(5; def f: 1, (f | . + 1); f)]", "[1,2,3,4,5]")]
    [DataRow("[limit(6; def f: (1, 2) | (., f); f)]", "[1,1,1,1,1,1]")]
    public void Run_TwentyThousandLevelsThroughANode_GivesJqsOutputOnADefaultStack(string program, string expected)
    {
        string actual = DefaultStackRunner.Run(program);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    [DataRow("reduce range(50000) as $i (0; [.]) | [..] | length", "50001")]
    [DataRow("reduce range(2000) as $i (0; [.]) | [path(..)] | length", "2001")]
    [DataRow("[[1, [2]], {\"a\": [3]}] | [..]", "[[[1,[2]],{\"a\":[3]}],[1,[2]],1,[2],2,{\"a\":[3]},[3],3]")]
    public void Run_RecurseThroughADeepValue_GivesJqsOutputOnADefaultStack(string program, string expected)
    {
        string actual = DefaultStackRunner.Run(program);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    [DataRow("def f: 1 + f; f")]
    [DataRow("def f: f, 1; f")]
    [DataRow("def f: f | 1; f")]
    [DataRow("def f: [f]; f")]
    [DataRow("def f: {a: f}; f")]
    [DataRow("def f: reduce f as $x (0; 1); f")]
    [DataRow("path(def f: f | .a; f)")]
    [DataRow("try (def f: 1 + f; f) catch 5")]
    public void Run_EndlessNonTailRecursion_StopsAtTheGeneratorLimitWhateverCatchesErrors(string program)
    {
        JqStackExhausted exhausted = Assert.ThrowsExactly<JqStackExhausted>(() => RunWithin(1000, program));

        Assert.AreEqual("jq: error: cannot allocate memory", exhausted.Message);
    }

    // Each step drops generators: by a break, a caught error, a retried alternative or the end of a source. Were one kind
    // not counted out, ten thousand steps would pass the limit.
    [TestMethod]
    [DataRow("[range(10000) | first(range(.; . + 5))] | length", "10000")]
    [DataRow("[range(10000) | try (1, error(\"x\")) catch 2] | length", "20000")]
    [DataRow("[range(10000) | [.] | . as [$a] ?// $a | $a] | length", "10000")]
    [DataRow("[range(10000) | try ((1, 2) + (3, error(\"x\"))) catch 0] | length", "30000")]
    [DataRow("reduce range(10000) as $i ([0]; .[0] |= (. + 1, 5)) | .[0]", "10000")]
    [DataRow("[limit(10000; repeat(1))] | length", "10000")]
    public void Run_ManyStepsThatDropGenerators_StaysWithinASmallLimit(string program, string expected)
    {
        string actual = RunWithin(100, program);

        Assert.AreEqual(expected, actual);
    }

    private static string RunWithin(int generatorLimit, string program)
    {
        return JqProgramRunner.Run(
            program,
            catalogue: CoreProgramRunner.Catalogue(new FakeProcessHost()),
            context: new JqRunContext { GeneratorLimit = generatorLimit });
    }
}
