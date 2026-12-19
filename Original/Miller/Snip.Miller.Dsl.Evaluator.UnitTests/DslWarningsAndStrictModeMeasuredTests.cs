namespace Snip.Miller.Dsl.Evaluator.Verbs;

/// <summary>
/// put and filter's <c>-w</c> and <c>-W</c> (warnings about locals read before they are assigned)
/// and <c>-z</c> (strict mode), run over <see cref="DslRun.Input"/>. Every output, message and exit
/// code was measured with the pinned mlr 6.24.0.
/// </summary>
[TestClass]
public sealed class DslWarningsAndStrictModeMeasuredTests
{
    private const string Records = "a=1,b=2,c=hello\na=3,b=,c=world\na=5,b=x7,c=abc\n";

    private const string Fatal = "mlr: Exiting due to warnings treated as fatal.\n";

    private const string XWarning = "Variable name x might not have been assigned yet at DSL expression line 1 column 6.\n";

    private const string TypedParameter = "Internal coding error detected at file warn.go line 216\n";

    [TestMethod]
    [DataRow(new[] { "put", "-w", "z = x + y; $d = z" }, Records, "Variable name x might not have been assigned yet at DSL expression line 1 column 5.\nVariable name y might not have been assigned yet at DSL expression line 1 column 9.\n")]
    [DataRow(new[] { "put", "-w", "x = x + 1" }, Records, "")]
    [DataRow(new[] { "put", "-w", "if (true) { a = 1 } $d = a" }, Records, "")]
    [DataRow(new[] { "put", "-w", "begin { a = 1 } $d = a" }, Records, "Variable name a might not have been assigned yet at DSL expression line 1 column 22.\n")]
    [DataRow(new[] { "put", "-w", "func f(n) { return n + m } $d = f(1)" }, "a=1,b=2,c=hello,d=1\na=3,b=,c=world,d=1\na=5,b=x7,c=abc,d=1\n", "Variable name m might not have been assigned yet at DSL expression line 1 column 24.\n")]
    [DataRow(new[] { "put", "-w", "for (k, v in $*) { $d = k . v }" }, "a=1,b=2,c=hello,d=chello\na=3,b=,c=world,d=cworld\na=5,b=x7,c=abc,d=cabc\n", "")]
    [DataRow(new[] { "put", "-w", "for ((k1, k2), v in {\"a\":{\"b\":1}}) { $d = k1 . k2 . v }" }, "a=1,b=2,c=hello,d=ab1\na=3,b=,c=world,d=ab1\na=5,b=x7,c=abc,d=ab1\n", "")]
    [DataRow(new[] { "put", "-w", "for (int i = 0; i < 1; i += 1) { $d = i }" }, "a=1,b=2,c=hello,d=0\na=3,b=,c=world,d=0\na=5,b=x7,c=abc,d=0\n", "")]
    [DataRow(new[] { "put", "-w", "var x = 1; $d = x . y" }, "a=1,b=2,c=hello,d=1\na=3,b=,c=world,d=1\na=5,b=x7,c=abc,d=1\n", "Variable name y might not have been assigned yet at DSL expression line 1 column 21.\n")]
    [DataRow(new[] { "put", "-w", "z[i] = 1; $d = z[1]" }, Records, "Variable name i might not have been assigned yet at DSL expression line 1 column 3.\n")]
    [DataRow(new[] { "put", "-w", "unset x" }, Records, "Variable name x might not have been assigned yet at DSL expression line 1 column 7.\n")]
    [DataRow(new[] { "put", "-q", "-w", "func f(a, b) { return a.b.c } subr s(x) {print x.y}" }, "", "Variable name c might not have been assigned yet at DSL expression line 1 column 27.\nVariable name y might not have been assigned yet at DSL expression line 1 column 50.\n")]
    [DataRow(new[] { "put", "-W", "$d = 1" }, "a=1,b=2,c=hello,d=1\na=3,b=,c=world,d=1\na=5,b=x7,c=abc,d=1\n", "")]
    [DataRow(new[] { "put", "-w", "--explain", "$d = x" }, "mlr put: DSL expression is valid.\n", XWarning)]
    [DataRow(new[] { "put", "-W", "-e", "$d = x", "-e", "$e = 1" }, "a=1,b=2,c=hello,e=1\na=3,b=,c=world,e=1\na=5,b=x7,c=abc,e=1\n", XWarning)]
    [DataRow(new[] { "put", "-w", "-e", "x = 1", "-e", "$d = x" }, "a=1,b=2,c=hello,d=1\na=3,b=,c=world,d=1\na=5,b=x7,c=abc,d=1\n", XWarning)]
    [DataRow(new[] { "put", "-W", "-w", "$d = x" }, Records, XWarning)]
    [DataRow(new[] { "put", "-w", "-v", "$d = x" }, "DSL EXPRESSION:\n$d = x\n\nAST:\n\"block\" [tt:block] [nt:StatementBlock]\n    \"=\" [tt:equals] [nt:Assignment]\n        \"$d\" [tt:field_name] [nt:DirectFieldValue]\n        \"x\" [tt:non_sigil_name] [nt:LocalVariable]\n\n" + Records, XWarning)]
    [DataRow(new[] { "put", "-w", "-X", "-e", "$d = x", "-e", "$e = (" }, "", XWarning + "mlr: cannot parse DSL expression.\n")]
    [DataRow(new[] { "put", "-w", "-s", "x=1", "$d = @x . y" }, "a=1,b=2,c=hello,d=1\na=3,b=,c=world,d=1\na=5,b=x7,c=abc,d=1\n", "Variable name y might not have been assigned yet at DSL expression line 1 column 11.\n")]
    [DataRow(new[] { "filter", "-w", "x > 1" }, "", "Variable name x might not have been assigned yet at DSL expression line 1 column 1.\n")]
    [DataRow(new[] { "put", "-z", "m = {\"a\":1}; $d = m.a" }, "a=1,b=2,c=hello,d=1\na=3,b=,c=world,d=1\na=5,b=x7,c=abc,d=1\n", "")]
    [DataRow(new[] { "put", "-z", "$d = $a . $b" }, "a=1,b=2,c=hello,d=12\na=3,b=,c=world,d=3\na=5,b=x7,c=abc,d=5x7\n", "")]
    [DataRow(new[] { "put", "-z", "$d = $*[\"x\"]" }, Records, "")]
    [DataRow(new[] { "put", "-z", "$d = $[[1]] . $[[[2]]] . @*[\"x\"] . ENV[\"NOSUCH_SNIP_ENV\"]" }, "a=1,b=2,c=hello,d=a2\na=3,b=,c=world,d=a\na=5,b=x7,c=abc,d=ax7\n", "")]
    [DataRow(new[] { "put", "-z", "$d = $[[\"x\"]]" }, "a=1,b=2,c=hello,d=(error)\na=3,b=,c=world,d=(error)\na=5,b=x7,c=abc,d=(error)\n", "")]
    [DataRow(new[] { "put", "-z", "$d = $[[1.5]]" }, "a=1,b=2,c=hello,d=(error)\na=3,b=,c=world,d=(error)\na=5,b=x7,c=abc,d=(error)\n", "")]
    public void Runs_AsMlrDoes(string[] arguments, string expectedOutput, string expectedError)
    {
        (string output, string error, int exitCode) = DslRun.Run(arguments);

        Assert.AreEqual(expectedOutput, output, string.Join(' ', arguments));
        Assert.AreEqual(expectedError, error, string.Join(' ', arguments));
        Assert.AreEqual(0, exitCode, string.Join(' ', arguments));
    }

