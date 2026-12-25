using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Evaluator.Modules;
using Snip.UserSettings;

namespace Snip.Jq.Evaluator.UnitTests.Modules;

/// <summary>
/// import, include, data imports and <c>~/.jq</c>, each answer measured from the pinned jq-1.8.2 binary with
/// <c>-n -c -L lib</c> on <see cref="ModuleFixture"/> (paths in messages are the fixture's, where jq printed its real
/// path). jq's Windows build ends each stderr line with CR LF, the Linux and macOS builds with LF.
/// </summary>
[TestClass]
public sealed class JqModuleLinkerTests
{
    [TestMethod]
    [DataRow("import \"a\" as a; a::f, a::g", "\"af\"\n\"af!\"")]
    [DataRow("include \"a\"; g", "\"af!\"")]
    [DataRow("import \"c\" as c; c::m", "\"main\"")]
    [DataRow("import \"b\" as b; b::h", "\"af!\"")]
    [DataRow("import \"params\" as p; p::f(1,2; 3,4)", "[1,2,3]\n[1,2,4]")]
    [DataRow("import \"usesdata\" as u; u::f, u::g", "[{\"k\":1},[2]]\n[{\"k\":1},[2]]")]
    [DataRow("import \"pathy\" as p; {} | path(p::p), (p::p |= 3)", "[\"a\"]\n{\"a\":3}")]
    [DataRow("import \"a\" as a; import \"a\" as b; a::g, b::f", "\"af!\"\n\"af\"")]
    [DataRow("import \"dups\" as d; d::a, d::a(1)", "2\n4")]
    [DataRow("import \"undef\" as u; 1", "1")]
    [DataRow("import \"chain\" as c; c::h", "1")]
    [DataRow("import \"zz\" as $r {optional: true}; 1", "1")]
    [DataRow("import \"zz\" as r {optional: true}; 1", "1")]
    [DataRow("import \"a\" as a {search: [1, \"/lib\"]}; a::f", "\"af\"")]
    [DataRow("import \"a\" as a {x: 1}; a::f", "\"af\"")]
    [DataRow("import \"baddata\" as $b {optional: true}; 1", "1")]
    public void Link_Import_RunsTheModulesFunctionsAsJqDoes(string program, string expected)
    {
        string output = ModuleProgramRunner.Run(program, ModuleFixture.Library());

        Assert.AreEqual(expected, output);
    }

    [TestMethod]
    [DataRow("include \"i1\"; include \"i2\"; f", "\"a2\"")]
    [DataRow("import \"i1\" as i; import \"i2\" as i; i::f", "\"a2\"")]
    [DataRow("include \"i1\"; def f: \"main\"; f", "\"main\"")]
    [DataRow("include \"i1\"; def g: f; def f: \"main\"; g", "\"a1\"")]
    [DataRow("include \"mm\"; map(.)", "\"mymap\"")]
    public void Link_Include_ShadowsBuiltinsAndEarlierIncludesAndIsShadowedByTheProgram(string program, string expected)
    {
        string output = ModuleProgramRunner.Run(program, ModuleFixture.Library());

        Assert.AreEqual(expected, output);
    }

    [TestMethod]
    [DataRow("import \"d\" as $d; $d, $d::d", "[{\"k\":1},[2]]\n[{\"k\":1},[2]]")]
    [DataRow("import \"r\" as $r {raw: true}; $r", "\"raw text\\n\"")]
    [DataRow("import \"empty\" as $m; $m", "[]")]
    [DataRow("import \"str\" as $s; $s, $s::s", "[\"s\"]\n[\"s\"]")]
    public void Link_DataImport_BindsEveryValueOfTheFileAsOneArray(string program, string expected)
    {
        string output = ModuleProgramRunner.Run(program, ModuleFixture.Library());

        Assert.AreEqual(expected, output);
    }

    [TestMethod]
    public void Link_DataImport_BindsBeforeTheProgramsDefinitions()
    {
        string output = ModuleProgramRunner.Run("import \"d\" as $d; def f: $d::d | length; f", ModuleFixture.Library());

        Assert.AreEqual("2", output);
    }

