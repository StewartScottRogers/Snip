namespace Snip.Miller.Dsl.Evaluator.Verbs;

/// <summary>
/// Function literals and funct values (Go's <c>udf.go</c> and <c>hofs.go</c>): literals held in
/// locals, named functions read as values, and both passed to apply, select, reduce, fold, sort, any
/// and every. Every output, message and exit code was measured with the pinned mlr 6.24.0.
/// </summary>
[TestClass]
public sealed class DslFunctionLiteralMeasuredTests
{
    [TestMethod]
    [DataRow("end { f = func(a) { return a * 10 }; print apply([1, 2, 3], f) }", "[10, 20, 30]\n", "", 0)]
    [DataRow("end { print apply([1, 2, 3], func(a) { return a * 10 }) }", "[10, 20, 30]\n", "", 0)]
    [DataRow("end { print apply({\"a\": 1, \"b\": 2}, func(k, v) { return {toupper(k): v * 10} }) }", "{\n  \"A\": 10,\n  \"B\": 20\n}\n", "", 0)]
    [DataRow("end { funct f = func(e) { return e > 1 }; print select([1, 2, 3], f); print select({\"a\": 1, \"b\": 2}, func(k, v) { return v > 1 }) }", "[2, 3]\n{\n  \"b\": 2\n}\n", "", 0)]
    [DataRow("end { f = func(acc, e) { return acc + e }; print reduce([1, 2, 3], f); print reduce([], f) }", "6\n[]\n", "", 0)]
    [DataRow("end { print reduce({\"a\": 1, \"b\": 2}, func(acck, accv, ek, ev) { return {\"sum\": accv + ev} }) }", "{\n  \"sum\": 3\n}\n", "", 0)]
    [DataRow("end { print fold([1, 2, 3], func(acc, e) { return acc + e }, 10) }", "16\n", "", 0)]
    [DataRow("end { print fold({\"a\": 1, \"b\": 2}, func(acck, accv, ek, ev) { return {\"sum\": accv + ev} }, {\"sum\": 100}) }", "{\n  \"sum\": 103\n}\n", "", 0)]
    [DataRow("end { print sort([5, 2, 3, 1, 4], func(a, b) { return b <=> a }) }", "[5, 4, 3, 2, 1]\n", "", 0)]
    [DataRow("end { print sort({\"c\": 1, \"a\": 3, \"b\": 2}, func(ak, av, bk, bv) { return bv <=> av }) }", "{\n  \"a\": 3,\n  \"b\": 2,\n  \"c\": 1\n}\n", "", 0)]
    [DataRow("end { f = func(e) { return e == 2 }; print any([1, 2], f); print every([1, 2], f); print any({\"a\": 1}, func(k, v) { return k == \"a\" }); print every({\"a\": 1}, func(k, v) { return v == 2 }) }", "true\nfalse\ntrue\nfalse\n", "", 0)]
    [DataRow("end { y = 10; print apply([1, 2], func(a) { return a + y }) }", "[11, 12]\n", "", 0)]
    [DataRow("end { y = 10; f = func(a) { y = 20; return a + y }; print f(1); print y }", "21\n20\n", "", 0)]
    [DataRow("end { f = func(a) { b = 5; return a }; print f(1); print typeof(b) }", "1\nabsent\n", "", 0)]
    [DataRow("end { f = func(a) { return a }; print typeof(f); print asserting_not_null(f); print f }", "funct\nfunction-literal-000001\nfunction-literal-000001\n", "", 0)]
    [DataRow("end { f = func(a) { return a }; g = func(a) { return a }; print g; print f }", "function-literal-000002\nfunction-literal-000001\n", "", 0)]
    [DataRow("end { g = func(a) { return func(b) { return b . a } }; print g(1) }", "function-literal-000002\n", "", 0)]
    [DataRow("end { print func(a) { return a } }", "function-literal-000001\n", "", 0)]
    [DataRow("end { funct f = func(a) { return a * 10 }; print f(4) }", "40\n", "", 0)]
    [DataRow("end { var f = func(a) { return a } }", "", "mlr: couldn't assign variable var f from value funct function-literal-000001\n", 1)]
    [DataRow("end { str f = func(a) { return a } }", "", "mlr: couldn't assign variable str f from value funct function-literal-000001\n", 1)]
    [DataRow("end { funct f = 1 }", "", "mlr: couldn't assign variable funct f from value int 1\n", 1)]
    [DataRow("func g(funct f, x) { return f(x) } end { print g(func(a) { return a . \"!\" }, 3) }", "3!\n", "", 0)]
    [DataRow("func g(f): funct { return f } end { h = g(func(a) { return a . \"?\" }); print h(3) }", "3?\n", "", 0)]
    [DataRow("func g(): funct { return 1 } end { print g() }", "", "mlr: couldn't assign variable funct function return value from value int 1\n", 1)]
    [DataRow("func g(funct f) { return 1 } end { print g(2) }", "", "mlr: couldn't assign variable funct f from value int 2\n", 1)]
    [DataRow("func h(a) { return a > 1 } end { print typeof(h); print select([1, 2, 3], h); g = h; print g(5); print g }", "funct\n[2, 3]\ntrue\nh\n", "", 0)]
    [DataRow("func h(a) { return a } end { h = 3; print h(1); print h }", "1\n3\n", "", 0)]
    [DataRow("end { f = func(a) { return a }; print f(1, 2) }", "", "mlr: function \"function-literal-000001\" invoked with argument count 2; expected 1.\n", 1)]
    [DataRow("func h(a) { return a } end { g = h; print g(1, 2) }", "", "mlr: function \"h\" invoked with argument count 2; expected 1.\n", 1)]
    [DataRow("func h(a) { return a } end { print apply({\"a\": 1}, h) }", "", "mlr: apply: argument function \"h\" has arity 1; needed 2 for map.\n", 1)]
    [DataRow("end { print apply([], func(a, b) { return a }) }", "", "mlr: apply: argument function \"function-literal-000001\" has arity 2; needed 1 for array.\n", 1)]
    [DataRow("end { print select([1], func(a, b) { return true }) }", "", "mlr: select: argument function \"function-literal-000001\" has arity 2; needed 1 for array.\n", 1)]
    [DataRow("end { print reduce({\"a\": 1}, func(a, b) { return a }) }", "", "mlr: reduce: argument function \"function-literal-000001\" has arity 2; needed 4 for map.\n", 1)]
    [DataRow("end { print fold([1], func(a) { return a }, 0) }", "", "mlr: fold: argument function \"function-literal-000001\" has arity 1; needed 2 for array.\n", 1)]
    [DataRow("end { print sort({\"a\": 1}, func(a, b) { return 0 }) }", "", "mlr: sort: argument function \"function-literal-000001\" has arity 2; needed 4 for map.\n", 1)]
    [DataRow("end { print sort([1, 2], func(a) { return 0 }) }", "", "mlr: sort: argument function \"function-literal-000001\" has arity 1; needed 2 for array.\n", 1)]
    [DataRow("end { print any({\"a\": 1}, func(a) { return true }) }", "", "mlr: any: argument function \"function-literal-000001\" has arity 1; needed 2 for map.\n", 1)]
    [DataRow("end { print every([1], func(a, b) { return true }) }", "", "mlr: every: argument function \"function-literal-000001\" has arity 2; needed 1 for array.\n", 1)]
    [DataRow("end { print apply(3, func(a, b, c) { return 1 }) }", "(error)\n", "", 0)]
    [DataRow("end { print apply([1], 3) }", "", "mlr: apply: second argument must be a function; got int.\n", 1)]
    [DataRow("end { print select([1, 2, 3], \"x\") }", "", "mlr: select: second argument must be a function; got string.\n", 1)]
    [DataRow("end { print sort([1, 2], 3) }", "", "mlr: sort: second argument must be a string or function; got int.\n", 1)]
    [DataRow("end { print apply([1], func(str a) { return a }) }", "", "mlr: couldn't assign variable str a from value int 1\n", 1)]
    [DataRow("end { print apply([1], func(a): str { return a }) }", "", "mlr: couldn't assign variable str function return value from value int 1\n", 1)]
    [DataRow("end { f = func(str a) { return a }; print f(1) }", "", "mlr: couldn't assign variable str a from value int 1\n", 1)]
    [DataRow("end { print sort([1, 2], func(a, b) { return \"x\" }) }", "", "mlr: sort: comparator function \"function-literal-000001\" returned non-number \"x\".\n", 1)]
    [DataRow("func c(a, b) { return \"x\" } end { print sort([1, 2], c) }", "", "mlr: sort: comparator function \"c\" returned non-number \"x\".\n", 1)]
    [DataRow("end { print apply([1], func(a) { }) }", "", "mlr: apply: second-argument function must return a value; got \"(absent)\".\n", 1)]
    [DataRow("end { print apply({\"a\": 1}, func(k, v) { return 3 }) }", "", "mlr: apply: second-argument function must return single-element map; got \"3\".\n", 1)]
    [DataRow("end { print select([1], func(a) { return 1 }) }", "", "mlr: select: function returned non-boolean \"1\".\n", 1)]
    [DataRow("end { print fold({\"a\": 1}, func(ak, av, bk, bv) { return {\"s\": av + bv} }, 3) }", "", "mlr: reduce: accumulator value must be a single-element map; got \"3\".\n", 1)]
    [DataRow("end { f = 3; print f(1) }", "", "mlr: function name not found: f\n", 1)]
    [DataRow("end { print g(1) }", "", "mlr: function name not found: g\n", 1)]
    [DataRow("end { f = func(a) { return a }; unset f; print typeof(f) }", "absent\n", "", 0)]
    [DataRow("end { f = func() { if (1) {} return 2 }; print f(); print \"after\" }", "(error)\nafter\n", "", 0)]
    [DataRow("end { f = func(a) { return a }; print is_present(f) . is_absent(f) . is_string(f) . is_null(f) . is_not_empty(f) }", "truefalsefalsefalsetrue\n", "", 0)]
    [DataRow("end { f = func(a) { return a }; print f ?? \"absent\"; print typeof(f ?? 1) }", "function-literal-000001\nfunct\n", "", 0)]
    [DataRow("end { f = func(a) { return a }; @g = f; print @g(2) }", "", "mlr: cannot parse DSL expression.\nmlr: parse error: unexpected lparen (\"(\")\n", 1)]
    [DataRow("end { @g = func(a) { return a }; print typeof(@g); print @g }", "funct\nfunction-literal-000001\n", "", 0)]
    [DataRow("end { f = func(a) { return a }; m = {\"x\": 1}; m[\"f\"] = f; print typeof(m[\"f\"]) }", "funct\n", "", 0)]
    [DataRow("end { print apply([[1, 2], [3]], func(a) { return apply(a, func(b) { return b * 2 }) }) }", "[\n  [2, 4],\n  [6]\n]\n", "", 0)]
    [DataRow("end { print sort([3, 1, 2], func(a, b) { return a - b }); print sort([3, 1, 2], func(a, b) { return 1.5 }) }", "[1, 2, 3]\n[3, 1, 2]\n", "", 0)]
    [DataRow("end { if (true) { f = func(a) { return a } } print typeof(f) }", "absent\n", "", 0)]
    [DataRow("end { f = func(n) { return n <= 1 ? 1 : n * f(n - 1) }; print f(5) }", "120\n", "", 0)]
    [DataRow("subr s() { print func(a) { return a } } end { call s() }", "", "mlr: return statements in subr blocks must not return a value\n", 1)]
    [DataRow("end { f = func(a) { return a }; dump f }", "function-literal-000001\n", "", 0)]
    [DataRow("end { print sort([3, 1, 2]); print sort([3, 1, 2], \"nr\") }", "[1, 2, 3]\n[3, 2, 1]\n", "", 0)]
    [DataRow("end { f = func(a) { return } }", "", "mlr: return statements in func blocks must return a value\n", 1)]
    [DataRow("subr s() { f = func(a) { return }; return } end { call s() }", "", "mlr: return statements in func blocks must return a value\n", 1)]
    public void RunsWithNoRecords_AsMlrDoes(string program, string expectedOutput, string expectedError, int expectedExitCode)
    {
        (string output, string error, int exitCode) = DslRun.Run(["put", program], input: null);

        Assert.AreEqual(expectedOutput, output, program);
        Assert.AreEqual(expectedError, error, program);
        Assert.AreEqual(expectedExitCode, exitCode, program);
    }

