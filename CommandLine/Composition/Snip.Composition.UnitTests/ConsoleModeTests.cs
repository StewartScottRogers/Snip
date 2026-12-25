using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

namespace Snip.Composition;

/// <summary>Holds the ports and the libraries they share to one place that sets a Windows console's mode (ADR-0450).</summary>
[TestClass]
public sealed class ConsoleModeTests
{
    [TestMethod]
    public void ProductionAssemblies_OnlyTheStandardStreams_ImportSetConsoleMode()
    {
        string[] importing = [.. Directory.EnumerateFiles(AppContext.BaseDirectory, "Snip.*.UnitLibrary.dll").SelectMany(ImportsOfSetConsoleMode)];

        CollectionAssert.AreEqual(new[] { "Snip.StandardStreams.UnitLibrary.dll" }, importing);
    }

    // One entry an import.
    private static List<string> ImportsOfSetConsoleMode(string path)
    {
        using FileStream file = File.OpenRead(path);
        using PEReader assembly = new(file);
        MetadataReader metadata = assembly.GetMetadataReader();
        return [.. metadata.MethodDefinitions
            .Select(handle => metadata.GetMethodDefinition(handle))
            .Where(method => method.Attributes.HasFlag(MethodAttributes.PinvokeImpl) && metadata.StringComparer.Equals(method.GetImport().Name, "SetConsoleMode"))
            .Select(_ => Path.GetFileName(path))];
    }
}
