using System.IO.Compression;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Xml.Linq;

namespace Snip.Api.Debugging;

/// <summary>
/// What a debugger needs from the packed Snippy.Snip.Api (ADR-0122, BL-269): symbols that match each assembly,
/// Source Link into this repository, IL and sequence points for stepping, and a managed consumer that runs. The
/// package is packed with ContinuousIntegrationBuild=true, so the PDBs carry the /_/ source root and the
/// Source Link URLs a CI-built package has; a live debugger (breakpoints, stepping) is BL-271's manual check.
/// </summary>
[TestClass]
public sealed class SnippySnipApiPackageDebuggingTests
{
    [TestMethod]
    [TestCategory("Integration")]
    public async Task Snupkg_Exists_And_Pdb_Id_Matches_Every_Assembly()
    {
        PackedApi packed = await PackedApi.GetAsync();

        Assert.IsTrue(File.Exists(packed.SnupkgPath(packed.FeedA)), "no .snupkg beside the .nupkg");
        Dictionary<string, byte[]> assemblies = PackageReaders.ManagedAssemblies(packed.NupkgPath(packed.FeedA));
        Assert.Contains("lib/net10.0/Snip.Api.dll", assemblies.Keys);
        Assert.Contains("lib/net10.0/Snip.Walk.UnitLibrary.dll", assemblies.Keys, "the bundled Snip libraries are in the package");
        using ZipArchive snupkg = ZipFile.OpenRead(packed.SnupkgPath(packed.FeedA));
        foreach ((string entry, byte[] assembly) in assemblies)
        {
            (string pdbName, Guid guid, uint stamp, bool isPortable) = PackageReaders.CodeView(assembly);
            Assert.IsTrue(isPortable, entry + " is not a portable PDB reference");
            byte[]? pdbBytes = PackageReaders.FindPdb(snupkg, entry, pdbName);
            Assert.IsNotNull(pdbBytes, entry + " has no " + pdbName + " in the .snupkg");
            using MetadataReaderProvider provider = MetadataReaderProvider.FromPortablePdbStream(new MemoryStream(pdbBytes));
            (Guid pdbGuid, uint pdbStamp) = PackageReaders.PdbId(provider.GetMetadataReader());
            Assert.AreEqual(guid, pdbGuid, entry + ": PDB GUID differs from the debug directory's");
            Assert.AreEqual(stamp, pdbStamp, entry + ": PDB stamp differs from the debug directory's");
        }
    }

    [TestMethod]
    [TestCategory("Integration")]
    public async Task Source_Link_Maps_Documents_To_The_Repository()
    {
        PackedApi packed = await PackedApi.GetAsync();

        Dictionary<string, byte[]> assemblies = PackageReaders.ManagedAssemblies(packed.NupkgPath(packed.FeedA));
        using ZipArchive snupkg = ZipFile.OpenRead(packed.SnupkgPath(packed.FeedA));
        string urlRoot = $"https://raw.githubusercontent.com/{PackedApi.Repository}/{packed.Commit}/";
        Assert.IsNotEmpty(assemblies);
        foreach ((string entry, byte[] assembly) in assemblies)
        {
            byte[] pdbBytes = PackageReaders.FindPdb(snupkg, entry, PackageReaders.CodeView(assembly).PdbName)!;
            using MetadataReaderProvider provider = MetadataReaderProvider.FromPortablePdbStream(new MemoryStream(pdbBytes));
            MetadataReader pdb = provider.GetMetadataReader();
            string? json = PackageReaders.SourceLinkJson(pdb);
            Assert.IsNotNull(json, entry + ": no Source Link custom debug information");
            Dictionary<string, string> map = PackageReaders.SourceLinkMap(json);
            Assert.IsTrue(map.Values.Any(url => url.StartsWith("https://raw.githubusercontent.com/", StringComparison.Ordinal)), entry + ": no raw.githubusercontent.com mapping");

            // A real source document resolves to <commit>/<repository-relative path>, and that path is a file of this checkout.
            List<string> resolved = [];
            foreach (string document in PackageReaders.DocumentNames(pdb))
            {
                string? url = PackageReaders.Resolve(map, document);
                if (url is not null && url.StartsWith(urlRoot, StringComparison.Ordinal) && File.Exists(Path.Combine(packed.RepositoryRoot, url[urlRoot.Length..])))
                {
                    resolved.Add(url);
                }
            }

            Assert.IsNotEmpty(resolved, entry + ": no document resolves to " + urlRoot + "<a file of the repository>");
        }

        byte[] apiAssembly = assemblies["lib/net10.0/Snip.Api.UnitLibrary.dll"];
        byte[] apiPdb = PackageReaders.FindPdb(snupkg, "lib/net10.0/Snip.Api.UnitLibrary.dll", PackageReaders.CodeView(apiAssembly).PdbName)!;
        using MetadataReaderProvider apiProvider = MetadataReaderProvider.FromPortablePdbStream(new MemoryStream(apiPdb));
        MetadataReader apiReader = apiProvider.GetMetadataReader();
        Dictionary<string, string> apiMap = PackageReaders.SourceLinkMap(PackageReaders.SourceLinkJson(apiReader)!);
        string clientDocument = PackageReaders.DocumentNames(apiReader).Single(name => name.EndsWith("/SnipClient.cs", StringComparison.Ordinal));
        Assert.AreEqual(urlRoot + "Hosts/Api/Snip.Api.UnitLibrary/SnipClient.cs", PackageReaders.Resolve(apiMap, clientDocument));
    }

