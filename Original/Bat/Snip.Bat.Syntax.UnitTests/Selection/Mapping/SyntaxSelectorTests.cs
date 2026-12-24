using Snip.Bat.Syntax.Definitions;
using Snip.Bat.Syntax.Selection.Catalogue;

namespace Snip.Bat.Syntax.Selection.Mapping;

// Every expected name below was measured on the pinned bat 0.27.0 (a1a7917) with --color=always, HOME and
// XDG_CONFIG_HOME unset, by comparing its output for the file with its output under -l <name>.
[TestClass]
public sealed class SyntaxSelectorTests
{
    private static readonly Lazy<SyntaxCatalogue> Embedded = new(SyntaxCatalogue.LoadEmbedded);

    [TestMethod]
    [DataRow("rust", "Rust")]
    [DataRow("RS", "Rust")]
    [DataRow("Rust", "Rust")]
    [DataRow("c++", "C++")]
    [DataRow("cpp", "C++")]
    [DataRow("python", "Python")]
    public void Select_Language_FindsTheSyntaxByExtensionThenName(string language, string expected)
    {
        SyntaxSelector selector = CreateSelector([], []);

        SyntaxDefinition? syntax = selector.Select(new SyntaxSelectionRequest(language, null, "/work/x.json", null, null));

        Assert.AreEqual(expected, syntax?.Name);
    }

    [TestMethod]
    public void Select_UnknownLanguage_ThrowsBatsUnknownSyntaxMessage()
    {
        SyntaxSelector selector = CreateSelector([], []);

        SyntaxSelectionException error = Assert.ThrowsExactly<SyntaxSelectionException>(
            () => selector.Select(new SyntaxSelectionRequest("xyz", "python", "/work/x.rs", null, null)));

        Assert.AreEqual("unknown syntax: 'xyz'", error.Message);
    }

    [TestMethod]
    [DataRow("/work/x.rs", "Rust")]
    [DataRow("/work/x.RS", "Rust")]
    [DataRow("/work/.rs", "Rust")]
    [DataRow("/work/Makefile", "Makefile")]
    [DataRow("/work/.bashrc", "Bourne Again Shell (bash)")]
    [DataRow("/work/.bash_profile", "Bourne Again Shell (bash)")]
    [DataRow("/work/x.json~", "JSON")]
    [DataRow("/work/x.json.in", "JSON")]
    [DataRow("/work/x.json.bak", "JSON")]
    [DataRow("/work/x.yml.dpkg-dist", "YAML")]
    [DataRow("/work/Makefile.in", "Makefile")]
    [DataRow("/work/nginx.conf", "nginx")]
    [DataRow("/work/httpd.conf", "Apache Conf")]
    [DataRow("/work/BUILD", "Python")]
    [DataRow("/work/x.h", "C++")]
    [DataRow("/work/.gitignore", "Git Ignore")]
    [DataRow("/work/.myignore", "Git Ignore")]
    [DataRow("/work/bat/config", "Bourne Again Shell (bash)")]
    [DataRow("/work/CMakeLists.txt", "CMake")]
    [DataRow("/work/x.txt", "Plain Text")]
    public void Select_Path_FindsTheSyntaxBatFindsForIt(string path, string expected)
    {
        SyntaxSelector selector = CreateSelector([], []);

        SyntaxDefinition? syntax = selector.Select(new SyntaxSelectionRequest(null, null, path, null, null));

        Assert.AreEqual(expected, syntax?.Name);
    }

    [TestMethod]
    [DataRow("/work/x.in")]
    [DataRow("/work/foo.conf")]
    [DataRow("/work/x.conf~")]
    [DataRow("/work/build")]
    [DataRow("/work/x.unknownext")]
    [DataRow("/work/x.json.dev")]
    [DataRow("/work/~")]
    [DataRow("/work/.")]
    public void Select_PathBatDetectsNothingFor_ReturnsNull(string path)
    {
        SyntaxSelector selector = CreateSelector([], []);

        Assert.IsNull(selector.Select(new SyntaxSelectionRequest(null, null, path, null, "x = 1\n")));
    }

