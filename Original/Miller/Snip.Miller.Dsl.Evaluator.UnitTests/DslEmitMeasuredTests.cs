namespace Snip.Miller.Dsl.Evaluator.Verbs;

/// <summary>
/// emit, emitp, emitf and emit1: plain, indexed and lashed, of maps, non-maps and absent. Each row's
/// output, error text and exit code were measured with the pinned mlr 6.24.0.
/// </summary>
[TestClass]
public sealed class DslEmitMeasuredTests
{
    /// <summary><c>mlr -n put '...'</c>, with no records.</summary>
    [TestMethod]
    [DataRow("end { @sum = {\"pan\": {\"x\": 1, \"y\": 2}, \"eks\": {\"x\": 3, \"y\": 4}}; emit @sum }", "x=1,y=2\nx=3,y=4\n", "", 0)]
    [DataRow("end { @sum = {\"pan\": {\"x\": 1, \"y\": 2}, \"eks\": {\"x\": 3, \"y\": 4}}; emitp @sum }", "sum.pan.x=1,sum.pan.y=2,sum.eks.x=3,sum.eks.y=4\n", "", 0)]
    [DataRow("end { @sum = {\"pan\": {\"x\": 1, \"y\": 2}, \"eks\": {\"x\": 3, \"y\": 4}}; emit @sum, \"a\" }", "a=pan,x=1,y=2\na=eks,x=3,y=4\n", "", 0)]
    [DataRow("end { @sum = {\"pan\": {\"x\": 1, \"y\": 2}, \"eks\": {\"x\": 3, \"y\": 4}}; emitp @sum, \"a\" }", "a=pan,sum.x=1,sum.y=2\na=eks,sum.x=3,sum.y=4\n", "", 0)]
    [DataRow("end { @sum = {\"pan\": {\"x\": 1, \"y\": 2}, \"eks\": {\"x\": 3, \"y\": 4}}; emit @sum, \"a\", \"b\" }", "a=pan,b=x,sum=1\na=pan,b=y,sum=2\na=eks,b=x,sum=3\na=eks,b=y,sum=4\n", "", 0)]
    [DataRow("end { @sum = {\"pan\": {\"x\": 1, \"y\": 2}, \"eks\": {\"x\": 3, \"y\": 4}}; emitp @sum, \"a\", \"b\" }", "a=pan,b=x,sum=1\na=pan,b=y,sum=2\na=eks,b=x,sum=3\na=eks,b=y,sum=4\n", "", 0)]
    [DataRow("end { @sum = {\"pan\": {\"x\": {\"p\": 1}, \"y\": 2}}; emit @sum, \"a\", \"b\", \"c\" }", "a=pan,b=x,c=p,sum=1\na=pan,b=y,sum=2\n", "", 0)]
    [DataRow("end { @sum = {\"pan\": {\"x\": {\"p\": 1}, \"y\": 2}}; emitp @sum, \"a\", \"b\", \"c\" }", "a=pan,b=x,c=p,sum=1\na=pan,b=y,sum=2\n", "", 0)]
    [DataRow("end { @sum = {\"pan\": {\"x\": 1}, \"eks\": 7}; emit @sum, \"a\"; emitp @sum, \"a\"; emit @sum, \"a\", \"b\" }", "a=pan,x=1\na=eks,sum=7\na=pan,sum.x=1\na=eks,sum=7\na=pan,b=x,sum=1\na=eks,sum=7\n", "", 0)]
    [DataRow("end { @c = {\"x\": {\"p\": 1, \"q\": 2}, \"y\": {\"p\": 3, \"q\": 4}}; @d = {\"x\": {\"p\": 5, \"q\": 6}, \"y\": {\"p\": 7}}; emit (@c, @d), \"k\"; emitp (@c, @d), \"k\" }", "k=x,p=5,q=6\nk=y,p=7,q=4\nk=x,c.p=1,c.q=2,d.p=5,d.q=6\nk=y,c.p=3,c.q=4,d.p=7\n", "", 0)]
    [DataRow("end { @c = {\"x\": {\"p\": 1, \"q\": 2}, \"y\": {\"p\": 3, \"q\": 4}}; @d = {\"x\": {\"p\": 5, \"q\": 6}, \"y\": {\"p\": 7}}; emit (@c, @d), \"k\", \"l\"; emitp (@c, @d), \"k\", \"l\" }", "k=x,l=p,c=1,d=5\nk=x,l=q,c=2,d=6\nk=y,l=p,c=3,d=7\nk=y,l=q,c=4\nk=x,l=p,c=1,d=5\nk=x,l=q,c=2,d=6\nk=y,l=p,c=3,d=7\nk=y,l=q,c=4\n", "", 0)]
    [DataRow("end { @c = {\"x\": {\"p\": 1, \"q\": 2}, \"y\": {\"p\": 3, \"q\": 4}}; @d = {\"x\": {\"p\": 5, \"q\": 6}, \"y\": {\"p\": 7}}; emit (@c, @d); print \"--\"; emitp (@c, @d) }", "p=1,q=2\np=3,q=4\np=5,q=6\np=7\n--\nc.x.p=1,c.x.q=2,c.y.p=3,c.y.q=4,d.x.p=5,d.x.q=6,d.y.p=7\n", "", 0)]
    [DataRow("end { @c = {\"x\": 1, \"y\": {\"p\": 2}}; @d = {\"y\": 3}; emit (@c, @d), \"k\", \"l\"; emitp (@c, @d), \"k\", \"l\" }", "k=x,c=1\nk=y,l=p,c=2\nk=x,c=1\nk=y,l=p,c=2\n", "", 0)]
    [DataRow("end { @c = {\"x\": 1}; @d = 2; emit (@c, @d), \"k\"; emit (@c, @d) }", "x=1\nd=2\n", "", 0)]
    [DataRow("end { @a = 1; @b = 2; emit (@a, @b); emitp (@a, @b); emit (@a, {\"z\": 9}); emitf @a, @b }", "a=1,b=2\na=1,b=2\na=1,b=2\n", "", 0)]
    [DataRow("end { @a = 1; @b = {\"x\": 2}; emit (@a, @b, @nosuch); emit @a, @b; emitp (@nosuch, @a) }", "a=1,x=2\na=1,x=2\na=1\n", "", 0)]
    [DataRow("end { @a = {\"x\": 1}; @b = {\"x\": 2}; emit (@a, @b, {\"y\": 3}) }", "x=1\nx=2\ny=3\n", "", 0)]
    [DataRow("end { @x = 3; emit @x; emitp @x; emitf @x; @y = {}; emit @y; emitp @y; emit1 {}; emitf @y }", "x=3\nx=3\nx=3\n\ny={}\n\ny={}\n", "", 0)]
    [DataRow("end { emit @nosuch; emit1 3; emitp @nosuch; emitf @nosuch; emit1 @nosuch; print \"ok\" }", "\nok\n", "", 0)]
    [DataRow("end { @a = 1; @b = {\"x\": {\"y\": 2}}; emit @*; emitp @*; emit all; emitp all; emit mapsum({\"s\": 1}, {\"t\": 2}) }", "a=1\ny=2\na=1\nb.x.y=2\na=1\ny=2\na=1\nb.x.y=2\ns=1,t=2\n", "", 0)]
    [DataRow("end { @a = {\"x\": {\"y\": 2}}; @b = {\"x\": {\"y\": 3}}; emit @*, \"k\"; emitp @*, \"k\"; emit {\"a\": {\"x\": 1}}, \"k\" }", "k=x,y=2\nk=x,y=3\nk=x,a.y=2\nk=x,b.y=3\nk=x,a=1\n", "", 0)]
    [DataRow("end { @a = {\"x\": {\"y\": 2}}; @b = 1; emit @*, \"k\" }", "", "", 0)]
    [DataRow("end { @v = [1, 2]; @w = {\"k\": {\"z\": 5}}; emit @v[1]; emit @w[\"k\"][\"z\"]; emit @w[\"k\"]; emitp @w[\"k\"]; emit @{v}; emit @[\"v\"]; emit (@v) }", "v=1\nw=5\nz=5\nw.z=5\nv.1=1,v.2=2\n[].1=1,[].2=2\nv.1=1,v.2=2\n", "", 0)]
    [DataRow("end { @s = {\"a\": {\"b\": 1}}; k = \"n\"; emit @s, k; emitp (@s, @s), k }", "b=1\nk=n\nn=a,s.b=1\n", "", 0)]
    [DataRow("end { @s = {\"a\": {\"b\": 1}}; emit @s, {\"m\": 1} }", "{\n  \"m\": 1\n}=a,b=1\n", "", 0)]
    [DataRow("end { emit1 {\"a\": 1, \"b\": {\"c\": 2}}; emit1 mapsum({\"x\": 1}, {\"y\": 2}); emit1 [1, 2] }", "a=1,b.c=2\nx=1,y=2\n", "", 0)]
    [DataRow("end { v = 7; @w = [1, 2]; emitf v, @w; emitf @nosuch }", "v=7,w.1=1,w.2=2\n\n", "", 0)]
    [DataRow("end { emit 3 }", "", "mlr: unlashed-emit node types must be local variables, field names, oosvars, or maps; got int_literal\n", 1)]
    [DataRow("end { emit 1 + 2 }", "", "mlr: unlashed-emit node types must be local variables, field names, oosvars, or maps; got Operator\n", 1)]
    [DataRow("end { emitp \"x\", \"y\" }", "", "mlr: unlashed-emit node types must be local variables, field names, oosvars, or maps; got string_literal\n", 1)]
    [DataRow("end { emit (@a, 3), \"x\" }", "", "mlr: lashed-emit node types must be local variables, field names, oosvars, or maps; got int_literal\n", 1)]
    [DataRow("end { emit (3, @a), \"x\" }", "", "mlr: lashed-emit node types must be local variables, field names, oosvars, or maps; got int_literal\n", 1)]
    [DataRow("end { emitf \"x\" }", "", "mlr: can't get name of node type \"string_literal\" for emitf\n", 1)]
    [DataRow("end { emitf @* }", "", "mlr: can't get name of node type \"FullOosvar\" for emitf\n", 1)]
    [DataRow("end { emitf @v[1] }", "", "mlr: can't get name of node type \"ArrayOrMapIndexAccess\" for emitf\n", 1)]
    [DataRow("end { emitf (@a) }", "", "mlr: can't get name of node type \"Parenthesized\" for emitf\n", 1)]
    [DataRow("end { emit ${b} }", "", "mlr: unlashed-emit node types must be local variables, field names, oosvars, or maps; got BracedFieldValue\n", 1)]
    [DataRow("func f() { emit {\"a\": 1}; return 2 } end { print f() }", "a=1\n2\n", "", 0)]
    [DataRow("subr s(m) { emitp m } end { call s({\"a\": {\"b\": 1}}) }", "m.a.b=1\n", "", 0)]
    [DataRow("end { @s = {\"a\": {\"b\": 1}}; emit @s, 1; emit @s, \"x\" . \"y\"; emit @s, @nosuch; emit @s, \"3\" + 4; emitp (@s, @s), @nosuch; print \"ok\" }", "1=a,b=1\nb=1\n\"x\"=xy\nb=1\nok\n", "", 0)]
    public void EmitWithNoRecordsMatchesMlr(string program, string expectedOutput, string expectedError, int expectedExitCode)
    {
        (string output, string error, int exitCode) = DslRun.Run(["put", program], input: null);

        Assert.AreEqual(expectedOutput, output, program);
        Assert.AreEqual(expectedError, error, program);
        Assert.AreEqual(expectedExitCode, exitCode, program);
    }

