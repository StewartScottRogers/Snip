using System.Diagnostics;
using System.Text;

namespace Snip.Api.Debugging;

/// <summary>
/// What the tests share: Snippy.Snip.Api packed twice from this checkout, so each test reads the same packages and
/// the two packs never run at once. Their bin and obj are in the temporary work folder, never the checkout's, which other
/// test projects build and read at the same time (BL-565). The packs happen once, on first use.
/// </summary>
internal sealed record PackedApi(string RepositoryRoot, string Commit, string Version, string FeedA, string FeedB)
{
    public const string Repository = "StewartScottRogers/Snip";

    private static readonly Lazy<Task<PackedApi>> Shared = new(PackAsync);

    private static readonly string WorkRoot = Path.Combine(Path.GetTempPath(), "snip-debugging-" + Guid.NewGuid().ToString("N"));

    public static Task<PackedApi> GetAsync() => Shared.Value;

    public static string NewWorkFolder(string name)
    {
        string path = Path.Combine(WorkRoot, name);
        Directory.CreateDirectory(path);
        return path;
    }

    public static void DeleteWorkRoot()
    {
        if (Directory.Exists(WorkRoot))
        {
            Directory.Delete(WorkRoot, recursive: true);
        }
    }

    public string NupkgPath(string feed) => Path.Combine(feed, $"Snippy.Snip.Api.{Version}.nupkg");

    public string SnupkgPath(string feed) => Path.Combine(feed, $"Snippy.Snip.Api.{Version}.snupkg");

    /// <summary>Runs a child process to its end and returns its exit code and both streams.</summary>
    public static async Task<(int ExitCode, string Output, string Error)> RunAsync(string fileName, IEnumerable<string> arguments, string workingDirectory)
    {
        ProcessStartInfo start = new(fileName)
        {
            WorkingDirectory = workingDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            RedirectStandardInput = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };
        foreach (string argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        start.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
        start.Environment["DOTNET_NOLOGO"] = "1";
        start.Environment["DOTNET_SKIP_FIRST_TIME_EXPERIENCE"] = "1";
        start.Environment["MSBUILDDISABLENODEREUSE"] = "1";
        using Process process = Process.Start(start)!;
        process.StandardInput.Close();
        Task<string> output = process.StandardOutput.ReadToEndAsync();
        Task<string> error = process.StandardError.ReadToEndAsync();
        using CancellationTokenSource timeout = new(TimeSpan.FromMinutes(15));
        try
        {
            await process.WaitForExitAsync(timeout.Token);
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            throw;
        }

        return (process.ExitCode, await output, await error);
    }

    private static async Task<PackedApi> PackAsync()
    {
        string root = FindRepositoryRoot();
        (int gitExit, string gitOutput, string gitError) = await RunAsync("git", ["rev-parse", "HEAD"], root);
        Assert.AreEqual(0, gitExit, gitError);
        string commit = gitOutput.Trim();
        const string version = "0.0.0-debugtest";
        string feedA = NewWorkFolder("feed-a");
        string feedB = NewWorkFolder("feed-b");

        // Both packs build into one folder: a PDB names its generated sources by path, so two would differ.
        string artifacts = NewWorkFolder("artifacts");

        // Two packs of one commit, each after a full rebuild (dotnet pack has no --no-incremental), one after the other.
        // release.yml's own pack command line (after that rebuild, so it compiles nothing more), plus
        // ContinuousIntegrationBuild=true so the PDBs carry the /_/ source root Source Link maps (a local build keeps
        // the machine's own paths, which no URL can map) and -p:Version so the package name is known.
        string[] shared = [$"-p:Version={version}", "-p:BundledProjectReferencesPrivateAssets=all", "-p:ContinuousIntegrationBuild=true", "--artifacts-path", artifacts];
        foreach (string feed in new[] { feedA, feedB })
        {
            string[] build = ["build", "Hosts/Api/Snip.Api", "-c", "Release", "--no-incremental", "-nodeReuse:false", .. shared];
            string[] pack = ["pack", "Hosts/Api/Snip.Api", "-c", "Release", "-nodeReuse:false", .. shared, "-o", feed];
            foreach (string[] command in new[] { build, pack })
            {
                (int exit, string output, string error) = await RunAsync("dotnet", command, root);
                Assert.AreEqual(0, exit, "dotnet " + command[0] + " failed:" + Environment.NewLine + output + error);
            }
        }

        return new PackedApi(root, commit, version, feedA, feedB);
    }

    private static string FindRepositoryRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Snip.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("Snip.slnx was not found above " + AppContext.BaseDirectory);
    }
}

/// <summary>Deletes the temporary folders the tests made once every test has finished.</summary>
[TestClass]
public static class TemporaryFolderCleanup
{
    /// <summary>Removes the shared work folder.</summary>
    [AssemblyCleanup]
    public static void DeleteWorkFolders() => PackedApi.DeleteWorkRoot();
}
