using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Values;
using Snip.Jq.Parser.Syntax;

namespace Snip.Jq.Evaluator.UnitTests.Engine;

/// <summary>
/// Compile-time name resolution, with stderr measured from the pinned jq-1.8.2 binary (exit 3). jq's Windows build
/// ends each line with CR LF and the Linux and macOS builds with LF, so each answer is pinned with both.
/// </summary>
[TestClass]
public sealed class JqCompilerTests
{
    [TestMethod]
    [DataRow("foo", "jq: error: foo/0 is not defined at <top-level>, line 1, column 1:\n    foo\n    ^^^\njq: 1 compile error\n")]
    [DataRow("foo(1; 2)", "jq: error: foo/2 is not defined at <top-level>, line 1, column 1:\n    foo(1; 2)\n    ^^^\njq: 1 compile error\n")]
    [DataRow("$x", "jq: error: $x is not defined at <top-level>, line 1, column 1:\n    $x\n    ^^\njq: 1 compile error\n")]
    [DataRow("break $x", "jq: error: $*label-x is not defined at <top-level>, line 1, column 1:\n    break $x\n    ^^^^^^^^\njq: 1 compile error\n")]
    [DataRow("foo, $y, bar", "jq: error: foo/0 is not defined at <top-level>, line 1, column 1:\n    foo, $y, bar\n    ^^^\njq: error: $y is not defined at <top-level>, line 1, column 6:\n    foo, $y, bar\n         ^^\njq: error: bar/0 is not defined at <top-level>, line 1, column 10:\n    foo, $y, bar\n             ^^^\njq: 3 compile errors\n")]
    public void UndefinedNamesRenderAsJqMeasures(string program, string expected)
    {
        JqCompilation compilation = new JqCompiler(new JqBuiltinCatalogue()).Compile(program, []);

        Assert.IsFalse(compilation.Succeeded);
        Assert.AreEqual(expected, compilation.RenderErrors("\n"));
        Assert.AreEqual(expected.Replace("\n", "\r\n", StringComparison.Ordinal), compilation.RenderErrors("\r\n"));
    }

    [TestMethod]
    [DataRow("def f(g): g; f(.)")]
    [DataRow("def f($a): $a, a; f(1)")]
    [DataRow("def f: f; 1")]
    [DataRow(". as [$a, {b: $c, $d: [$e], (\"x\"): $f}] | [$a, $c, $d, $e, $f]")]
    [DataRow(". as [$a] ?// {$b} | [$a, $b]")]
    [DataRow("reduce .[] as $x (0; $x) | foreach .[] as {a: $y} (0; $y; $y)")]
    [DataRow("label $out | break $out")]
    [DataRow("$ENV, $named")]
    [DataRow("empty, error, error(1), input, inputs, [.[1:], .[:2], .[]?, -1, {a}, \"\\(.)\", if . then 1 elif 2 then 3 else 4 end, try 1 catch 2, .a = 1]")]
    [DataRow("def f: 1;")]
    public void DefinedNamesCompile(string program)
    {
        JqCompilation compilation = new JqCompiler(new JqBuiltinCatalogue()).Compile(program, ["named"]);

        Assert.IsTrue(compilation.Succeeded, compilation.RenderErrors("\n"));
        Assert.AreEqual(string.Empty, compilation.RenderErrors("\n"));
    }

    [TestMethod]
    public void UnresolvedNamesInsideEveryConstructAreReported()
    {
        string program = "[$a] | {(f1): f2} | .[f3] | .[f4:f5] | f6[] | -f7 | (if f8 then f9 else f10 end) | try f11 catch f12 | label $l | (f13 as [$x, {(f14): $y}] | f15) | reduce f16 as $z (f17; f18) | foreach f19 as $w (f20; f21; f22) | def g(h): f23; f24, \"\\(f25)\" | .a = f26 | f27 // f28 | g(f29)";
        JqCompilation compilation = new JqCompiler(new JqBuiltinCatalogue()).Compile(program, []);

        string[] expected = ["$a", .. Enumerable.Range(1, 29).Select(number => $"f{number}/0")];
        CollectionAssert.AreEqual(expected, compilation.Errors.Select(error => error.Message.Replace(" is not defined", string.Empty, StringComparison.Ordinal)).ToArray());
    }

    [TestMethod]
    public void SyntaxErrorsAreReportedWithoutResolving()
    {
        JqCompilation compilation = new JqCompiler(new JqBuiltinCatalogue()).Compile("[1] | .[0:1:]", []);

        Assert.AreEqual(1, compilation.Errors.Count);
        StringAssert.StartsWith(compilation.RenderErrors("\n"), "jq: error: syntax error, unexpected ':'");
    }

    [TestMethod]
    public void RunningAProgramThatDidNotCompileThrows()
    {
        JqCompilation compilation = new JqCompiler(new JqBuiltinCatalogue()).Compile("foo", []);

        Assert.ThrowsExactly<InvalidOperationException>(() => compilation.Run(JqValue.Null, new JqRunContext()));
    }

    [TestMethod]
    public void AProgramOfOnlyDefinitionsIsTheIdentity()
    {
        Assert.AreEqual("[1]", JqProgramRunner.Run("def f: 1;", "[1]"));
    }

    [TestMethod]
    public void TopLevelDefinitionsAreInSightOfTheBody()
    {
        Assert.AreEqual("3", JqProgramRunner.Run("def f: 1; def g: f + 2; g"));
    }

    [TestMethod]
    public void AConstructNotYetPortedRaisesAnError()
    {
        JqInterpreter interpreter = new(new JqBuiltinCatalogue(), new JqRunContext());

        JqError error = Assert.ThrowsExactly<JqError>(() => interpreter.Evaluate(new JqStringText("x"), JqValue.Null, JqScope.Empty).ToList());

        StringAssert.EndsWith(error.Message, " is not yet ported to snip json");
    }

    [TestMethod]
    public void NullArgumentsAreRefused()
    {
        JqCompiler compiler = new(new JqBuiltinCatalogue());
        JqCompilation compilation = compiler.Compile(".", []);

        Assert.ThrowsExactly<ArgumentNullException>(() => compiler.Compile(null!, []));
        Assert.ThrowsExactly<ArgumentNullException>(() => compiler.Compile(".", null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => compilation.RenderErrors(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => compilation.Run(null!, new JqRunContext()));
        Assert.ThrowsExactly<ArgumentNullException>(() => compilation.Run(JqValue.Null, null!));
    }
}