    /// <summary>A funct passed to a built-in function outside the higher-order and typing classes, and a map or an array that holds one.</summary>
    [TestMethod]
    [DataRow("end { f = func(a) { return a }; print strlen(f); print f + 1; print f . \"x\"; print f == f; print f < 1; print -f; print !f; print f .+ 1 }", "(error)\n(error)\n(error)\n(error)\n(error)\n(error)\n(error)\n(error)\n", "", 0)]
    [DataRow("end { f = func(a) { return a }; print min(f, 1); print max(f, 1); print abs(f); print int(f); print boolean(f); print depth(f); print fmtnum(f, \"%d\") }", "(error)\n(error)\n(error)\n(error)\n(error)\n(error)\n(error)\n", "", 0)]
    [DataRow("end { f = func(a) { return a }; print string(f); print hexfmt(f); print toupper(f); print sec2gmt(f); print length(f) }", "function-literal-000001\nfunction-literal-000001\nfunction-literal-000001\nfunction-literal-000001\n1\n", "", 0)]
    [DataRow("end { f = func(a) { return a }; print typeof(string(f)); print typeof(hexfmt(f)); print typeof(toupper(f)); print typeof(sec2gmt(f)) }", "string\nfunct\nfunct\nfunct\n", "", 0)]
    [DataRow("func h(a) { return a } end { print strlen(h); print toupper(h); print h . 1 }", "(error)\nh\n(error)\n", "", 0)]
    [DataRow("end { f = func(a) { return a }; print fmtifnum(f, \"%d\"); print index(f, \"literal\"); print substr1(f, 1, 8); print json_stringify(f); print leafcount(f) }", "function-literal-000001\n10\nfunction\n(error)\n(error)\n", "", 0)]
    [DataRow("end { f = func(a) { return a }; print json_encode(f) }", "", "mlr: function name not found: json_encode\n", 1)]
    [DataRow("end { f = func(a) { return a }; print format_values(f) }", "", "mlr: function name not found: format_values\n", 1)]
    [DataRow("end { f = func(a) { return a }; print {\"a\": f} }", "", "mlr: internal coding error detected\n", 1)]
    [DataRow("end { f = func(a) { return a }; print [f] }", "", "mlr: internal coding error detected\n", 1)]
    [DataRow("end { f = func(a) { return a }; print concat(f, 1) }", "", "mlr: internal coding error detected\n", 1)]
    [DataRow("end { f = func(a) { return a }; print append([1], f) }", "", "mlr: internal coding error detected\n", 1)]
    [DataRow("end { f = func(a) { return a }; print {\"a\": 1, \"b\": {\"c\": [1, f]}} }", "", "mlr: internal coding error detected\n", 1)]
    [DataRow("end { f = func(a) { return a }; dump {\"a\": f} }", "", "mlr: internal coding error detected\n", 1)]
    [DataRow("end { f = func(a) { return a }; print \"before\"; print [f] }", "", "mlr: internal coding error detected\n", 1)]
    [DataRow("end { print [1, @none] }", "", "mlr: internal coding error: absent-values should not have been assigned\n", 1)]
    [DataRow("end { f = func(a) { return a }; print concat(@none, f) }", "", "mlr: internal coding error: absent-values should not have been assigned\n", 1)]
    [DataRow("end { f = func(a) { return a }; print concat(f, @none) }", "", "mlr: internal coding error detected\n", 1)]
    [DataRow("end { f = func(a) { return a }; y = [f, 1]; m = {\"a\": f}; print typeof(y); print typeof(m[\"a\"]); print joinv(y, \",\") }", "array\nfunct\nfunction-literal-000001,1\n", "", 0)]
    [DataRow("end { f = func(a) { return a }; print exec(f, [\"a\"]); print system(f) }", "(error)\n(error)\n", "", 0)]
    [DataRow("end { n = json_parse(\"null\"); f = func(a) { return a }; print n =~ \"a\"; print \"a\" !=~ n; print f =~ \"fun\"; print n =~ f }", "null\nnull\ntrue\nnull\n", "", 0)]
    [DataRow("end { f = func(a) { return a }; print typeof([1, f] == [2, f]); print [f] == [1] }", "", "Internal coding error detected at file cmp.go line 252\n", 1)]
    [DataRow("end { print \"before\"; print [1 + \"abc\"] != [1] }", "", "Internal coding error detected at file cmp.go line 252\n", 1)]
    [DataRow("end { f = func(a) { return a }; print [1, f] == [2, f]; print {\"a\": f} == {\"a\": f} }", "false\ntrue\n", "", 0)]
    [DataRow("end { f = func(a) { return a }; @[f] = 1 }", "", "mlr: record/map indices must be string, int, or array thereof; got funct\n", 1)]
    [DataRow("end { f = func(a) { return a }; unset @[f]; f += 1; print typeof(f) }", "error\n", "", 0)]
    public void PassesAFunctToABuiltinFunction_AsMlrDoes(string program, string expectedOutput, string expectedError, int expectedExitCode) =>
        this.RunsWithNoRecords_AsMlrDoes(program, expectedOutput, expectedError, expectedExitCode);