    [TestMethod]
    [DataRow("hello", "\"hi\"")]
    [DataRow("def hello: \"mine\"; hello", "\"mine\"")]
    public void Link_HomeJqFile_IsIncludedInEveryProgram(string program, string expected)
    {
        string output = ModuleProgramRunner.Run(program, ModuleFixture.Library());

        Assert.AreEqual(expected, output);
    }

    [TestMethod]
    public void Link_HomeJqDirectory_IsSearchedAndNotIncluded()
    {
        FakeModuleFiles files = new FakeModuleFiles().WithDirectory("/home/.jq").With("/home/.jq/dm.jq", "def dm: \"dirmod\";");
        string output = ModuleProgramRunner.Run("import \"dm\" as d; d::dm", new JqModuleSettings(files) { Home = "/home", ProgramOrigin = "/work", JqOrigin = "/jq/bin" });

        Assert.AreEqual("\"dirmod\"", output);
    }

    [TestMethod]
    public void Link_NoHomeDirectory_IncludesNothing()
    {
        string output = ModuleProgramRunner.Run("hello", ModuleFixture.Library(), home: null);

        Assert.AreEqual("jq: error: hello/0 is not defined at <top-level>, line 1, column 1:\n    hello\n    ^^^^^\njq: 1 compile error\n", output);
    }

    [TestMethod]
    public void Link_OriginSearchPath_IsTheJqExecutablesDirectory()
    {
        FakeModuleFiles files = new FakeModuleFiles().With("/jq/bin/../lib/jq/om.jq", "def o: \"origin\";");

        string output = ModuleProgramRunner.Run("import \"om\" as o; o::o", new JqModuleSettings(files) { JqOrigin = "/jq/bin" });

        Assert.AreEqual("\"origin\"", output);
    }

    [TestMethod]
    [DataRow("import \"a\" as a {search: \"./lib\"}; a::f")]
    [DataRow("import \"a\" as a {search: [\"lib\"]}; a::f")]
    [DataRow("import \"lib/a\" as a; a::f")]
    public void Link_RelativeSearch_StartsFromTheProgramsDirectory(string program)
    {
        FakeModuleFiles files = new FakeModuleFiles().With("/work/lib/a.jq", "def f: \"af\";").With("./lib/a.jq", "def f: \"af\";");

        string output = ModuleProgramRunner.Run(program, new JqModuleSettings(files) { SearchPaths = [], ProgramOrigin = "/work" });

        Assert.AreEqual("\"af\"", output);
    }

