namespace Snip.Jq.Evaluator.UnitTests.Engine;

/// <summary>
/// Each construct the engine evaluates, with the outputs and error text measured from the pinned jq-1.8.2 binary
/// (<c>jq -c PROGRAM</c> on the input; an error is what follows <c>jq: error (at &lt;stdin&gt;:0)</c>).
/// </summary>
[TestClass]
public sealed class JqInterpreterTests
{
    [TestMethod]
    [DataRow(".", "1", "1")]
    [DataRow("[..]", "[[1]]", "[[[1]],[1],1]")]
    [DataRow("[..]", "{\"a\":[2]}", "[{\"a\":[2]},[2],2]")]
    [DataRow("[1, \"a\", null, true, false]", "null", "[1,\"a\",null,true,false]")]
    [DataRow("1.000, 100000000000000000000", "null", "1.000\n100000000000000000000")]
    public void IdentityRecursionAndConstantsMatchJq(string program, string input, string expected)
    {
        Assert.AreEqual(expected, JqProgramRunner.Run(program, input));
    }

    [TestMethod]
    [DataRow("\"a\\(1+.)b\\(\"c\")\\([1])\"", "2", "\"a3bc[1]\"")]
    [DataRow("\"\\(1,2)-\\(3,4)\"", "null", "\"1-3\"\n\"2-3\"\n\"1-4\"\n\"2-4\"")]
    [DataRow("[@json \"v\\([1,\"a\"])\", @text \"\\(null)\"]", "null", "[\"v[1,\\\"a\\\"]\",\"null\"]")]
    [DataRow("@text \"a\\([1])\"", "null", "\"a[1]\"")]
    [DataRow("@foo \"x\"", "null", "\"x\"")]
    [DataRow("@foo \"x\\(1)\"", "null", ": foo is not a valid format")]
    [DataRow("[@text, @json]", "[1]", "[\"[1]\",\"[1]\"]")]
    public void StringsInterpolateAndFormatAsJq(string program, string input, string expected)
    {
        Assert.AreEqual(expected, JqProgramRunner.Run(program, input));
    }

    [TestMethod]
    [DataRow(".a", "{\"a\":1}", "1")]
    [DataRow("[.[1], .[-1], .[5], .[1.7], .[-5]]", "[1,2,3]", "[2,3,null,2,null]")]
    [DataRow("[.[1:], .[:-1], .[2:1], .[-2:], .[1.2:2.2], .[null:1], .[:10]]", "[1,2,3]", "[[2,3],[1,2],[],[2,3],[2,3],[1],[1,2,3]]")]
    [DataRow("[.[1:3], .[2:]]", "\"abcd\"", "[\"bc\",\"cd\"]")]
    [DataRow(".[1:3]", "\"aé😀b\"", "\"é😀\"")]
    [DataRow("[.[1:2], .a, .[0], .[\"x\"]]", "null", "[null,null,null,null]")]
    [DataRow("[.[]]", "{\"a\":1,\"b\":2}", "[1,2]")]
    [DataRow("[.[]?, .a?, .[0]?, .[1:]?]", "1", "[]")]
    [DataRow("[.a[], .\"a\"[0], .[\"a\"][1]]", "{\"a\":[1,2]}", "[1,2,1,2]")]
    [DataRow("[.[] [0,1]]", "[[1,2],[3,4]]", "[1,3,2,4]")]
    [DataRow("[.[[1]], .[[]]]", "[1,2,1]", "[[0,2],[]]")]
    [DataRow("[.a.b, .a[\"b\"], .a?.b?]", "{\"a\":{\"b\":2}}", "[2,2,2]")]
    [DataRow(".[{\"start\":1,\"end\":2}]", "\"abc\"", "\"b\"")]
    [DataRow(".[{\"start\":1,\"end\":null}]", "[1,2,3]", "[2,3]")]
    [DataRow("[.[{}], .a.b.c]", "null", "[null,null]")]
    [DataRow("{\"a\", \"b\\(1)\", @json \"q\"}, .x", "{\"a\":1,\"b1\":2,\"q\":3}", "{\"a\":1,\"b1\":2,\"q\":3}\nnull")]
    [DataRow(".[{\"start\":1}]", "[1]", ": Array/string slice indices must be integers")]
    [DataRow(".[{}]", "[1]", ": Array/string slice indices must be integers")]
    [DataRow(".[[1]]", "{}", ": Cannot index object with array ([1])")]
    [DataRow(".[[1]]", "null", ": Cannot index null with array ([1])")]
    [DataRow(".[1]", "\"abc\"", ": Cannot index string with number (1)")]
    [DataRow(".a", "1", ": Cannot index number with string (\"a\")")]
    [DataRow(".a", "true", ": Cannot index boolean with string (\"a\")")]
    [DataRow(".[0]", "{}", ": Cannot index object with number (0)")]
    [DataRow(".[\"a\"]", "[]", ": Cannot index array with string (\"a\")")]
    [DataRow(".[]", "1", ": Cannot iterate over number (1)")]
    [DataRow(".[]", "null", ": Cannot iterate over null (null)")]
    [DataRow(".[\"a\":]", "[1,2,3]", ": Array/string slice indices must be integers")]
    [DataRow(".[1:]", "{\"a\":1}", ": Cannot index object with object ({\"start\":1,\"end\":null})")]
    [DataRow(".[1:]", "1", ": Cannot index number with object ({\"start\":1,\"end\":null})")]
    public void IndexSliceAndIterateMatchJq(string program, string input, string expected)
    {
        Assert.AreEqual(expected, JqProgramRunner.Run(program, input));
    }

