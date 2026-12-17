namespace Snip.Miller.Dsl.Functions;

/// <summary>A system runner that starts nothing: it echoes what it was asked to run.</summary>
internal sealed class FakeSystemRunner : IMillerSystemRunner
{
    public string? HostName => "fakehost";

    public string OperatingSystemName => "fakeos";

    public string? RunShellCommand(string commandLine) => $"shell: {commandLine}";

    public string? RunProgram(MillerProgramRequest request) => $"program: {request.Program} {string.Join(' ', request.Arguments)}";
}
