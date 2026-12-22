namespace Snip.Composition.SideEffects;

/// <summary>
/// ADR-0187: a command starts a program or changes a file only through <c>SideEffectGate</c>, which the MCP server closes. This
/// reads the compiled code of every Snip library beside the tests, so a port wired into the catalogue later is read as well.
/// </summary>
[TestClass]
public sealed class SideEffectRoutesTests
{
    private const string GateLibrary = "Snip.SideEffects.UnitLibrary.dll";

    [TestMethod]
    public void EveryLibrary_StartsProgramsAndChangesFilesOnlyThroughTheGate()
    {
        string[] found = [.. RoutesRoundTheGate()];
        string[] allowed = [.. AllowedRoutes.All.SelectMany(route => route.Routes)];

        Assert.AreEqual(string.Empty, string.Join('\n', found.Except(allowed)), "Use SideEffectGate.ForThisProcess (ADR-0187).");
        Assert.AreEqual(string.Empty, string.Join('\n', allowed.Except(found)), "AllowedRoutes lists these, but no code uses them: remove them.");
    }

    // The reader must see a plain call, a constructor, a method group and a lambda's body, or the test above proves nothing.
    [TestMethod]
    public void Read_CodeThatGoesRoundTheGate_FindsEachRoute()
    {
        string[] found =
        [
            .. CompiledCalls.Read(typeof(SideEffectRoutesTests).Assembly.Location)
                .Where(call => call.Caller == typeof(RoundTheGate).FullName && SideEffectMembers.CanHaveSideEffect(call))
                .Select(call => $"{call.Type}.{call.Member}")
                .Order(StringComparer.Ordinal),
        ];

        CollectionAssert.AreEqual(
            new[] { "System.Diagnostics.Process.Start", "System.IO.File.Create", "System.IO.File.Delete", "System.IO.FileStream..ctor", "System.IO.StreamWriter..ctor" },
            found);
    }

    [TestMethod]
    public void Libraries_HoldEveryPort()
    {
        string?[] names = [.. Libraries().Select(Path.GetFileName)];

        foreach (string upstream in new[] { "Bat", "Csvkit", "Duff", "Eza", "Fd", "Fzf", "Gdu", "Jq", "Miller", "Ripgrep" })
        {
            CollectionAssert.Contains(names, $"Snip.{upstream}.UnitLibrary.dll");
        }
    }

    private static IEnumerable<string> RoutesRoundTheGate() =>
        Libraries().SelectMany(CompiledCalls.Read).Where(SideEffectMembers.CanHaveSideEffect).Select(call => call.Route).Distinct().Order(StringComparer.Ordinal);

    private static IEnumerable<string> Libraries() =>
        Directory.GetFiles(AppContext.BaseDirectory, "Snip.*.UnitLibrary.dll").Where(path => Path.GetFileName(path) != GateLibrary);
}