    [TestMethod]
    [DataRow("[.[] | . * 2]", "[1,2]", "[2,4]")]
    [DataRow("{a: 1, \"b\": 2, (.c): 3, x, \"y\\(1)\": 4}", "{\"c\":\"k\",\"x\":5}", "{\"a\":1,\"b\":2,\"k\":3,\"x\":5,\"y1\":4}")]
    [DataRow("[{a: (1,2), b: (3,4)}]", "null", "[{\"a\":1,\"b\":3},{\"a\":1,\"b\":4},{\"a\":2,\"b\":3},{\"a\":2,\"b\":4}]")]
    [DataRow("[{(\"a\",\"b\"): (1,2)}]", "null", "[{\"a\":1},{\"a\":2},{\"b\":1},{\"b\":2}]")]
    [DataRow("{$__loc__}", "null", "{\"__loc__\":{\"file\":\"<top-level>\",\"line\":1}}")]
    [DataRow("1 as $x | {$x, \"a\": 2}", "null", "{\"x\":1,\"a\":2}")]
    [DataRow("{a, @json \"q\": 1}", "{\"a\":1}", "{\"a\":1,\"q\":1}")]
    [DataRow("[[(1,2), (3,4)]], []", "null", "[[1,2,3,4]]\n[]")]
    [DataRow("{(.): 2}", "1", ": Cannot use number (1) as object key")]
    [DataRow("(1,2) | (., 10)", "1", "1\n10\n2\n10")]
    [DataRow("$__loc__", "null", "{\"file\":\"<top-level>\",\"line\":1}")]
    public void ConstructionPipeAndCommaMatchJq(string program, string input, string expected)
    {
        Assert.AreEqual(expected, JqProgramRunner.Run(program, input));
    }

