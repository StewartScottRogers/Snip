namespace Snip.Ripgrep.Searcher.Preprocessing;

[TestClass]
public sealed class ExecutableResolverTests
{
    private static readonly string First = Path.Combine(Path.GetTempPath(), "first");
    private static readonly string Second = Path.Combine(Path.GetTempPath(), "second");
    private static readonly string SearchPath = $";{First};{Second}";

    [TestMethod]
    public void Resolve_NotWindows_UsesTheProgramAsGiven()
    {
        ExecutableResolver resolver = new(isWindows: false, searchPath: null, isFile: _ => false);

        Assert.AreEqual(ExecutableResolution.Found("gzip"), resolver.Resolve("gzip"));
    }

    [TestMethod]
    public void Resolve_FullyQualifiedOnWindows_UsesTheProgramAsGiven()
    {
        string program = Path.Combine(First, "pre.bat");
        ExecutableResolver resolver = new(isWindows: true, searchPath: null, isFile: _ => false);

        Assert.AreEqual(program, resolver.Resolve(program).Program);
    }

    [TestMethod]
    public void Resolve_NoPathOnWindows_ReportsIt()
    {
        ExecutableResolver resolver = new(isWindows: true, searchPath: null, isFile: _ => true);

        Assert.AreEqual(ExecutableResolution.NotFound("system PATH environment variable not found"), resolver.Resolve("gzip"));
    }

    [TestMethod]
    [DataRow("second/gzip", "gzip", "second/gzip")]
    [DataRow("first/gzip.exe", "gzip", "first/gzip.exe")]
    [DataRow("first/gzip.com,first/gzip.exe", "gzip", "first/gzip.com")]
    [DataRow("first/gzip.exe.exe,second/gzip.exe", "gzip.exe", "second/gzip.exe")]
    [DataRow("second/gzip.exe", "gzip/", "second/gzip.exe")]
    [DataRow("second/x.exe", "x", "second/x.exe")]
    public void Resolve_OnWindows_SearchesEachPathDirectoryInOrder(string files, string program, string expected)
    {
        HashSet<string> existing = [.. files.Split(',').Select(Under)];
        ExecutableResolver resolver = new(isWindows: true, SearchPath, existing.Contains);

        Assert.AreEqual(Under(expected), resolver.Resolve(program).Program);
    }

    [TestMethod]
    public void Resolve_QuotedDirectoryWithASemicolonOnWindows_IsOneDirectory()
    {
        string directory = Path.Combine(Path.GetTempPath(), "one;two");
        string program = Path.Join(directory, "pre.bat");
        ExecutableResolver resolver = new(isWindows: true, $"{First};\"{directory}\"", path => path == program);

        Assert.AreEqual(program, resolver.Resolve("pre.bat").Program);
    }

    [TestMethod]
    public void Resolve_BatchFileWithoutItsExtensionOnWindows_IsNotFound()
    {
        string[] existing = [Path.Join(First, "pre.bat"), Path.Join(First, "pre.cmd")];
        ExecutableResolver resolver = new(isWindows: true, SearchPath, existing.Contains);

        Assert.AreEqual("pre: could not find executable in PATH", resolver.Resolve("pre").Error);
    }

    // As Rust joins paths: the drive of the program, or else that of the directory, counts.
    [TestMethod]
    [DataRow(@"Z:sub\pre.bat", @"Z:sub\pre.bat")]
    [DataRow(@"\sub\pre.bat", @"C:\sub\pre.bat")]
    [DataRow("/sub/pre.bat", "C:/sub/pre.bat")]
    [DataRow(@"C:\sub\pre.bat", @"C:\sub\pre.bat")]
    [OSCondition(OperatingSystems.Windows)]
    public void Resolve_ProgramWithADriveOrARootOnly_TakesNoDirectory(string program, string expected)
    {
        ExecutableResolver resolver = new(isWindows: true, @"C:\tools", path => path == expected);

        Assert.AreEqual(expected, resolver.Resolve(program).Program);
    }

    [TestMethod]
    public void Resolve_NotFoundOnWindows_ReportsRipgrepsMessage()
    {
        ExecutableResolver resolver = new(isWindows: true, SearchPath, _ => false);

        Assert.AreEqual("gzip: could not find executable in PATH", resolver.Resolve("gzip").Error);
    }

    [TestMethod]
    public void ForCurrentProcess_UsesTheProgramAsGivenOffWindows()
    {
        ExecutableResolution resolution = ExecutableResolver.ForCurrentProcess().Resolve(Path.Combine(First, "x"));

        Assert.AreEqual(Path.Combine(First, "x"), resolution.Program);
    }

    private static string Under(string relative)
    {
        string[] parts = relative.Split('/');
        return Path.Join(parts[0] == "first" ? First : Second, parts[1]);
    }
}