    [TestMethod]
    [DataRow(new[] { "put", "-W", "$d = x" }, Fatal, XWarning)]
    [DataRow(new[] { "put", "-W", "--explain", "$d = x" }, "", XWarning + "mlr put: DSL expression has warnings treated as fatal.\n")]
    [DataRow(new[] { "put", "-W", "-X", "$d = x" }, Fatal, XWarning)]
    [DataRow(new[] { "put", "-W", "$d = strlen(x, 2)" }, Fatal, "Variable name x might not have been assigned yet at DSL expression line 1 column 13.\n")]
    [DataRow(new[] { "put", "-W", "-e", "$e = 1", "-e", "$d = x" }, Fatal, XWarning)]
    [DataRow(new[] { "put", "-W", "subr s(str a) { }" }, "", TypedParameter)]
    [DataRow(new[] { "put", "-W", "$d = x; call nosuch()" }, Fatal, XWarning)]
    [DataRow(new[] { "put", "-W", "-e", "$d = x", "-e", "$e = (" }, Fatal, XWarning + "mlr: cannot parse DSL expression.\n")]
    [DataRow(new[] { "put", "-w", "-e", "$d = x", "-e", "$e = (" }, "", XWarning + "mlr: cannot parse DSL expression.\nmlr: parse error: unexpected EOF (\"\")\n")]
    [DataRow(new[] { "put", "-W", "-e", "$d = x", "-e", "begin { $e = 1 }" }, "", XWarning + "mlr: begin/end blocks cannot refer to records via $x, $*, etc\n")]
    [DataRow(new[] { "put", "-W", "--explain", "-e", "$d = x", "-e", "$e = (" }, "", XWarning + "mlr: cannot parse DSL expression.\nmlr: parse error: unexpected EOF (\"\")\n")]
    [DataRow(new[] { "put", "-w", "-e", "$d = y", "-e", "func f(str a) { return a } $d = x" }, "", "Variable name y might not have been assigned yet at DSL expression line 1 column 6.\n" + TypedParameter)]
    [DataRow(new[] { "put", "-w", "-X", "func f(str a) { return a } $d = x" }, "", TypedParameter)]
    [DataRow(new[] { "filter", "-W", "x > 1" }, Fatal, "Variable name x might not have been assigned yet at DSL expression line 1 column 1.\n")]
    [DataRow(new[] { "put", "-w", "-s", "x", "$d = y" }, "", "Variable name y might not have been assigned yet at DSL expression line 1 column 6.\nmlr: missing \"=\" in preset expression \"x\"\n")]
    [DataRow(new[] { "put", "-z", "$d = $nosuch" }, "", "mlr: $nosuch is absent and strict mode was requested.\n")]
    [DataRow(new[] { "put", "-z", "$d = @x" }, "", "mlr: @x is absent and strict mode was requested.\n")]
    [DataRow(new[] { "put", "-z", "$d = y" }, "", "mlr: local variable y is absent and strict mode was requested.\n")]
    [DataRow(new[] { "put", "-z", "$d = $[[5]]" }, "", "mlr: $[[5]] is absent and strict mode was requested.\n")]
    [DataRow(new[] { "put", "-z", "$d = $[[[5]]]" }, "", "mlr: $[[[5]]] is absent and strict mode was requested.\n")]
    [DataRow(new[] { "put", "-z", "$d = $[[{}[\"x\"]]]" }, "", "mlr: $[[(absent)]] is absent and strict mode was requested.\n")]
    [DataRow(new[] { "put", "-z", "$d = $[[[{}[\"x\"]]]]" }, "", "mlr: $[[[(absent)]]] is absent and strict mode was requested.\n")]
    [DataRow(new[] { "put", "-z", "$d = $[\"nosuch\"]" }, "", "mlr: $[nosuch] is absent and strict mode was requested.\n")]
    [DataRow(new[] { "put", "-z", "$d = $[{}[\"x\"]]" }, "", "mlr: $[(absent)] is absent and strict mode was requested.\n")]
    [DataRow(new[] { "put", "-z", "$d = $[1]" }, "", "mlr: $[1] is absent and strict mode was requested.\n")]
    [DataRow(new[] { "put", "-z", "$d = @[\"x\"]" }, "", "mlr: @[x] is absent and strict mode was requested.\n")]
    [DataRow(new[] { "put", "-z", "$d = @[{}[\"x\"]]" }, "", "mlr: @[(absent)] is absent and strict mode was requested.\n")]
    [DataRow(new[] { "put", "-z", "$d = ENV[{}[\"x\"]]" }, "", "mlr: ENV[(absent)] is absent and strict mode was requested.\n")]
    [DataRow(new[] { "put", "-z", "m = {\"a\":1}; $d = m.b" }, "", "mlr: map access [b] is absent and strict mode was requested.\n")]
    [DataRow(new[] { "put", "-z", "func f() {} $d = f()" }, "", "mlr: function f implicit return value is absent and strict mode was requested.\n")]
    [DataRow(new[] { "put", "-z", "func f() { return {}[\"x\"] } $d = f()" }, "", "mlr: function f return value is absent and strict mode was requested.\n")]
    [DataRow(new[] { "put", "-z", "func f(a) { return a } $d = f({}[\"y\"])" }, "", "mlr: function f return value is absent and strict mode was requested.\n")]
    [DataRow(new[] { "put", "-z", "func f(): int { return {}[\"x\"] } $d = f()" }, "", "mlr: couldn't assign variable int function return value from value absent (absent)\n")]
    [DataRow(new[] { "put", "-z", "subr s() { print $x } end { call s() }" }, "", "mlr: $* is absent and strict mode was requested.\n")]
    [DataRow(new[] { "put", "-z", "subr s() { print $[\"x\"] } end { call s() }" }, "", "mlr: $* is absent and strict mode was requested.\n")]
    [DataRow(new[] { "put", "-z", "subr s() { print $* } end { call s() }" }, "", "mlr: $* is absent and strict mode was requested.\n")]
    [DataRow(new[] { "put", "-z", "begin { @x = @y }" }, "", "mlr: @y is absent and strict mode was requested.\n")]
    [DataRow(new[] { "put", "-z", "$d = NR == 2 ? $nosuch : 1" }, "", "mlr: $nosuch is absent and strict mode was requested.\n")]
    [DataRow(new[] { "put", "-z", "var x = {}[\"y\"]; $d = x" }, "", "mlr: local variable x is absent and strict mode was requested.\n")]
    [DataRow(new[] { "put", "-z", "@sum += $a; $d = @sum" }, "", "mlr: @sum is absent and strict mode was requested.\n")]
    [DataRow(new[] { "put", "-z", "-q", "print 1; $d = $nosuch" }, "", "mlr: $nosuch is absent and strict mode was requested.\n")]
    [DataRow(new[] { "put", "-z", "-e", "$d = 1", "-e", "$e = $nosuch" }, "", "mlr: $nosuch is absent and strict mode was requested.\n")]
    [DataRow(new[] { "filter", "-z", "$nosuch == 1" }, "", "mlr: $nosuch is absent and strict mode was requested.\n")]
    public void Fails_AsMlrDoes(string[] arguments, string expectedOutput, string expectedError)
    {
        (string output, string error, int exitCode) = DslRun.Run(arguments);

        Assert.AreEqual(expectedOutput, output, string.Join(' ', arguments));
        Assert.AreEqual(expectedError, error, string.Join(' ', arguments));
        Assert.AreEqual(1, exitCode, string.Join(' ', arguments));
    }
}
