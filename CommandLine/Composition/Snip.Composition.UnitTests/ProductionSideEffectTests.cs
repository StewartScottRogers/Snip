using Snip.Composition.SideEffectAudit;

namespace Snip.Composition;

/// <summary>Holds the ports and the libraries they share to ADR-0213: each asks <c>SideEffectGate</c> before a side effect (ADR-0327).</summary>
[TestClass]
public sealed class ProductionSideEffectTests
{
    private static readonly Lazy<List<UngatedSideEffect>> Ungated = new(() => UngatedSideEffectFinder.Find(
        [.. ProductionAssemblies().AsParallel().AsOrdered().Select(path => ProgramAssembly.Read(path, _ => true))]));

    [TestMethod]
    public void PortsAndSharedLibraries_EachSideEffect_AsksTheGateFirstOrIsListed()
    {
        string[] unlisted = [.. Ungated.Value.Where(found => !AllowedSideEffects.All.Any(allowed => Allows(allowed, found))).Select(found => found.ToString()).Distinct()];

        Assert.IsEmpty(unlisted, $"""
            An MCP call may only read (ADR-0213), but a run can reach each call below without SideEffectGate having allowed it.
            - A call that creates, changes or deletes a file: call SideEffectGate.ThrowIfFileWriteRefused(path) in the same method, just before it.
            - A call that starts a program: call SideEffectGate.ThrowIfProgramRefused(program) there instead.
            - To report the refusal rather than throw, return when FindFileWriteRefusal(path) or FindProgramRefusal(program) is not null.
            - Add a unit test that a refused call leaves nothing behind.
            - A native function that only reads: add it to HarmlessNativeFunctions in SideEffectCatalogue.cs.
            - Only when no MCP call can reach it: list it with the reason in AllowedSideEffects.cs. ADR-0327 says how the calls are followed.
            {string.Join(Environment.NewLine, unlisted)}

            """);

    }

    [TestMethod]
    public void AllowedSideEffects_EachEntry_StillMatchesACallAndGivesAReason()
    {
        string[] stale = [.. AllowedSideEffects.All.Where(allowed => !Ungated.Value.Any(found => Allows(allowed, found))).Select(allowed => $"{allowed.Method} calls {allowed.Call}")];

        Assert.IsEmpty(stale, $"These entries of AllowedSideEffects.cs match no ungated call any more. Remove them.{Environment.NewLine}{string.Join(Environment.NewLine, stale)}{Environment.NewLine}");
        Assert.IsEmpty(AllowedSideEffects.All.Where(allowed => string.IsNullOrWhiteSpace(allowed.Reason)));
        Assert.HasCount(AllowedSideEffects.All.Count, AllowedSideEffects.All.DistinctBy(allowed => (allowed.Method, allowed.Call)));
    }

    [TestMethod]
    public void ProductionAssemblies_EveryLibraryOfTheCheckout_IsSearched()
    {
        string root = FindCheckout();
        string[] projects = [.. new[] { "Original", "Shared" }.SelectMany(folder => Directory.EnumerateFiles(Path.Combine(root, folder), "*.UnitLibrary.csproj", SearchOption.AllDirectories)).Select(project => Path.GetFileNameWithoutExtension(project))];
        string[] searched = [.. ProductionAssemblies().Select(path => Path.GetFileNameWithoutExtension(path))];

        Assert.IsNotEmpty(projects);
        Assert.IsEmpty(projects.Except(searched), "No reference leads from Snip.Composition.UnitTests to these libraries, so their side effects are not searched. Reference them from its project file.");
    }

    private static bool Allows(AllowedSideEffect allowed, UngatedSideEffect found) => allowed.Method == found.Method && allowed.Call == found.Call;

    private static IEnumerable<string> ProductionAssemblies() => Directory.EnumerateFiles(AppContext.BaseDirectory, "Snip.*.UnitLibrary.dll").Order(StringComparer.Ordinal);

    private static string FindCheckout()
    {
        DirectoryInfo? folder = new(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "Snip.slnx")))
        {
            folder = folder.Parent;
        }

        return folder?.FullName ?? throw new DirectoryNotFoundException($"No folder above {AppContext.BaseDirectory} holds Snip.slnx.");
    }
}
