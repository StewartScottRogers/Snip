using Snip.Command.Abstractions;
using Snip.Miller.Dsl.Evaluator;
using Snip.Miller.Dsl.Functions;
using Snip.Miller.VerbWiring;

namespace Snip.Miller;

/// <summary>
/// The surroundings a test runs <c>snip data</c> in: files and environment variables in dictionaries, commands that
/// are never run (their input is kept), UTC as the only time zone, a fixed clock and the Windows build's platform.
/// <see cref="Run"/> runs a command line and gives what mlr's exit code, standard output and standard error would be.
/// </summary>
internal sealed class FakeMillerSystem : IDslEnvironmentVariables, IMillerProcesses, IMillerTimeZoneLookup
{
    public const string InCsv = "a,b\n1,2\n3,4\n";

    public FakeMillerSystem()
    {
        this.Files.Files["in.csv"] = InCsv;
    }

    public FakeMillerFiles Files { get; } = new();

    public Dictionary<string, string> Variables { get; } = new(StringComparer.Ordinal) { ["MLRRC"] = "__none__" };

    /// <summary>Gets the verbs snip has ported, which a test may take one from or add one to.</summary>
    public Dictionary<string, IMillerVerb> PortedVerbs { get; } = new(MillerVerbCatalogue.Ported, StringComparer.Ordinal);

    public List<(string Command, string Input)> Pipes { get; } = [];

    /// <summary>Gets every command and program the run started, in order; <see cref="Pipes"/> has only the ended ones.</summary>
    public List<string> StartedPrograms { get; } = [];

    public string? HostName => "fakehost";

    public string OperatingSystemName => "windows";

    /// <summary>Gets or sets a value indicating whether standard output is a terminal.</summary>
    public bool OutputIsTerminal { get; set; }

    public MillerSystem System => new(this, this.Files, this, this, TimeProvider.System, "windows/amd64", _ => this.OutputIsTerminal);

    public static (int ExitCode, string Output, string Error) RunWith(FakeMillerSystem system, string standardInput, params string[] arguments)
    {
        using StringWriter output = new();
        using StringWriter error = new();
        using StringReader input = new(standardInput);
        int exitCode = new MillerCommand(system.System, system.PortedVerbs).Run(new SnipInvocation(arguments, input, output, error, CancellationToken.None));
        return (exitCode, output.ToString(), error.ToString());
    }

    public static (int ExitCode, string Output, string Error) Run(params string[] arguments) => RunWith(new FakeMillerSystem(), string.Empty, arguments);

    public string? Get(string name) => this.Variables.GetValueOrDefault(name);

    public void Set(string name, string value) => this.Variables[name] = value;

    public void Unset(string name) => this.Variables.Remove(name);

    public string? RunShellCommand(string commandLine)
    {
        this.StartedPrograms.Add(commandLine);
        return "ran " + commandLine + "\n";
    }

    public string? RunProgram(MillerProgramRequest request)
    {
        this.StartedPrograms.Add(request.Program);
        return null;
    }

    public TextWriter Start(string command)
    {
        this.StartedPrograms.Add(command);
        return new PipeWriter(this, command);
    }

    public TimeZoneInfo? FindTimeZone(string name) => name == "UTC" ? TimeZoneInfo.Utc : null;

    private sealed class PipeWriter(FakeMillerSystem system, string command) : StringWriter
    {
        protected override void Dispose(bool disposing)
        {
            system.Pipes.Add((command, this.ToString()));
            base.Dispose(disposing);
        }
    }
}
