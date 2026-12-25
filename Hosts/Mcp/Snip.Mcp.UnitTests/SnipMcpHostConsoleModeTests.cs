using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

namespace Snip.Mcp;

/// <summary>A console is the user's, and only the <c>snip</c> executable changes its mode for the colours it writes (ADR-0450).</summary>
[TestClass]
public sealed class SnipMcpHostConsoleModeTests
{
    [TestMethod]
    public void AssembliesOfTheHost_NoneMakesTheConsoleActOnEscapes()
    {
        string[] assemblies = [.. Directory.EnumerateFiles(AppContext.BaseDirectory, "Snip.*.dll")];

        Assert.Contains("Snip.Mcp.dll", assemblies.Select(path => Path.GetFileName(path)));
        Assert.IsEmpty(assemblies.Where(path => Uses(path, "MakeWindowsConsoleActOnEscapes")).Select(path => Path.GetFileName(path)));
    }

    /// <summary><c>snip view</c> asks for a pager's colours, and only when it writes to the process's own standard output, which no command does here.</summary>
    [TestMethod]
    public void AssembliesOfTheHost_OnlyViewAsksForEscapesItself()
    {
        string[] asking = [.. Directory.EnumerateFiles(AppContext.BaseDirectory, "Snip.*.dll").Where(path => Uses(path, "EnableOnOutput") || Uses(path, "EnableOnError")).Select(path => Path.GetFileName(path))];

        CollectionAssert.AreEqual(new[] { "Snip.Bat.UnitLibrary.dll" }, asking);
    }

    private static bool Uses(string path, string member)
    {
        using FileStream file = File.OpenRead(path);
        using PEReader assembly = new(file);
        MetadataReader metadata = assembly.GetMetadataReader();
        return metadata.MemberReferences.Any(handle => metadata.StringComparer.Equals(metadata.GetMemberReference(handle).Name, member));
    }
}
