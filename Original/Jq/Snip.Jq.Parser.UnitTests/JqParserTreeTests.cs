namespace Snip.Jq.Parser.UnitTests;

[TestClass]
public sealed class JqParserTreeTests
{
    [TestMethod]
    [DataRow("", "(program)")]
    [DataRow(".", "(program .)")]
    [DataRow("..", "(program ..)")]
    [DataRow(".a | .b", "(program (pipe (index . \"a\") (index . \"b\")))")]
    [DataRow(".a | .b | .c", "(program (pipe (index . \"a\") (pipe (index . \"b\") (index . \"c\"))))")]
    [DataRow("1, 2 | 3", "(program (pipe (comma 1 2) 3))")]
    [DataRow("1, 2, 3", "(program (comma (comma 1 2) 3))")]
    [DataRow(".a // .b // .c", "(program (// (index . \"a\") (// (index . \"b\") (index . \"c\"))))")]
    [DataRow("1 + 2 * 3 - 4", "(program (- (+ 1 (* 2 3)) 4))")]
    [DataRow("1 / 2 % 3", "(program (% (/ 1 2) 3))")]
    [DataRow("1 == 2 and 3 != 4 or 5 < 6", "(program (or (and (== 1 2) (!= 3 4)) (< 5 6)))")]
    [DataRow("1 > 2, 1 <= 2, 1 >= 2", "(program (comma (comma (> 1 2) (<= 1 2)) (>= 1 2)))")]
    [DataRow(".a = 1 + 2", "(program (= (index . \"a\") (+ 1 2)))")]
    [DataRow(".a |= . // 1", "(program (// (|= (index . \"a\") .) 1))")]
    [DataRow(".a += 1, .a -= 1, .a *= 1", "(program (comma (comma (+= (index . \"a\") 1) (-= (index . \"a\") 1)) (*= (index . \"a\") 1)))")]
    [DataRow(".a /= 1, .a %= 1, .a //= 1", "(program (comma (comma (/= (index . \"a\") 1) (%= (index . \"a\") 1)) (//= (index . \"a\") 1)))")]
    [DataRow("-1 - -.a", "(program (- (negate 1) (negate (index . \"a\"))))")]
    [DataRow("reduce .[] as $x (0; . + $x)", "(program (reduce (iterate .) $x 0 (+ . $x)))")]
    [DataRow("foreach .[] as $x (0; 1; 2)", "(program (foreach (iterate .) $x 0 1 2))")]
    [DataRow("foreach . as $x (0; 1)", "(program (foreach . $x 0 1))")]
    [DataRow("if . then 1 elif 2 then 3 else 4 end", "(program (if . 1 (if 2 3 4)))")]
    [DataRow("if . then 1 end", "(program (if . 1))")]
    [DataRow("try error catch .", "(program (try (call error) .))")]
    [DataRow("try 1", "(program (try 1))")]
    [DataRow("(1)?", "(program (try 1))")]
    [DataRow("label $out | break $out", "(program (label out (break out)))")]
    [DataRow("def f: 1; def g(a; $b): a + $b; g(f; 2)", "(program (with (def f 1) (with (def g (a $b) (+ (call a) $b)) (call g (call f) 2))))")]
    [DataRow(". as $x | $x", "(program (as . $x $x))")]
    [DataRow(". as [$a, {b: $c, $d, \"e\": $f, (\"g\"): $g, as: $h, $i: [$j]}] ?// $z | $a", "(program (as . (?// [$a {(\"b\" $c) (\"d\" $d) (\"e\" $f) (\"g\" $g) (\"as\" $h) (\"i\" $i [$j])}] $z) $a))")]
    [DataRow("reduce . as [$a] ?// [$b] ?// $c (0; 1)", "(program (reduce . (?// [$a] [$b] $c) 0 1))")]
    [DataRow(".[1:2], .[1:], .[:2]", "(program (comma (comma (slice . 1 2) (slice . 1 _)) (slice . _ 2)))")]
    [DataRow(".[1:2]?, .[1:]?, .[:2]?", "(program (comma (comma (slice? . 1 2) (slice? . 1 _)) (slice? . _ 2)))")]
    [DataRow(".[], .[]?, .a.[], .a.[]?", "(program (comma (comma (comma (iterate .) (iterate? .)) (iterate (index . \"a\"))) (iterate? (index . \"a\"))))")]
    [DataRow(".[0], .[0]?, .a.[0], .a.[0]?", "(program (comma (comma (comma (index . 0) (index? . 0)) (index (index . \"a\") 0)) (index? (index . \"a\") 0)))")]
    [DataRow(".a.b, .a.b?, .a?", "(program (comma (comma (index (index . \"a\") \"b\") (index? (index . \"a\") \"b\")) (index? . \"a\")))")]
    [DataRow(".\"a\", .\"a\"?, .a.\"b\", .a.\"b\"?", "(program (comma (comma (comma (index . \"a\") (index? . \"a\")) (index (index . \"a\") \"b\")) (index? (index . \"a\") \"b\")))")]
    [DataRow("\"a\\(1)b\"", "(program (string @text \"a\" 1 \"b\"))")]
    [DataRow("\"\"", "(program (string @text))")]
    [DataRow("@base64 \"x\\(.)\"", "(program (string @base64 \"x\" .))")]
    [DataRow("@csv", "(program @csv)")]
    [DataRow("\"q\\\"\\\\\"", "(program (string @text \"q\" \"\\\"\\\\\"))")]
    [DataRow("[1, 2], []", "(program (comma (array (comma 1 2)) (array)))")]
    [DataRow("{}", "(program (object))")]
    [DataRow("{a, $b, \"c\", $__loc__, if, \"d\": 1, (\"e\"): 2, $f: 3, g: 4 | 5, then: 6, @base64 \"h\": 7}", "(program (object (\"a\" (index . \"a\")) (\"b\" $b) (\"c\") (\"__loc__\" (loc 1)) (\"if\" (index . \"if\")) (\"d\" 1) (\"e\" 2) ($f 3) (\"g\" (pipe 4 5)) (\"then\" 6) ((string @base64 \"h\") 7)))")]
    [DataRow("{as:1,def:1,module:1,import:1,include:1,if:1,then:1,else:1,elif:1,reduce:1,foreach:1,end:1,and:1,or:1,try:1,catch:1,label:1,break:1}", "(program (object (\"as\" 1) (\"def\" 1) (\"module\" 1) (\"import\" 1) (\"include\" 1) (\"if\" 1) (\"then\" 1) (\"else\" 1) (\"elif\" 1) (\"reduce\" 1) (\"foreach\" 1) (\"end\" 1) (\"and\" 1) (\"or\" 1) (\"try\" 1) (\"catch\" 1) (\"label\" 1) (\"break\" 1)))")]
    [DataRow("$__loc__, \n$__loc__", "(program (comma (loc 1) (loc 2)))")]
    [DataRow("$$$$x, $x", "(program (comma $$$$x $x))")]
    [DataRow("true, false, null, foo, foo(1; 2)", "(program (comma (comma (comma (comma true false) null) (call foo)) (call foo 1 2)))")]
    [DataRow("import \"a\" as $d; import \"b\" as m {x: 1}; include \"c\"; include \"e\" {}; .", "(program (import \"a\" $d) (import \"b\" m (object (\"x\" 1))) (include \"c\") (include \"e\" (object)) .)")]
    [DataRow("module {a: 1, b: \"s\", c: null, d: true, e: [], f: {}, g: [1, false]}; def f: 1; def g: 2;", "(program (module (object (\"a\" 1) (\"b\" \"s\") (\"c\" null) (\"d\" true) (\"e\" (array)) (\"f\" (object)) (\"g\" (array (comma 1 false))))) (def f 1) (def g 2))")]
    public void ParsesEachConstructIntoItsNode(string program, string expected)
    {
        JqParseResult result = JqParser.Parse(program);

        Assert.AreEqual(0, result.Errors.Count, result.RenderErrors("\n"));
        Assert.AreEqual(expected, result.Program!.ToString());
    }

    [TestMethod]
    public void SpansACallOverItsNameAndAVariableOverItself()
    {
        JqParseResult result = JqParser.Parse(". | foo(1) | $x");

        Syntax.JqPipe outer = (Syntax.JqPipe)result.Program!.Body!;
        Syntax.JqPipe inner = (Syntax.JqPipe)outer.Right;
        Assert.AreEqual((4, 7), (inner.Left.Start, inner.Left.End));
        Assert.AreEqual((13, 15), (inner.Right.Start, inner.Right.End));
    }

    [TestMethod]
    public void ReportsTheLineOfAnOffset()
    {
        JqParseResult result = JqParser.Parse("1\n2");

        Assert.AreEqual(2, result.LineOf(2));
    }

    [TestMethod]
    public void CoversEveryTokenKindAndEveryRule()
    {
        Assert.AreEqual(Enum.GetValues<Snip.Jq.Lexer.JqTokenKind>().Length, JqTerminals.KindCount);
        Assert.AreEqual(JqParserTables.RuleLength.Length, JqGrammarActions.RuleCount);
    }
}