    [TestMethod]
    [DataRow("-.", "3", "-3")]
    [DataRow("-(1,2)", "null", "-1\n-2")]
    [DataRow("-.", "\"a\"", ": string (\"a\") cannot be negated")]
    [DataRow("[1+2, null+1, 1+null, \"a\"+\"b\", [1]+[2], {\"a\":1}+{\"b\":2}, null+null]", "null", "[3,1,1,\"ab\",[1,2],{\"a\":1,\"b\":2},null]")]
    [DataRow("[[1,2,1,3]-[1], 10-4, 3*4, \"ab\"*3, \"a\"*0, \"a\"*0.5, {\"a\":{\"b\":1},\"c\":1}*{\"a\":{\"c\":2}}, \"a,b,c\"/\",\", 10/4, 5%2, -5%3, 5.5%2]", "null", "[[2,3],6,12,\"ababab\",\"\",\"\",{\"a\":{\"b\":1,\"c\":2},\"c\":1},[\"a\",\"b\",\"c\"],2.5,1,-2,1]")]
    [DataRow("[\"ab\"*1.5, \"a\"*-1, 2*\"ab\", \"a\"*-0.5, \"a\"*0.9]", "null", "[\"ab\",null,\"abab\",null,\"\"]")]
    [DataRow("[\"abc\" / \"\", \"\" / \",\", \"a,,b\" / \",\"]", "null", "[[\"a\",\"b\",\"c\"],[],[\"a\",\"\",\"b\"]]")]
    [DataRow("[(1,2) + (10,20)]", "null", "[11,12,21,22]")]
    [DataRow("\"a\" + 1", "null", ": string (\"a\") and number (1) cannot be added")]
    [DataRow("1 + {}", "null", ": number (1) and object ({}) cannot be added")]
    [DataRow("{} - 1", "null", ": object ({}) and number (1) cannot be subtracted")]
    [DataRow("1 / 0", "null", ": number (1) and number (0) cannot be divided because the divisor is zero")]
    [DataRow("5 % 0", "null", ": number (5) and number (0) cannot be divided (remainder) because the divisor is zero")]
    [DataRow("[] * 2", "null", ": array ([]) and number (2) cannot be multiplied")]
    [DataRow("{} / 1", "null", ": object ({}) and number (1) cannot be divided")]
    [DataRow("{} % 1", "null", ": object ({}) and number (1) cannot be divided (remainder)")]
    [DataRow("1 % {}", "null", ": number (1) and object ({}) cannot be divided (remainder)")]
    [DataRow("{\"aaaaaaaaaaaaaaaaaaaa\":1} - 1", "null", ": object ({\"aaaaaaaaaaaaaaaaaaaa\":1}) and number (1) cannot be subtracted")]
    [DataRow("\"aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa\" - 1", "null", ": string (\"aaaaaaaaaaaaaaaaaaaaaaaa...\") and number (1) cannot be subtracted")]
    [DataRow("(\"a\" * 27) - 1", "null", ": string (\"aaaaaaaaaaaaaaaaaaaaaaaaaaa\") and number (1) cannot be subtracted")]
    [DataRow("[0,1,2,3,4,5,6,7,8,9,10,11,12] - 1", "null", ": array ([0,1,2,3,4,5,6,7,8,9,10,1...]) and number (1) cannot be subtracted")]
    [DataRow("(\"é\" * 20) - 1", "null", ": string (\"éééééééééééé...\") and number (1) cannot be subtracted")]
    public void ArithmeticMatchesJq(string program, string input, string expected)
    {
        Assert.AreEqual(expected, JqProgramRunner.Run(program, input));
    }

    [TestMethod]
    [DataRow("[1 < 2, \"a\" < \"b\", [] < {}, null < false, false < true, true < 0, 0 < \"\", \"\" < [], {\"a\":1} == {\"a\":1}, 1 == 1.0, [1,2] < [1,3], {\"a\":2} < {\"b\":1}, {\"a\":1} < {\"a\":2}, 1 != 2, 2 >= 2, 1 > 2, 3 <= 2]", "null", "[true,true,true,true,true,true,true,true,true,true,true,true,true,true,true,false,false]")]
    [DataRow("[\"\\u00e9\" < \"z\", {\"b\":1,\"a\":2} == {\"a\":2,\"b\":1}]", "null", "[false,true]")]
    [DataRow("[{\"a\":1,\"b\":2} < {\"a\":1,\"c\":0}, {\"b\":1} < {\"a\":1,\"b\":1}, [[1]] < [[1,0]], 0.1 < 1, -1 < -2]", "null", "[true,false,true,true,false]")]
    [DataRow("[{\"a\":1} == {\"a\":1.0}, [1,[2]] == [1,[2]], \"a\" == \"a\", null == false]", "null", "[true,true,true,false]")]
    [DataRow("[null == null, true == true, false < true]", "null", "[true,true,true]")]
    [DataRow("[true and false, null or 1, (true, false) and (true, false), false or false, 1 and null]", "null", "[false,true,true,false,false,false,false]")]
    [DataRow("[true or error, false and error]", "null", "[true,false]")]
    [DataRow("[false // 2, null // empty // 3, (null, 1, false, 2) // 3, (empty // 4)]", "null", "[2,3,1,2,4]")]
    [DataRow("[(null, error(\"x\")) // 5]", "null", ": x")]
    [DataRow(".a // 5", "1", ": Cannot index number with string (\"a\")")]
    public void ComparisonLogicAndAlternativeMatchJq(string program, string input, string expected)
    {
        Assert.AreEqual(expected, JqProgramRunner.Run(program, input));
    }