    [TestMethod]
    [TestCategory("Integration")]
    public async Task Build_Is_Deterministic_And_Has_Repository_Metadata()
    {
        PackedApi packed = await PackedApi.GetAsync();

        using ZipArchive nupkg = ZipFile.OpenRead(packed.NupkgPath(packed.FeedA));
        ZipArchiveEntry nuspecEntry = nupkg.Entries.Single(e => e.FullName.EndsWith(".nuspec", StringComparison.Ordinal) && !e.FullName.Contains('/'));
        using Stream nuspecStream = nuspecEntry.Open();
        XElement repository = XDocument.Load(nuspecStream).Descendants().Single(e => e.Name.LocalName == "repository");
        Assert.AreEqual("git", (string?)repository.Attribute("type"));
        Assert.AreEqual("https://github.com/" + PackedApi.Repository, (string?)repository.Attribute("url"));
        Assert.AreEqual(packed.Commit, (string?)repository.Attribute("commit"));

        Dictionary<string, string> first = HashesOfBinaries(packed.NupkgPath(packed.FeedA), packed.SnupkgPath(packed.FeedA));
        Dictionary<string, string> second = HashesOfBinaries(packed.NupkgPath(packed.FeedB), packed.SnupkgPath(packed.FeedB));
        Assert.IsNotEmpty(first);
        CollectionAssert.AreEquivalent(first.Keys.ToList(), second.Keys.ToList());
        foreach ((string name, string hash) in first)
        {
            Assert.AreEqual(hash, second[name], name + " differs between two packs of the same commit");
        }
    }

    [TestMethod]
    [TestCategory("Integration")]
    public async Task Managed_Disassembly_Is_Available()
    {
        PackedApi packed = await PackedApi.GetAsync();

        byte[] assembly = PackageReaders.ManagedAssemblies(packed.NupkgPath(packed.FeedA))["lib/net10.0/Snip.Api.UnitLibrary.dll"];
        using ZipArchive snupkg = ZipFile.OpenRead(packed.SnupkgPath(packed.FeedA));
        byte[] pdbBytes = PackageReaders.FindPdb(snupkg, "lib/net10.0/Snip.Api.UnitLibrary.dll", PackageReaders.CodeView(assembly).PdbName)!;
        using PEReader pe = new(new MemoryStream(assembly));
        MetadataReader reader = pe.GetMetadataReader();
        MethodDefinitionHandle runAsync = reader.TypeDefinitions
            .Select(reader.GetTypeDefinition)
            .Single(type => reader.GetString(type.Name) == "SnipClient")
            .GetMethods()
            .Single(method => reader.GetString(reader.GetMethodDefinition(method).Name) == "RunAsync");

        MethodDefinition definition = reader.GetMethodDefinition(runAsync);
        MethodBodyBlock body = pe.GetMethodBody(definition.RelativeVirtualAddress);
        Assert.IsGreaterThan(0, body.GetILBytes()!.Length, "RunAsync has no IL to disassemble");

        using MetadataReaderProvider provider = MetadataReaderProvider.FromPortablePdbStream(new MemoryStream(pdbBytes));
        MetadataReader pdb = provider.GetMetadataReader();
        MethodDebugInformation debugInformation = pdb.GetMethodDebugInformation(runAsync.ToDebugInformationHandle());
        List<SequencePoint> points = debugInformation.GetSequencePoints().Where(point => !point.IsHidden).ToList();
        Assert.IsNotEmpty(points, "RunAsync has no sequence points to place a breakpoint on or step through");
        Assert.EndsWith("/SnipClient.cs", PackageReaders.DocumentName(pdb, pdb.GetDocument(points[0].Document).Name));
        Assert.IsGreaterThan(0, points[0].StartLine);
    }