    [TestMethod]
    [DataRow("import \"x\" as x; 1", "jq: error: module not found: x\n\njq: 1 compile error\n")]
    [DataRow("import \"x\" as x; nosuch", "jq: error: module not found: x\n\njq: 1 compile error\n")]
    [DataRow("import \"x\" as x; import \"y\" as y; 1", "jq: error: module not found: y\n\njq: 1 compile error\n")]
    [DataRow("import \"a\" as $a; 1", "jq: error: module not found: a\n\njq: 1 compile error\n")]
    [DataRow("import \"a\" as a {search: 1}; a::f", "jq: error: module not found: a\n\njq: 1 compile error\n")]
    [DataRow("import \"../a\" as a; 1", "jq: error: Relative paths to modules may not traverse to parent directories (../a)\n\njq: 1 compile error\n")]
    [DataRow("import \"a\\\\b\" as a; 1", "jq: error: Modules must be named by relative paths using '/', not '\\' (a\\b)\n\njq: 1 compile error\n")]
    [DataRow("import \"b/b\" as a; 1", "jq: error: module names must not have equal consecutive components: b/b\n\njq: 1 compile error\n")]
    [DataRow("import \"nested\" as n {optional: true}; 1", "jq: error: module not found: nothere\n\njq: 1 compile error\n")]
    [DataRow("import \"cy1\" as c; 1", "jq: error: circular import of /lib/cy1.jq\n\njq: 1 compile error\n")]
    [DataRow("import \"baddata\" as $b; 1", "jq: error loading data file /lib/baddata.json: Unfinished JSON term at EOF at line 1, column 5\n\njq: 1 compile error\n")]
    [DataRow("import \"dirmod\" as d; 1", "jq: error loading data file /lib/dirmod.jq: Could not open /lib/dirmod.jq: Permission denied\n\njq: 1 compile error\n")]
    [DataRow("import \"dirdata\" as $d; 1", "jq: error loading data file /lib/dirdata.json: Could not open /lib/dirdata.json: Permission denied\n\njq: 1 compile error\n")]
    [DataRow("import \"zz\" as x {optional: false}; 1", "jq: error: module not found: zz\n\njq: 1 compile error\n")]
    [DataRow("import \"r\" as $r {raw: 1}; $r", "jq: error loading data file /lib/r.json: Invalid numeric literal at line 1, column 4\n\njq: 1 compile error\n")]
    [DataRow("import \"bad\" as b; 1", "jq: error: syntax error, unexpected end of file at /lib/bad.jq, line 1, column 12:\n    def f: 1; 1+\n               ^\njq: 1 compile error\n")]
    [DataRow("import \"mainexpr\" as m; 1", "jq: error: jq: error: library should only have function definitions, not a main expression\njq: 1 compile error\n")]
    [DataRow("import \"bad\" as b; import \"baddata\" as $x; 1", "jq: error loading data file /lib/baddata.json: Unfinished JSON term at EOF at line 1, column 5\n\njq: error: syntax error, unexpected end of file at /lib/bad.jq, line 1, column 12:\n    def f: 1; 1+\n               ^\njq: 2 compile errors\n")]
    [DataRow("import \"x\" as x; import \"bad\" as b; 1", "jq: error: syntax error, unexpected end of file at /lib/bad.jq, line 1, column 12:\n    def f: 1; 1+\n               ^\njq: error: module not found: x\n\njq: 1 compile error\n")]
    [DataRow("import \"nested\" as n; import \"bad\" as b; 1", "jq: error: syntax error, unexpected end of file at /lib/bad.jq, line 1, column 12:\n    def f: 1; 1+\n               ^\njq: error: module not found: nothere\n\njq: 2 compile errors\n")]
    public void Link_Failure_RendersAsJqMeasures(string program, string expected)
    {
        JqCompilation compilation = ModuleProgramRunner.Compile(program, ModuleProgramRunner.Settings(ModuleFixture.Library()));

        Assert.IsFalse(compilation.Succeeded);
        Assert.AreEqual(expected, compilation.RenderErrors("\n"));
        Assert.AreEqual(expected.Replace("\n", "\r\n", StringComparison.Ordinal), compilation.RenderErrors("\r\n"));
    }

    [TestMethod]
    [DataRow("import \"b\" as b; b::h, b::i", "jq: error: b::i/0 is not defined at <top-level>, line 1, column 24:\n    import \"b\" as b; b::h, b::i\n                           ^^^^\njq: 1 compile error\n")]
    [DataRow("import \"a\" as a; $a::f", "jq: error: $a::f is not defined at <top-level>, line 1, column 18:\n    import \"a\" as a; $a::f\n                     ^^^^^\njq: 1 compile error\n")]
    [DataRow("import \"d\" as $d; $d::e", "jq: error: $d::e is not defined at <top-level>, line 1, column 19:\n    import \"d\" as $d; $d::e\n                      ^^^^^\njq: 1 compile error\n")]
    [DataRow("import \"undef\" as u; u::f", "jq: error: nosuch/0 is not defined at /lib/undef.jq, line 1, column 8:\n    def f: nosuch;\n           ^^^^^^\njq: 1 compile error\n")]
    [DataRow("include \"undef\"; f", "jq: error: nosuch/0 is not defined at /lib/undef.jq, line 1, column 8:\n    def f: nosuch;\n           ^^^^^^\njq: 1 compile error\n")]
    [DataRow("import \"chain\" as c; c::g", "jq: error: nosuch/0 is not defined at /lib/chain.jq, line 1, column 8:\n    def f: nosuch; def g: f; def h: 1;\n           ^^^^^^\njq: 1 compile error\n")]
    [DataRow("import \"undef\" as u; nosuch1, u::f", "jq: error: nosuch1/0 is not defined at <top-level>, line 1, column 22:\n    import \"undef\" as u; nosuch1, u::f\n                         ^^^^^^^\njq: 1 compile error\n")]
    public void Link_UndefinedName_IsReportedWhereItIsWrittenAndOnlyWhenReached(string program, string expected)
    {
        JqCompilation compilation = ModuleProgramRunner.Compile(program, ModuleProgramRunner.Settings(ModuleFixture.Library()));

        Assert.AreEqual(expected, compilation.RenderErrors("\n"));
        Assert.AreEqual(expected.Replace("\n", "\r\n", StringComparison.Ordinal), compilation.RenderErrors("\r\n"));
    }

