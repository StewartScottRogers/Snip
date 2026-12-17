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
    public void Resolve_OnWindows_SearchesEachPathDirectoryInOrder(string files, string program, string expected)
    {
        HashSet<string> existing = [.. files.Split(',').Select(Under)];
        ExecutableResolver resolver = new(isWindows: true, SearchPath, existing.Contains);

        Assert.AreEqual(Under(expected), resolver.Resolve(program).Program);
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