    [TestMethod]
    [TestCategory("Integration")]
    public async Task Consumer_Builds_And_Runs()
    {
        PackedApi packed = await PackedApi.GetAsync();
        string consumer = PackedApi.NewWorkFolder("consumer");
        string fixture = PackedApi.NewWorkFolder("fixture");
        Directory.CreateDirectory(Path.Combine(fixture, "sub"));
        File.WriteAllText(Path.Combine(fixture, "a.txt"), "a");
        File.WriteAllText(Path.Combine(fixture, "sub", "b.txt"), "b");
        File.WriteAllText(Path.Combine(fixture, "c.md"), "c");
        string templates = Path.Combine(AppContext.BaseDirectory, "Consumer");
        File.WriteAllText(Path.Combine(consumer, "Consumer.csproj"), File.ReadAllText(Path.Combine(templates, "Consumer.csproj.txt")).Replace("__VERSION__", packed.Version, StringComparison.Ordinal));
        File.WriteAllText(Path.Combine(consumer, "NuGet.config"), File.ReadAllText(Path.Combine(templates, "NuGet.config.txt")).Replace("__FEED__", packed.FeedA, StringComparison.Ordinal));
        File.Copy(Path.Combine(templates, "Program.cs.txt"), Path.Combine(consumer, "Program.cs"));

        (int buildExit, string buildOutput, string buildError) = await PackedApi.RunAsync("dotnet", ["build", "-c", "Release", "-warnaserror", "-nodeReuse:false"], consumer);
        Assert.AreEqual(0, buildExit, buildOutput + buildError);
        Assert.Contains("0 Warning(s)", buildOutput);
        Assert.DoesNotContain("PublishAot", File.ReadAllText(Path.Combine(consumer, "Consumer.csproj")));

        (int runExit, string runOutput, string runError) = await PackedApi.RunAsync("dotnet", [Path.Combine(consumer, "bin", "Release", "net10.0", "Consumer.dll"), fixture], consumer);
        Assert.AreEqual(0, runExit, runError);
        string[] lines = runOutput.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(line => line.TrimEnd('\r')).ToArray();
        Assert.Contains("EXIT:0", lines);
        Assert.Contains("ERR:0", lines);
        string[] found = lines.Where(line => line.StartsWith("OUT:", StringComparison.Ordinal)).Select(line => Path.GetFileName(line[4..])).Order(StringComparer.Ordinal).ToArray();
        CollectionAssert.AreEqual(new[] { "a.txt", "b.txt" }, found);

        // Every Snip assembly the consumer loaded has its PDB in the .snupkg.
        string[] loaded = lines.Where(line => line.StartsWith("ASM:", StringComparison.Ordinal)).Select(line => line[4..]).ToArray();
        Assert.Contains("Snip.Api", loaded);
        using ZipArchive snupkg = ZipFile.OpenRead(packed.SnupkgPath(packed.FeedA));
        foreach (string name in loaded)
        {
            Assert.IsNotNull(snupkg.GetEntry($"lib/net10.0/{name}.pdb"), name + " was loaded by the consumer but has no PDB in the .snupkg");
        }
    }

    private static Dictionary<string, string> HashesOfBinaries(string nupkg, string snupkg)
    {
        Dictionary<string, string> hashes = [];
        foreach (string path in new[] { nupkg, snupkg })
        {
            using ZipArchive zip = ZipFile.OpenRead(path);
            foreach (ZipArchiveEntry entry in zip.Entries.Where(e => e.FullName.EndsWith(".dll", StringComparison.Ordinal) || e.FullName.EndsWith(".pdb", StringComparison.Ordinal)))
            {
                hashes[entry.FullName] = Convert.ToHexString(SHA256.HashData(PackageReaders.ReadEntry(entry)));
            }
        }

        return hashes;
    }
}