    [TestMethod]
    [DataRow("[if . > 2 then \"big\" elif . > 1 then \"mid\" else \"small\" end, if . then 1 end, if (true, false) then 1 else 2 end]", "3", "[\"big\",1,1,2]")]
    [DataRow("if 1 > 2 then 1 end", "null", "null")]
    [DataRow("[.[] | if . > 2 then \"big\" elif . > 1 then \"mid\" else \"small\" end]", "[1,2]", "[\"small\",\"mid\"]")]
    public void ConditionalsMatchJq(string program, string input, string expected)
    {
        Assert.AreEqual(expected, JqProgramRunner.Run(program, input));
    }

    [TestMethod]
    [DataRow(". as $x | $x + 1", "5", "6")]
    [DataRow(". as [$a, $b] | $a + $b", "[1,2]", "3")]
    [DataRow(". as {a: $x, $b} | [$x, $b]", "{\"a\":1,\"b\":2}", "[1,2]")]
    [DataRow(". as {$a: [$c]} | [$a, $c]", "{\"a\":[7]}", "[[7],7]")]
    [DataRow(". as {(.k): $v, \"k\": $k} | [$k, $v]", "{\"k\":\"a\",\"a\":3}", "[\"a\",3]")]
    [DataRow(". as [$a, [$b]] | [$a, $b]", "null", "[null,null]")]
    [DataRow("[1 as $x | 2 as $y | [$x, $y]]", "null", "[[1,2]]")]
    [DataRow("[(1,2) as $x | ($x, 10)]", "null", "[1,10,2,10]")]
    [DataRow("[.[] as [$a] ?// {$a} | $a]", "[[1,2],{\"a\":3}]", "[1,3]")]
    [DataRow("[.[] as {$a} ?// [$a] | $a]", "[[1,2],{\"a\":3}]", "[1,3]")]
    [DataRow("[.[] as [$a] ?// [$b] | $a]", "[[1,2],{\"a\":3}]", ": Cannot index object with number (0)")]
    [DataRow("[.[] as [$a] ?// $a | $a]", "3", ": Cannot iterate over number (3)")]
    [DataRow(". as [{a: [$x, {b: $y}]}] | [$x, $y]", "[{\"a\":[1,{\"b\":2}]}]", "[1,2]")]
    [DataRow(". as [$a] | $a", "{\"a\":1}", ": Cannot index object with number (0)")]
    [DataRow("1 as [$a] | $a", "null", ": Cannot index number with number (0)")]
    public void VariablesAndDestructuringMatchJq(string program, string input, string expected)
    {
        Assert.AreEqual(expected, JqProgramRunner.Run(program, input));
    }

    [TestMethod]
    [DataRow("def f: . * 2; 3 | f", "6")]
    [DataRow("def f(g): [g]; f(1, 2)", "[1,2]")]
    [DataRow("def f($a): $a + 1; f(1, 10)", "2\n11")]
    [DataRow("def f($a; b): [$a, b]; f(1, 2; 3, 4)", "[1,3,4]\n[2,3,4]")]
    [DataRow("def f(a; $b): a + $b; f(1; 2)", "3")]
    [DataRow("def f($a): [$a, a]; f(5)", "[5,5]")]
    [DataRow("1 as $x | def f: $x; 2 as $x | f", "1")]
    [DataRow("def f: 1; def g: f; def f: 2; g", "1")]
    [DataRow("def f(x): x * 2; def g: f(.); 3 | g", "6")]
    [DataRow("def f: def g: 3; g * 2; f", "6")]
    public void FunctionsAndClosuresMatchJq(string program, string expected)
    {
        Assert.AreEqual(expected, JqProgramRunner.Run(program));
    }

    [TestMethod]
    public void RecursionMatchesJq()
    {
        Assert.AreEqual("120", JqProgramRunner.Run("def fac: if . <= 1 then 1 else . * (. - 1 | fac) end; fac", "5"));
    }