    [TestMethod]
    public void Select_IgnoredSuffix_IsStrippedLikeBatsOwn()
    {
        SyntaxSelector selector = CreateSelector([], [".dev"]);

        Assert.AreEqual("JSON", selector.Select(new SyntaxSelectionRequest(null, null, "/work/x.json.dev", null, null))?.Name);
    }

    [TestMethod]
    [DataRow("*.foo:Python", "/work/x.foo", "Python")]
    [DataRow("*.foo:python", "/work/x.foo", "Python")]
    [DataRow("*.foo:rs", "/work/x.foo", "Rust")]
    [DataRow("*.foo:Python", "/work/x.foo~", "Python")]
    [DataRow("**/sub/*.foo:Python", "/work/sub/x.foo", "Python")]
    public void Select_MapSyntax_MapsTheGlobToTheSyntaxByToken(string mapSyntax, string path, string expected)
    {
        SyntaxSelector selector = CreateSelector([mapSyntax], []);

        Assert.AreEqual(expected, selector.Select(new SyntaxSelectionRequest(null, null, path, null, null))?.Name);
    }

    [TestMethod]
    public void Select_MapSyntaxGlobForARelativeFolder_MatchesNeitherTheAbsolutePathNorTheFileName()
    {
        SyntaxSelector selector = CreateSelector(["sub/*.foo:Python"], []);

        Assert.IsNull(selector.Select(new SyntaxSelectionRequest(null, null, "/work/sub/x.foo", null, null)));
    }

    [TestMethod]
    public void Select_TwoMapSyntaxValuesForOneGlob_TheLaterWins()
    {
        SyntaxSelector selector = CreateSelector(["*.foo:Python", "*.foo:rust"], []);

        Assert.AreEqual("Rust", selector.Select(new SyntaxSelectionRequest(null, null, "/work/x.foo", null, null))?.Name);
    }

    [TestMethod]
    public void Select_MapSyntaxToAnUnknownSyntax_ThrowsWhenItMatches()
    {
        SyntaxSelector selector = CreateSelector(["*.rs:Nope"], []);

        SyntaxSelectionException error = Assert.ThrowsExactly<SyntaxSelectionException>(
            () => selector.Select(new SyntaxSelectionRequest(null, null, "/work/x.rs", null, null)));

        Assert.AreEqual("unknown syntax: 'Nope'", error.Message);
        Assert.AreEqual("JSON", selector.Select(new SyntaxSelectionRequest(null, null, "/work/x.json", null, null))?.Name);
    }

    [TestMethod]
    [DataRow("/work/noext", "#!/bin/bash\n", "Bourne Again Shell (bash)")]
    [DataRow("/work/noext", "\uFEFF#!/bin/bash\n", "Bourne Again Shell (bash)")]
    [DataRow("/work/noext", "#!/usr/bin/env python3\n", "Python")]
    [DataRow("/work/noext", "<?xml version=\"1.0\"?>\n", "XML")]
    [DataRow("/work/build", "#!/bin/bash\n", "Bourne Again Shell (bash)")]
    [DataRow("/work/foo.conf", "#!/bin/bash\n", "Bourne Again Shell (bash)")]
    [DataRow("/work/x.rs", "#!/usr/bin/env python3\n", "Rust")]
    [DataRow(null, "#!/bin/bash\n", "Bourne Again Shell (bash)")]
    public void Select_FirstLine_DecidesOnlyWhenThePathDoesNot(string? path, string firstLine, string expected)
    {
        SyntaxSelector selector = CreateSelector([], []);

        Assert.AreEqual(expected, selector.Select(new SyntaxSelectionRequest(null, "python", path, null, firstLine))?.Name);
    }

