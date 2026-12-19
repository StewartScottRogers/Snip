namespace Snip.Jq.Evaluator.UnitTests.Modules;

/// <summary>
/// The module library the pinned jq-1.8.2 binary was measured against, under <c>/lib</c>, each file's text as it
/// was measured.
/// </summary>
internal static class ModuleFixture
{
    public static FakeModuleFiles Library()
    {
        return new FakeModuleFiles()
            .WithDirectory("/lib")
            .With("/lib/a.jq", "def f: \"af\"; def g: f + \"!\";")
            .With("/lib/b/b.jq", "module {\"name\":\"bmod\",\"version\":1}; import \"a\" as a; include \"inc\"; def h: a::g; def _p: 1;")
            .With("/lib/inc.jq", "def i: \"inc\";")
            .With("/lib/c/jq/main.jq", "def m: \"main\";")
            .With("/lib/d.json", "{\"k\":1}\n[2]")
            .With("/lib/r.json", "raw text\n")
            .With("/lib/empty.json", string.Empty)
            .With("/lib/str.json", "\"s\"")
            .With("/lib/baddata.json", "{\"a\":")
            .With("/lib/bad.jq", "def f: 1; 1+")
            .With("/lib/undef.jq", "def f: nosuch;")
            .With("/lib/chain.jq", "def f: nosuch; def g: f; def h: 1;")
            .With("/lib/mainexpr.jq", "def f: 1; 2")
            .With("/lib/cy1.jq", "import \"cy2\" as c; def f: 1;")
            .With("/lib/cy2.jq", "import \"cy1\" as c; def g: 1;")
            .With("/lib/nested.jq", "import \"nothere\" as n; def f: 1;")
            .With("/lib/params.jq", "def f(g; $x): [g, $x];")
            .With("/lib/usesdata.jq", "import \"d\" as $d; def f: $d;  def g: $d::d;")
            .With("/lib/pathy.jq", "def p: .a;")
            .With("/lib/i1.jq", "def f: \"a1\";")
            .With("/lib/i2.jq", "def f: \"a2\";")
            .With("/lib/mm.jq", "def map(f): \"mymap\";")
            .With("/lib/dups.jq", "def a: 1; def a: 2; def b(f): 3; def a(x): 4;")
            .With("/lib/meta.jq", "import \"a\" as a {search: \"./\", z: [1]}; def k: 1;")
            .With("/lib/mm2.jq", "module {\"deps\": 1, \"z\": 2}; import \"d\" as $d {\"is_data\": \"x\", \"a\": 1}; def f: 1;")
            .With("/lib/m5.jq", "module 5; def a: 1;")
            .WithDirectory("/lib/dirmod.jq")
            .WithDirectory("/lib/dirdata.json")
            .With("/home/.jq", "def hello: \"hi\";")
            .With("/work/lib/a.jq", "def f: \"af\";");
    }
}