    /// <summary><c>mlr put '...' in.dkvp</c> over <see cref="DslRun.Input"/>: emitted records go ahead of the current one.</summary>
    [TestMethod]
    [DataRow("emit {\"n\": NR}; emit1 {\"m\": NR}", "n=1\nm=1\na=1,b=2,c=hello\nn=2\nm=2\na=3,b=,c=world\nn=3\nm=3\na=5,b=x7,c=abc\n", "", 0)]
    [DataRow("emit mapexcept($*, \"c\")", "a=1,b=2\na=1,b=2,c=hello\na=3,b=\na=3,b=,c=world\na=5,b=x7\na=5,b=x7,c=abc\n", "", 0)]
    [DataRow("emit $*; emitp $a; emit $a . $c; emit strlen($c); emitf $a, $c", "a=1\nb=2\nc=hello\na=1\na=1hello\nstrlen=5\na=1,c=hello\na=1,b=2,c=hello\na=3\nb=\nc=world\na=3\na=3world\nstrlen=5\na=3,c=world\na=3,b=,c=world\na=5\nb=x7\nc=abc\na=5\na=5abc\nstrlen=3\na=5,c=abc\na=5,b=x7,c=abc\n", "", 0)]
    [DataRow("@c[$a] = $c; @b[$a] = $b; end { emit (@c, @b), \"a\"; emitp (@c, @b), \"a\"; emit (@c, @b); emitp (@c, @b) }", "a=1,b=2,c=hello\na=3,b=,c=world\na=5,b=x7,c=abc\na=1,c=hello,b=2\na=3,c=world,b=\na=5,c=abc,b=x7\na=1,c=hello,b=2\na=3,c=world,b=\na=5,c=abc,b=x7\n1=hello,3=world,5=abc\n1=2,3=,5=x7\nc.1=hello,c.3=world,c.5=abc,b.1=2,b.3=,b.5=x7\n", "", 0)]
    [DataRow("@sum[$c][$a] = $b; end { emit @sum, \"c\", \"a\"; emitp @sum, \"c\"; emit @sum }", "a=1,b=2,c=hello\na=3,b=,c=world\na=5,b=x7,c=abc\nc=hello,a=1,sum=2\nc=world,a=3,sum=\nc=abc,a=5,sum=x7\nc=hello,sum.1=2\nc=world,sum.3=\nc=abc,sum.5=x7\n1=2\n3=\n5=x7\n", "", 0)]
    public void EmitOverRecordsMatchesMlr(string program, string expectedOutput, string expectedError, int expectedExitCode)
    {
        (string output, string error, int exitCode) = DslRun.Run(["put", program]);

        Assert.AreEqual(expectedOutput, output, program);
        Assert.AreEqual(expectedError, error, program);
        Assert.AreEqual(expectedExitCode, exitCode, program);
    }

