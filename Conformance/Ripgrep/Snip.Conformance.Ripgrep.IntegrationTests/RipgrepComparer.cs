using System.Text;

namespace Snip.Conformance.Ripgrep;

/// <summary>
/// Runs <c>snip search</c> and the pinned rg 16.0.0 on the same fixture, and asserts that rg ends with the expected
/// exit code and that snip's exit code, standard output and standard error are the same byte for byte.
/// </summary>
/// <remarks>
/// <para>
/// ripgrep's environment variables are removed and the home directory is an empty one, so neither the developer's
/// ripgrep configuration nor their git configuration and global git ignore file reach the programs. A case ends
/// Inconclusive until <c>SNIP_UPSTREAM_RIPGREP</c> names the pinned binary.
/// </para>
/// <para>
/// ripgrep searches files in parallel, so a case that prints more than one file passes <c>--sort path</c>.
/// The seconds in <c>--stats</c> and <c>--json</c> differ on every run and are masked (<see cref="RipgrepRunner" />).
/// </para>
/// </remarks>
internal static class RipgrepComparer
{
    private static readonly string SnipExecutablePath =
        Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "snip.exe" : "snip");

    // The tree Ripgrep.md was measured on, then data/ for the options. The empty .git directory makes ripgrep treat the
    // root as a git repository, so the .gitignore applies. Every line ending is written out.
    private static readonly FixtureTreeBuilder Fixture = new FixtureTreeBuilder()
        .AddDirectory(".git")
        .AddFile(".gitignore", "ignored/\n")
        .AddFile("src/main.rs", "fn main() {\n    println!(\"hello\");\n}\n")
        .AddFile("docs/readme.md", "# Readme\nHello world\n")
        .AddFile(".hidden/s.rs", "secret hello\n")
        .AddFile("ignored/skip.rs", "hello skip\n")
        .AddFile("bin.dat", "hel\0lo")
        .AddFile("one/a.txt", "a\n")
        .AddFile("data/a.txt", "alpha one\nbeta two\ngamma three\nalpha beta\n\ndelta 42 alpha\nlast alpha line that is rather longer than the others are\nend")
        .AddFile("data/b.txt", "ALPHA\nalphabet\nna\u00efve caf\u00e9\n\u03b1\u03b2\u03b3 alpha\n")
        .AddFile("data/bom.txt", "\ufeffalpha bom\n")
        .AddFile("data/crlf.txt", "alpha\r\nbeta\r\nalpha beta\r\n")
        .AddFile("data/latin1.txt", Encoding.Latin1.GetBytes("caf\u00e9 alpha\n"))
        .AddFile("utf16.txt", [0xff, 0xfe, .. Encoding.Unicode.GetBytes("alpha\n")])
        .AddFile("late.bin", "alpha\nx\0y\nalpha again\n")
        .AddFile("short.bin", "hi\n\0\nhi\n")
        .AddFile("gap.bin", "delta\n" + string.Concat(Enumerable.Repeat("x\n", 40_000)) + "\0\ndelta\n")
        .AddFile("patterns.txt", "alpha\nbeta\n")
        .AddFile("paths.txt", "data/a.txt\ndata/b.txt\n")
        .AddFile("empty.txt", string.Empty)
        .AddFile("ripgreprc", "# a comment\n--fixed-strings\n");

    /// <summary>Compares the two programs with no standard input, so a command line without a path searches the working directory.</summary>
    /// <param name="context">The running test's context, whose cancellation stops the programs.</param>
    /// <param name="exitCode">The exit code rg must end with.</param>
    /// <param name="arguments">The arguments after <c>rg</c> or <c>snip search</c>.</param>
    /// <returns>rg's result, which snip's equals.</returns>
    public static Task<ProcessResult> AssertMatchesAsync(TestContext context, int exitCode, params string[] arguments) =>
        AssertMatchesAsync(context, exitCode, new RipgrepRun(arguments));

    /// <summary>Compares the two programs on one run.</summary>
    /// <param name="context">The running test's context, whose cancellation stops the programs.</param>
    /// <param name="exitCode">The exit code rg must end with.</param>
    /// <param name="run">The command line, standard input and environment.</param>
    /// <returns>rg's result, which snip's equals.</returns>
    public static async Task<ProcessResult> AssertMatchesAsync(TestContext context, int exitCode, RipgrepRun run)
    {
        DifferentialOutcome outcome = await CompareAsync(context, run);

        Assert.AreEqual(exitCode, outcome.Upstream.ExitCode, $"rg {run}: {Encoding.UTF8.GetString(outcome.Upstream.StandardError.Span)}");
        Assert.IsTrue(outcome.IsMatch, $"rg {run}{Environment.NewLine}{outcome.DifferenceReport}");
        return outcome.Upstream;
    }

    /// <summary>Runs both programs, or ends the test Inconclusive when the pinned rg is not installed.</summary>
    /// <param name="context">The running test's context, whose cancellation stops the programs.</param>
    /// <param name="run">The command line, standard input and environment.</param>
    /// <returns>Both results and their differences.</returns>
    public static async Task<DifferentialOutcome> CompareAsync(TestContext context, RipgrepRun run)
    {
        string? rgPath = UpstreamEnvironment.Find("ripgrep", Environment.GetEnvironmentVariable);
        if (rgPath is null)
        {
            Assert.Inconclusive($"The pinned rg is not installed: set {UpstreamEnvironment.VariableName("ripgrep")} with Set-DifferentialEnvironment.ps1.");
        }

        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-conformance-ripgrep-");
        try
        {
            string emptyHome = temporary.CreateSubdirectory("home").FullName;
            DifferentialCase differentialCase = new(["search"], run.Arguments)
            {
                StandardInput = Encoding.UTF8.GetBytes(run.StandardInput ?? string.Empty),
                Environment = EnvironmentOf(run, emptyHome),
            };
            RipgrepRunner runner = new(new ChildProcessRunner(), hasStandardInput: run.StandardInput is not null);
            return await new DifferentialHarness(runner, rgPath, SnipExecutablePath)
                .RunAsync(differentialCase, Fixture, Path.Combine(temporary.FullName, "fixture"), context.CancellationToken);
        }
        finally
        {
            temporary.Delete(recursive: true);
        }
    }

    private static Dictionary<string, string?> EnvironmentOf(RipgrepRun run, string emptyHome)
    {
        Dictionary<string, string?> environment = new()
        {
            ["RIPGREP_CONFIG_PATH"] = null,
            ["RIPGREP_THREADS"] = null,
            ["NO_COLOR"] = null,
            ["TERM"] = null,
            ["WSL_DISTRO_NAME"] = null,
            ["HOME"] = emptyHome,
            ["USERPROFILE"] = emptyHome,
            ["XDG_CONFIG_HOME"] = null,
        };
        foreach ((string name, string value) in run.Environment)
        {
            environment[name] = value;
        }

        return environment;
    }
}