    [TestMethod]
    [DataRow("reduce .[] as $x (0; . + $x)", "[1,2,3]", "6")]
    [DataRow("reduce .[] as [$a, $b] (0; . + $a * $b)", "[[1,2],[3,4]]", "14")]
    [DataRow("reduce empty as $x (0; . + 1)", "null", "0")]
    [DataRow("reduce (1,2) as $x (0; ., 10)", "null", "10")]
    [DataRow("reduce (1,2) as $x (0; empty)", "null", "null")]
    [DataRow("reduce .[] as [$a] ?// $a (0; . + $a)", "[[1],2]", "3")]
    [DataRow("[foreach .[] as $x (0; . + $x)]", "[1,2,3]", "[1,3,6]")]
    [DataRow("[foreach .[] as $x (0; . + $x; [$x, .])]", "[1,2,3]", "[[1,1],[2,3],[3,6]]")]
    [DataRow("[foreach (1,2) as $x (0; (.+1, .+10))]", "null", "[1,10,11,20]")]
    public void ReduceAndForeachMatchJq(string program, string input, string expected)
    {
        Assert.AreEqual(expected, JqProgramRunner.Run(program, input));
    }

    [TestMethod]
    [DataRow("[try error(\"x\") catch .]", "null", "[\"x\"]")]
    [DataRow("[try (1, error(\"x\"), 3) catch .]", "null", "[1,\"x\"]")]
    [DataRow("[.[] | try (if . == 2 then error(\"e\") else . end)]", "[1,2,3]", "[1,3]")]
    [DataRow("try error catch .", "{\"a\":1}", "{\"a\":1}")]
    [DataRow("try error(null) catch .", "null", "null")]
    [DataRow("[(1,2) | try error(.) catch .]", "null", "[1,2]")]
    [DataRow("try error(\"x\")", "null", "")]
    [DataRow("try (1, error(\"x\")) catch ., 5", "null", "1\n\"x\"\n5")]
    [DataRow("error(\"x\")", "null", ": x")]
    [DataRow("error({\"a\":1})", "null", " (not a string): {\"a\":1}")]
    [DataRow("error(null)", "null", " (not a string): null")]
    [DataRow("error", "null", " (not a string): null")]
    [DataRow("try error(\"x\") catch error(\"y\")", "null", ": y")]
    [DataRow("try error(\"x\") catch error", "null", ": x")]
    public void TryCatchAndErrorsMatchJq(string program, string input, string expected)
    {
        Assert.AreEqual(expected, JqProgramRunner.Run(program, input));
    }

    [TestMethod]
    [DataRow("[label $f | 1, break $f, 2]", "[1]")]
    [DataRow("[label $a | label $b | 1, break $a, 2]", "[1]")]
    [DataRow("[(1,2,3) as $x | label $out | if $x == 2 then break $out else $x end]", "[1,3]")]
    [DataRow("label $x | def f: break $x; 1, f, 2", "1")]
    [DataRow("[label $f | try (1, break $f, 2) catch 3]", "[1,3]")]
    [DataRow("[label $f | try (1, break $f) catch .]", "[1,{\"__jq\":0}]")]
    [DataRow("[label $f | (1, break $f, 2)?]", "[1]")]
    [DataRow("[label $f | 1, (try break $f catch \"c\"), 2]", "[1,\"c\",2]")]
    [DataRow("[label $f | try (break $f) catch error]", "[]")]
    public void LabelAndBreakMatchJq(string program, string expected)
    {
        Assert.AreEqual(expected, JqProgramRunner.Run(program));
    }

    [TestMethod]
    [DataRow("-1.10", "null", "-1.10")]
    [DataRow("-100000000000000000001", "null", "-100000000000000000001")]
    [DataRow("-0, -0.00, -0e5, -(-0)", "null", "0\n0.00\n0E+5\n0")]
    [DataRow("-1e1000, -1E-7, -1e-1000", "null", "-1E+1000\n-1E-7\n-1E-1000")]
    [DataRow("-(-1.10)", "null", "1.10")]
    [DataRow("map(-.)", "[1.0,-1.10,0,-0,-0.00,-1e1000]", "[-1.0,1.10,0,0,0.00,1E+1000]")]
    [DataRow("(-1.10 | . + 0), [-1.10] == [-1.1]", "null", "-1.1\ntrue")]
    [DataRow("0 * -1, -(0 * 1), -(1 + 0), (0 * -1 | -.)", "null", "-0\n-0\n-1\n0")]
    public void NegationKeepsALiteralsDigitsAndGivesALiteralZeroNoSign(string program, string input, string expected)
    {
        Assert.AreEqual(expected, JqProgramRunner.Run(program, input));
    }
}