    /// <summary><c>ENV[name]</c> reads the variable of that name, whatever a local or a function named so holds; an assignment uses the local's value.</summary>
    [TestMethod]
    [DataRow("end { ENV[\"f\"] = \"lit\"; f = func(a) { return a }; print ENV[f]; print typeof(ENV[f . \"\"]) }", "lit\nerror\n", "", 0)]
    [DataRow("func h(a) { return a } end { ENV[\"h\"] = \"lit\"; print ENV[h]; print typeof(ENV[func(a) { return a }]) }", "lit\nerror\n", "", 0)]
    [DataRow("end { ENV[\"z\"] = \"lit\"; ENV[\"other\"] = \"val\"; z = \"other\"; print ENV[z]; print ENV[z . \"\"]; print typeof(ENV[nosuch]) }", "lit\nval\nempty\n", "", 0)]
    [DataRow("end { z = \"other\"; ENV[z] = \"w\"; print ENV[\"z\"] . \"/\" . ENV[\"other\"] }", "/w\n", "", 0)]
    [DataRow("end { f = func(a) { return a }; ENV[f] = 1 }", "", "mlr: assignments to ENV[...] must have string names; got funct \"function-literal-000001\"\n", 1)]
    public void ReadsAnEnvironmentVariableByItsBareName_AsMlrDoes(string program, string expectedOutput, string expectedError, int expectedExitCode) =>
        this.RunsWithNoRecords_AsMlrDoes(program, expectedOutput, expectedError, expectedExitCode);