    [TestMethod]
    public void Link_ModuleThatReachesAnotherModulesError_ReportsIt()
    {
        FakeModuleFiles files = ModuleFixture.Library().With("/lib/uses.jq", "import \"undef\" as u; def k: u::f;");

        string output = ModuleProgramRunner.Run("import \"uses\" as x; x::k", files);

        Assert.AreEqual("jq: error: nosuch/0 is not defined at /lib/undef.jq, line 1, column 8:\n    def f: nosuch;\n           ^^^^^^\njq: 1 compile error\n", output);
    }

    [TestMethod]
    [DataRow("/h3", "def x: 1 +", "jq: error: syntax error, unexpected end of file at /h3/.jq, line 1, column 10:\n    def x: 1 +\n             ^\njq: 1 compile error\n")]
    [DataRow("/h4", "1", "jq: error: jq: error: library should only have function definitions, not a main expression\njq: 1 compile error\n")]
    [DataRow("/h5", "def ok: 1; def broken: nosuch;", "jq: error: nosuch/0 is not defined at /h5/.jq, line 1, column 24:\n    def ok: 1; def broken: nosuch;\n                           ^^^^^^\njq: 1 compile error\n")]
    public void Link_BrokenHomeJq_FailsAsJqMeasures(string home, string text, string expected)
    {
        FakeModuleFiles files = new FakeModuleFiles().With(home + "/.jq", text);

        string output = ModuleProgramRunner.Run("broken", files, home);

        Assert.AreEqual(expected, output);
    }

    [TestMethod]
    public void Link_HomeJqWithAnUnreachedBrokenDefinition_Runs()
    {
        FakeModuleFiles files = new FakeModuleFiles().With("/h5/.jq", "def ok: 1; def broken: nosuch;");

        string output = ModuleProgramRunner.Run("ok", files, "/h5");

        Assert.AreEqual("1", output);
    }

    [TestMethod]
    public void Link_TildeSearchWithoutAHome_NamesTheExpansionFailure()
    {
        string output = ModuleProgramRunner.Run("import \"a\" as a; 1", new JqModuleSettings(new FakeModuleFiles()));

        Assert.AreEqual("jq: error: module not found: a (Could not expand ~/.jq. (Could not find home directory.))\n\njq: 1 compile error\n", output);
    }

    [TestMethod]
    public void Compile_WithoutModuleSettings_FindsNoModule()
    {
        JqCompilation compilation = new JqCompiler(new Snip.Jq.Evaluator.Catalogue.JqBuiltinCatalogue()).Compile("include \"a\"; 1", []);

        Assert.AreEqual("jq: error: module not found: a\n\njq: 1 compile error\n", compilation.RenderErrors("\n"));
    }

    [TestMethod]
    [DataRow("def map(f): \"changed\";")]
    [DataRow("def broken")]
    public void Link_HomeJqFileWhileUserSettingsAreIgnored_IsNotIncluded(string text)
    {
        FakeModuleFiles files = new FakeModuleFiles().With("/home/.jq", text);

        using IDisposable ignoring = UserSettingsGate.StartIgnoring();

        Assert.AreEqual("[2]", ModuleProgramRunner.Run("[1] | map(. + 1)", files, "/home"));
    }

    [TestMethod]
    public void Link_ModuleOfTheHomeFolderWhileUserSettingsAreIgnored_IsImportedWhenTheProgramNamesIt()
    {
        FakeModuleFiles files = new FakeModuleFiles().WithDirectory("/home/.jq").With("/home/.jq/dm.jq", "def dm: \"dirmod\";");

        using IDisposable ignoring = UserSettingsGate.StartIgnoring();
        string output = ModuleProgramRunner.Run("import \"dm\" as d; d::dm", new JqModuleSettings(files) { Home = "/home", ProgramOrigin = "/work", JqOrigin = "/jq/bin" });

        Assert.AreEqual("\"dirmod\"", output);
    }
}
