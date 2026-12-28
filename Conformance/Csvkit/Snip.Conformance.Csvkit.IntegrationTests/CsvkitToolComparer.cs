using System.Text;

namespace Snip.Conformance.Csvkit;

/// <summary>
/// Runs one csvkit tool and <c>snip csv</c> with that tool's name on the same fixture, and asserts that exit code,
/// standard output, standard error and, unless <see cref="ComparesWrittenFiles" /> is false, the files each leaves are
/// the same byte for byte.
/// </summary>
/// <param name="tool">The csvkit executable's name, such as <c>csvcut</c>.</param>
/// <param name="fixture">The files both programs run beside. Every line ending is written out, so the bytes are the same on every platform.</param>
/// <remarks>
/// csvkit publishes no binary (ADR-0015, ADR-0066), so every case ends Inconclusive until <c>SNIP_UPSTREAM_CSVKIT</c>
/// names the folder holding an installed csvkit 2.2.0's tools. Cases print file names only as they were typed.
/// </remarks>
internal sealed class CsvkitToolComparer(string tool, FixtureTreeBuilder fixture)
{
    private static readonly string SnipExecutablePath =
        Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "snip.exe" : "snip");

    // Fixes what the caller's environment would otherwise change: the width usage text wraps to, its colours, the
    // default input encoding, and the encoding Python writes its output in.
    private static readonly Dictionary<string, string?> FixedEnvironment = new()
    {
        ["COLUMNS"] = "80",
        ["FORCE_COLOR"] = null,
        ["NO_COLOR"] = null,
        ["PYTHON_COLORS"] = null,
        ["PYTHONIOENCODING"] = null,
        ["PYTHONUTF8"] = "1",
    };

    /// <summary>Gets a value indicating whether the files each program leaves are compared too. True unless set.</summary>
    public bool ComparesWrittenFiles { get; init; } = true;

    /// <summary>Gets the <c>PYTHONIOENCODING</c> both programs run with; null, as unless set, leaves it unset.</summary>
    public string? PythonIoEncoding { get; init; }

    /// <summary>
    /// Gets the arguments of a <c>csvsql</c> run that each program makes with its own csvsql before the tool runs;
    /// null, as unless set, when there is none.
    /// </summary>
    public IReadOnlyList<string>? CsvsqlArgumentsFirst { get; init; }

    /// <summary>Compares the two programs with empty standard input.</summary>
    /// <param name="context">The running test's context, whose cancellation stops the programs.</param>
    /// <param name="arguments">The tool's arguments.</param>
    /// <returns>A task that ends when both programs have been compared.</returns>
    public Task AssertMatchesAsync(TestContext context, params string[] arguments) =>
        AssertMatchesWithInputAsync(context, string.Empty, arguments);

    /// <summary>Compares the two programs, each reading the given text from standard input.</summary>
    /// <param name="context">The running test's context, whose cancellation stops the programs.</param>
    /// <param name="standardInput">The text both programs read, as UTF-8.</param>
    /// <param name="arguments">The tool's arguments.</param>
    /// <returns>A task that ends when both programs have been compared.</returns>
    public Task AssertMatchesWithInputAsync(TestContext context, string standardInput, params string[] arguments) =>
        AssertMatchesWithInputAsync(context, Encoding.UTF8.GetBytes(standardInput), arguments);

    /// <summary>Compares the two programs, each reading the given bytes from standard input.</summary>
    /// <param name="context">The running test's context, whose cancellation stops the programs.</param>
    /// <param name="standardInput">The bytes both programs read.</param>
    /// <param name="arguments">The tool's arguments.</param>
    /// <returns>A task that ends when both programs have been compared.</returns>
    public async Task AssertMatchesWithInputAsync(TestContext context, byte[] standardInput, params string[] arguments)
    {
        string? csvkitFolder = UpstreamEnvironment.Find("csvkit", Environment.GetEnvironmentVariable);
        if (csvkitFolder is null)
        {
            Assert.Inconclusive($"csvkit is not installed: set {UpstreamEnvironment.VariableName("csvkit")} with Set-DifferentialEnvironment.ps1.");
        }

        string toolPath = Path.Combine(csvkitFolder, OperatingSystem.IsWindows() ? tool + ".exe" : tool);
        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-conformance-csvkit-");
        try
        {
            DifferentialCase differentialCase = new(["csv", tool], arguments)
            {
                StandardInput = standardInput,
                Environment = new Dictionary<string, string?>(FixedEnvironment) { ["PYTHONIOENCODING"] = PythonIoEncoding },
                ComparesWrittenFiles = ComparesWrittenFiles,
            };
            IProcessRunner runner = CsvsqlArgumentsFirst is null
                ? new ChildProcessRunner()
                : new CsvsqlFirstProcessRunner(Path.Combine(csvkitFolder, OperatingSystem.IsWindows() ? "csvsql.exe" : "csvsql"), SnipExecutablePath, CsvsqlArgumentsFirst);
            DifferentialOutcome outcome = await new DifferentialHarness(runner, toolPath, SnipExecutablePath)
                .RunAsync(differentialCase, fixture, Path.Combine(temporary.FullName, "fixture"), context.CancellationToken);
            Assert.IsTrue(outcome.IsMatch, $"{tool} {string.Join(' ', arguments)}{Environment.NewLine}{outcome.DifferenceReport}");
        }
        finally
        {
            temporary.Delete(recursive: true);
        }
    }
}
