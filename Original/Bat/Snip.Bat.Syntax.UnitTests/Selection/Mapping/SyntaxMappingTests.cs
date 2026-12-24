namespace Snip.Bat.Syntax.Selection.Mapping;

// The error texts were measured on the pinned bat 0.27.0 (a1a7917), after its "[bat error]: " prefix.
[TestClass]
public sealed class SyntaxMappingTests
{
    [TestMethod]
    public void FromOptions_ValueWithNoColon_ThrowsBatsInvalidMappingMessage()
    {
        SyntaxSelectionException error = Assert.ThrowsExactly<SyntaxSelectionException>(
            () => SyntaxMapping.FromOptions(["nocolon"], [], [], backslashSeparates: false));

        Assert.AreEqual(
            "Invalid syntax mapping. The format of the -m/--map-syntax option is '<glob-pattern>:<syntax-name>'. For example: '*.cpp:C++'.",
            error.Message);
    }

    [TestMethod]
    [DataRow("[a:Python", "error parsing glob '[a': unclosed character class; missing ']'")]
    [DataRow("{a:Python", "error parsing glob '{a': unclosed alternate group; missing '}' (maybe escape '{' with '[{]'?)")]
    [DataRow("a}:Python", "error parsing glob 'a}': unopened alternate group; missing '{' (maybe escape '}' with '[}]'?)")]
    [DataRow("[z-a]:Python", "error parsing glob '[z-a]': invalid range; 'z' > 'a'")]
    public void FromOptions_GlobThatDoesNotParse_ThrowsGlobsetsMessage(string value, string expected)
    {
        SyntaxSelectionException error = Assert.ThrowsExactly<SyntaxSelectionException>(
            () => SyntaxMapping.FromOptions([value], [], [], backslashSeparates: true));

        Assert.AreEqual(expected, error.Message);
        Assert.IsNotNull(error.InnerException);
    }

    [TestMethod]
    public void FromOptions_TrailingBackslashWhereItEscapes_ThrowsGlobsetsDanglingMessage()
    {
        SyntaxSelectionException error = Assert.ThrowsExactly<SyntaxSelectionException>(
            () => SyntaxMapping.FromOptions(["a\\:Python"], [], [], backslashSeparates: false));

        Assert.AreEqual("error parsing glob 'a\\': dangling '\\'", error.Message);
    }

    [TestMethod]
    public void FromOptions_TrailingBackslashWhereItSeparates_IsAnOrdinaryCharacter()
    {
        SyntaxMapping mapping = SyntaxMapping.FromOptions(["a\\:Python"], [], [], backslashSeparates: true);

        Assert.AreEqual("a\\", mapping.Rules[0].Glob);
    }

    [TestMethod]
    public void FromOptions_ValueWithSeveralColons_SplitsAtTheLast()
    {
        SyntaxMapping mapping = SyntaxMapping.FromOptions(["C:/x/*.foo:Python", "*.bar:Rust"], [".dev"], BatBuiltinMappings.For(MappingPlatform.Windows, _ => null), backslashSeparates: false);

        Assert.AreEqual("*.bar", mapping.Rules[0].Glob);
        Assert.AreEqual("C:/x/*.foo", mapping.Rules[1].Glob);
        Assert.AreEqual("Python", mapping.Rules[1].SyntaxName);
        Assert.AreEqual("httpd.conf", mapping.Rules[2].Glob);
        Assert.AreEqual(".dev", mapping.IgnoredSuffixes.Suffixes[^1]);
        Assert.IsFalse(mapping.BackslashSeparates);
    }

    [TestMethod]
    public void FindRule_FileNameWithIgnoredSuffix_TriesThePathWithoutIt()
    {
        SyntaxMapping mapping = SyntaxMapping.FromOptions(["/w/x.foo:Python"], [], [], backslashSeparates: false);

        Assert.AreEqual("Python", mapping.FindRule("/w/x.foo.bak")?.SyntaxName);
        Assert.IsNull(mapping.FindRule("/w/y.foo.bak"));
    }

    [TestMethod]
    public void FindRule_FileNameThatIsOnlyASuffix_TriesTheEmptyName()
    {
        SyntaxMapping mapping = SyntaxMapping.FromOptions(["x:Python"], [], [], backslashSeparates: false);

        Assert.IsNull(mapping.FindRule("/w/~"));
        Assert.IsNull(mapping.FindRule("/w/.."));
    }

    [TestMethod]
    [DataRow("\\\\?\\C:\\w\\x.foo")]
    [DataRow("\\\\?\\UNC\\server\\w\\x.foo")]
    public void FindRule_WindowsVerbatimPath_MatchesWithoutItsPrefix(string path)
    {
        SyntaxMapping mapping = SyntaxMapping.FromOptions(["C:/w/*.foo:Python", "//server/w/*.foo:Rust"], [], [], backslashSeparates: true);

        Assert.IsNotNull(mapping.FindRule(path));
        Assert.IsNull(mapping.FindRule("\\\\?\\D:\\w\\x.foo"));
    }

    [TestMethod]
    public void NullArguments_Throw()
    {
        IgnoredSuffixes suffixes = new();
        Assert.ThrowsExactly<ArgumentNullException>(() => new SyntaxMapping(null!, [], suffixes, false));
        Assert.ThrowsExactly<ArgumentNullException>(() => new SyntaxMapping([], null!, suffixes, false));
        Assert.ThrowsExactly<ArgumentNullException>(() => new SyntaxMapping([], [], null!, false));
        Assert.ThrowsExactly<ArgumentNullException>(() => SyntaxMapping.FromOptions(null!, [], [], false));
        Assert.ThrowsExactly<ArgumentNullException>(() => SyntaxMapping.FromOptions([], null!, [], false));
        Assert.ThrowsExactly<ArgumentNullException>(() => SyntaxMapping.FromOptions([], [], [], false).FindRule(null!));
    }
}
