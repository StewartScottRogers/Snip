using System.Text.RegularExpressions;

namespace Snip.Api.AotConsumer;

/// <summary>
/// The consumer app, published once per test run: Snippy.Snip.Api is packed into a local feed with
/// release.yml's own command line, and a copy of the consumer template in a temporary directory is
/// published with <c>PublishAot=true</c> for the host RID. Every test reads this one result.
/// </summary>
internal sealed class PublishedConsumer
{
    private static readonly TimeSpan PackTimeout = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan PublishTimeout = TimeSpan.FromMinutes(30);
    private static readonly Lazy<PublishedConsumer> Instance = new(Create, LazyThreadSafetyMode.ExecutionAndPublication);

    private PublishedConsumer(string workDirectory, string publishDirectory, ProcessOutcome publish)
    {
        WorkDirectory = workDirectory;
        PublishDirectory = publishDirectory;
        Publish = publish;
    }

    /// <summary>Gets the published consumer, publishing it on first use.</summary>
    public static PublishedConsumer Current => Instance.Value;

    /// <summary>Gets the temporary directory holding the feed, the consumer copy and its publish output.</summary>
    public string WorkDirectory { get; }

    /// <summary>Gets the directory <c>dotnet publish</c> wrote to.</summary>
    public string PublishDirectory { get; }

    /// <summary>Gets what <c>dotnet publish</c> did.</summary>
    public ProcessOutcome Publish { get; }

    /// <summary>Gets the path of the native executable.</summary>
    public string ExecutablePath => Path.Combine(PublishDirectory, "AotConsumer" + (OperatingSystem.IsWindows() ? ".exe" : string.Empty));

    /// <summary>Gets the lines of the publish output that are an AOT or trim warning, or any warning.</summary>
    public IReadOnlyList<string> WarningLines => [.. Publish.Output.Split('\n').Where(IsWarning).Select(line => line.TrimEnd('\r'))];

    /// <summary>Deletes the temporary directory.</summary>
    public static void Cleanup()
    {
        if (Instance.IsValueCreated)
        {
            TryDelete(Instance.Value.WorkDirectory);
        }
    }

    /// <summary>The <c>dotnet publish</c> arguments of the one shared publish. They never switch debug info or symbols off.</summary>
    /// <param name="outputDirectory">The directory to publish to.</param>
    /// <returns>The arguments.</returns>
    public static IReadOnlyList<string> PublishArguments(string outputDirectory) =>
        ["publish", "-c", "Release", "-r", HostRuntimeIdentifier(), "-p:PublishAot=true", "-o", outputDirectory];

    /// <summary>The host's runtime identifier, as <c>dotnet publish -r</c> takes it.</summary>
    /// <returns>The RID.</returns>
    public static string HostRuntimeIdentifier()
    {
        string os = OperatingSystem.IsWindows() ? "win" : OperatingSystem.IsMacOS() ? "osx" : "linux";
        string architecture = System.Runtime.InteropServices.RuntimeInformation.OSArchitecture switch
        {
            System.Runtime.InteropServices.Architecture.Arm64 => "arm64",
            System.Runtime.InteropServices.Architecture.X64 => "x64",
            var other => throw new PlatformNotSupportedException($"No Native AOT runtime identifier for {other}."),
        };
        return os + "-" + architecture;
    }

    private static bool IsWarning(string line) =>
        Regex.IsMatch(line, @"\bIL[23]\d{3}\b") || Regex.IsMatch(line, @"(^|[:\s])warning\s+[A-Za-z]+\d+", RegexOptions.IgnoreCase) || Regex.IsMatch(line, @":\s*warning\b", RegexOptions.IgnoreCase);

    private static PublishedConsumer Create()
    {
        string root = FindRepositoryRoot();
        string work = Path.Combine(Path.GetTempPath(), "snip-aot-" + Guid.NewGuid().ToString("N")[..12]);
        Directory.CreateDirectory(work);
        try
        {
            // A version no earlier run can have left in the global packages folder.
            string version = "0.0.0-aot." + Guid.NewGuid().ToString("N")[..10];
            string feed = Path.Combine(work, "feed");

            // --artifacts-path keeps this pack's bin and obj out of the checkout, where other test projects build
            // and read the same bin/Release and obj/Release at the same time (BL-565).
            string artifacts = Path.Combine(work, "artifacts");
            ProcessOutcome pack = ProcessRunner.Run(
                "dotnet",
                ["pack", Path.Combine("Hosts", "Api", "Snip.Api"), "-c", "Release", "-p:Version=" + version, "-p:BundledProjectReferencesPrivateAssets=all", "--artifacts-path", artifacts, "-o", feed],
                root,
                PackTimeout);
            Assert.AreEqual(0, pack.ExitCode, "dotnet pack of Snippy.Snip.Api failed:" + Environment.NewLine + pack.Output);

            string consumer = Path.Combine(work, "consumer");
            Directory.CreateDirectory(consumer);
            string templates = Path.Combine(AppContext.BaseDirectory, "Consumer");
            File.WriteAllText(
                Path.Combine(consumer, "AotConsumer.csproj"),
                File.ReadAllText(Path.Combine(templates, "AotConsumer.csproj.template")).Replace("@SNIP_API_VERSION@", version, StringComparison.Ordinal));
            File.Copy(Path.Combine(templates, "Program.cs.template"), Path.Combine(consumer, "Program.cs"));

            // Snippy.* comes from the local feed alone; nuget.org is mapped only to the packages the
            // SDK itself needs for a native publish (the ILCompiler and runtime packs), which a clean
            // machine has no other source for.
            File.WriteAllText(
                Path.Combine(consumer, "NuGet.config"),
                $"""
                <?xml version="1.0" encoding="utf-8"?>
                <configuration>
                  <packageSources>
                    <clear />
                    <add key="local" value="{feed}" />
                    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
                  </packageSources>
                  <packageSourceMapping>
                    <packageSource key="local"><package pattern="Snippy.*" /></packageSource>
                    <packageSource key="nuget.org"><package pattern="*" /></packageSource>
                  </packageSourceMapping>
                </configuration>
                """);

            string publishDirectory = Path.Combine(consumer, "out");
            ProcessOutcome publish = ProcessRunner.Run(
                "dotnet",
                PublishArguments(publishDirectory),
                consumer,
                PublishTimeout,
                VswhereDirectory());
            return new PublishedConsumer(work, publishDirectory, publish);
        }
        catch
        {
            TryDelete(work);
            throw;
        }
    }

    // The AOT linker finds MSVC through vswhere, which must be on PATH; release.yml adds this folder.
    private static string? VswhereDirectory()
    {
        if (!OperatingSystem.IsWindows())
        {
            return null;
        }

        string? programFiles = Environment.GetEnvironmentVariable("ProgramFiles(x86)");
        string directory = Path.Combine(programFiles ?? @"C:\Program Files (x86)", "Microsoft Visual Studio", "Installer");
        return File.Exists(Path.Combine(directory, "vswhere.exe")) ? directory : null;
    }

    private static string FindRepositoryRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Snip.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new DirectoryNotFoundException("Snip.slnx was not found above " + AppContext.BaseDirectory);
    }

    private static void TryDelete(string directory)
    {
        try
        {
            Directory.Delete(directory, recursive: true);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