    /// <summary><c>unset</c> removes the entry named by the text of its index: a map's or an array's JSON, and <c>(absent)</c> for an absent.</summary>
    [TestMethod]
    [DataRow("end { @[\"[1, 2]\"] = 5; @x = 1; unset @[[1, 2]]; unset @[{}]; dump }", "{\n  \"x\": 1\n}\n", "", 0)]
    [DataRow("end { @[\"{\\n  \\\"a\\\": 1\\n}\"] = 5; unset @[{\"a\": 1}]; dump }", "{}\n", "", 0)]
    [DataRow("end { @[\"(absent)\"] = 1; @[\"\"] = 2; unset @[@nosuch]; dump }", "{\n  \"\": 2\n}\n", "", 0)]
    [DataRow("end { @x = 1; unset @[[func(a) { return a }]] }", "", "mlr: internal coding error detected\n", 1)]
    public void UnsetsAnEntryNamedByAValuesText_AsMlrDoes(string program, string expectedOutput, string expectedError, int expectedExitCode) =>
        this.RunsWithNoRecords_AsMlrDoes(program, expectedOutput, expectedError, expectedExitCode);

    [TestMethod]
    [DataRow(new[] { "put", "-z", "func f(a) { return a } $d = typeof(f)" }, "a=1,b=2,c=hello,d=funct\na=3,b=,c=world,d=funct\na=5,b=x7,c=abc,d=funct\n")]
    [DataRow(new[] { "put", "f = func(a) { return a . \"!\" }; $y = f; $z = typeof($y); $w = f($c)" }, "a=1,b=2,c=hello,y=function-literal-000001,z=funct,w=hello!\na=3,b=,c=world,y=function-literal-000001,z=funct,w=world!\na=5,b=x7,c=abc,y=function-literal-000001,z=funct,w=abc!\n")]
    [DataRow(new[] { "put", "-q", "func f(s) { return s . \"/\" . $a } @x = apply([$a, $b], func(e) { return f(e) }); end { emit @x }" }, "x.1=5/5,x.2=x7/5\n")]
    [DataRow(new[] { "filter", "select([$a], func(e) { return e > 2 }) != []" }, "a=3,b=,c=world\na=5,b=x7,c=abc\n")]
    public void RunsOverRecords_AsMlrDoes(string[] arguments, string expectedOutput)
    {
        (string output, string error, int exitCode) = DslRun.Run(arguments);

        Assert.AreEqual(expectedOutput, output, string.Join(' ', arguments));
        Assert.AreEqual(string.Empty, error, string.Join(' ', arguments));
        Assert.AreEqual(0, exitCode, string.Join(' ', arguments));
    }

    [TestMethod]
    public void FunctionLiteralNames_SharedByAThenChain_NumberAcrossItsVerbs()
    {
        // mlr 6.24.0: mlr -n put 'end { f = func(a) {return a}; print f }' then put 'end { g = func(a) {return a}; print g }'
        // prints function-literal-000001 then function-literal-000002.
        DslTestEnvironment fakes = new();
        DslVerb put = DslVerbs.All.Single(candidate => candidate.Name == "put");
        string[] first = ["put", "end { f = func(a) { return a }; print f }"];
        string[] second = ["put", "end { g = func(a) { return a }; print g }"];

        DslVerbParse firstParse = put.Parse(first, 0, fakes.Environment);
        DslVerbParse secondParse = put.Parse(second, 0, fakes.Environment);
        RecordContext context = new() { RecordNumber = 0, FileRecordNumber = 0, FileName = "(stdin)", FileNumber = 0 };
        firstParse.Transformer!.EndOfStream(context, new RecordListSink());
        secondParse.Transformer!.EndOfStream(context, new RecordListSink());

        Assert.AreEqual("function-literal-000001\nfunction-literal-000002\n", fakes.StandardOutput.ToString());
    }
}