    /// <summary><c>mlr put -q '...' in.dkvp</c>: only the emitted records.</summary>
    [TestMethod]
    [DataRow("@count[$a] += 1; end { emit @count, \"a\" }", "a=1,count=1\na=3,count=1\na=5,count=1\n", "", 0)]
    [DataRow("emit {\"a\": $a}; emit $nosuch", "a=1\na=3\na=5\n", "", 0)]
    public void QuietEmitMatchesMlr(string program, string expectedOutput, string expectedError, int expectedExitCode)
    {
        (string output, string error, int exitCode) = DslRun.Run(["put", "-q", program]);

        Assert.AreEqual(expectedOutput, output, program);
        Assert.AreEqual(expectedError, error, program);
        Assert.AreEqual(expectedExitCode, exitCode, program);
    }

    /// <summary><c>mlr filter '...' in.dkvp</c>: filter emits too.</summary>
    [TestMethod]
    [DataRow("$a > 1 { emit {\"a\": $a} } true", "a=1,b=2,c=hello\na=3\na=3,b=,c=world\na=5\na=5,b=x7,c=abc\n", "", 0)]
    public void EmitInFilterMatchesMlr(string program, string expectedOutput, string expectedError, int expectedExitCode)
    {
        (string output, string error, int exitCode) = DslRun.Run(["filter", program]);

        Assert.AreEqual(expectedOutput, output, program);
        Assert.AreEqual(expectedError, error, program);
        Assert.AreEqual(expectedExitCode, exitCode, program);
    }
}