    [TestMethod]
    public void Select_FallbackSyntax_DecidesWhenNothingElseDoes()
    {
        SyntaxSelector selector = CreateSelector([], []);

        Assert.AreEqual("Python", selector.Select(new SyntaxSelectionRequest(null, "python", "/work/x.unknownext", null, "x = 1\n"))?.Name);
        Assert.AreEqual("Rust", selector.Select(new SyntaxSelectionRequest(null, "python", "/work/x.rs", null, null))?.Name);
        Assert.IsNull(selector.Select(new SyntaxSelectionRequest(null, null, null, null, null)));
    }

    [TestMethod]
    public void Select_UnknownFallbackSyntax_ThrowsOnlyWhenItIsNeeded()
    {
        SyntaxSelector selector = CreateSelector([], []);

        SyntaxSelectionException error = Assert.ThrowsExactly<SyntaxSelectionException>(
            () => selector.Select(new SyntaxSelectionRequest(null, "nope", "/work/x.unknownext", null, null)));

        Assert.AreEqual("unknown syntax: 'nope'", error.Message);
        Assert.AreEqual("Rust", selector.Select(new SyntaxSelectionRequest(null, "nope", "/work/x.rs", null, null))?.Name);
    }

    [TestMethod]
    public void Select_ResolvedPath_IsTriedWhenThePathSelectsNothing()
    {
        SyntaxSelector selector = CreateSelector([], []);

        Assert.AreEqual("Ruby", selector.Select(new SyntaxSelectionRequest(null, null, "/f/Aliases/0install", "/f/Formula/zero-install.rb", null))?.Name);
        Assert.AreEqual("Rust", selector.Select(new SyntaxSelectionRequest(null, null, "/f/x.rs", "/f/y.rb", null))?.Name);
        Assert.IsNull(selector.Select(new SyntaxSelectionRequest(null, null, "/f/noext", "/f/noext", null)));
        Assert.IsNull(selector.Select(new SyntaxSelectionRequest(null, null, "/f/noext", "/f/other", null)));
    }

    [TestMethod]
    public void SelectForPath_PathWithNoFileName_SelectsNothing()
    {
        SyntaxSelector selector = CreateSelector([], []);

        Assert.IsNull(selector.SelectForPath("/work/.."));
    }

    [TestMethod]
    public void SelectForPath_WindowsPath_ReadsBackslashesAsSeparators()
    {
        SyntaxMapping mapping = SyntaxMapping.FromOptions(["**/sub/*.foo:Python"], [], BatBuiltinMappings.For(MappingPlatform.Windows, _ => null), backslashSeparates: true);
        SyntaxSelector selector = new(Embedded.Value, mapping);

        Assert.AreEqual("Python", selector.SelectForPath("C:\\work\\sub\\x.foo")?.Name);
        Assert.AreEqual("Rust", selector.SelectForPath("C:\\work\\x.rs")?.Name);
    }

    [TestMethod]
    public void SelectForFirstLine_Null_SelectsNothing()
    {
        Assert.IsNull(CreateSelector([], []).SelectForFirstLine(null));
    }

    [TestMethod]
    public void NullArguments_Throw()
    {
        SyntaxMapping mapping = SyntaxMapping.FromOptions([], [], [], backslashSeparates: false);
        SyntaxSelector selector = new(Embedded.Value, mapping);

        Assert.ThrowsExactly<ArgumentNullException>(() => new SyntaxSelector(null!, mapping));
        Assert.ThrowsExactly<ArgumentNullException>(() => new SyntaxSelector(Embedded.Value, null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => selector.Select(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => selector.SelectForPath(null!));
    }

    private static SyntaxSelector CreateSelector(string[] mapSyntax, string[] ignoredSuffixes)
        => new(Embedded.Value, SyntaxMapping.FromOptions(mapSyntax, ignoredSuffixes, BatBuiltinMappings.For(MappingPlatform.Windows, _ => null), backslashSeparates: false));
}
