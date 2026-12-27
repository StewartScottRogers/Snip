using System.Text;
using Snip.Miller.Dsl.Functions;

namespace Snip.Miller.Dsl.Evaluator;

/// <summary>
/// The fakes a test runs <c>put</c> and <c>filter</c> against: an environment in a dictionary,
/// program files in a dictionary, one text buffer standard output and the records both go to, in the
/// order mlr 6.24.0 writes them, another for what redirects write ahead of the records, and fake
/// files, commands and record writers for redirects.
/// </summary>
internal sealed class DslTestEnvironment : IDslTextOutput, IDslEnvironmentVariables, IDslProgramFileReader
{
    public DslTestEnvironment()
    {
        MillerFunctionContext context = new(TimeProvider.System, new FakeTimeZones(), new FakeSystem(), new FakeFileStatus());
        MillerFunctionRegistry functions = MillerFunctionRegistrars.CreateRegistry();
        this.RecordWriters = new FakeRecordWriters(functions, context);
        this.Environment = new DslVerbEnvironment(
            functions, context, this, this, this, new DslSeparators(), new DslRedirectSeams(this.Files, this.Pipes, this.RecordWriters));
    }

    public DslVerbEnvironment Environment { get; }

    public StringBuilder StandardOutput { get; } = new();

    public StringBuilder StandardOutputAheadOfRecords { get; } = new();

    public FakeOutputFiles Files { get; } = new();

    public FakeOutputPipes Pipes { get; } = new();

    public FakeRecordWriters RecordWriters { get; }

    public StringBuilder StandardError { get; } = new();

    public Dictionary<string, string> Variables { get; } = new(StringComparer.Ordinal);

    public Dictionary<string, IReadOnlyList<string>> ProgramFiles { get; } = new(StringComparer.Ordinal);

    public void WriteStandardOutput(string text) => this.StandardOutput.Append(text);

    public void WriteStandardOutputAheadOfRecords(string text) => this.StandardOutputAheadOfRecords.Append(text);

    public void WriteStandardError(string text) => this.StandardError.Append(text);

    public void WriteErrorMessage(string text) => this.StandardError.Append(text);

    public string? Get(string name) => this.Variables.GetValueOrDefault(name);

    public void Set(string name, string value) => this.Variables[name] = value;

    public void Unset(string name) => this.Variables.Remove(name);

    public IReadOnlyList<string> ReadPrograms(string path) =>
        this.ProgramFiles.TryGetValue(path, out IReadOnlyList<string>? programs)
            ? programs
            : throw new IOException($"GetFileAttributesEx {path}: The system cannot find the file specified.");

    private sealed class FakeTimeZones : IMillerTimeZoneLookup
    {
        public TimeZoneInfo? FindTimeZone(string name) => name == "UTC" ? TimeZoneInfo.Utc : null;
    }

    private sealed class FakeSystem : IMillerSystemRunner
    {
        public string? HostName => "fakehost";

        public string OperatingSystemName => "fakeos";

        public string? RunShellCommand(string commandLine) => null;

        public string? RunProgram(MillerProgramRequest request) => null;
    }

    private sealed class FakeFileStatus : IMillerFileStatusReader
    {
        public MillerFileStatus? ReadStatus(string path) => null;
    }
}
