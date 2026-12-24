namespace Snip.Miller.Dsl.Functions.SystemFunctions;

/// <summary>A system runner whose answers a test sets, and which records what it was asked to run.</summary>
internal sealed class ScriptedSystemRunner : IMillerSystemRunner
{
    public string? HostName { get; set; }

    public string OperatingSystemName { get; set; } = "windows";

    public string? Output { get; set; }

    public bool CommandsAreDisabled { get; set; }

    public string? LastCommandLine { get; private set; }

    public MillerProgramRequest? LastRequest { get; private set; }

    public string? RunShellCommand(string commandLine)
    {
        this.LastCommandLine = commandLine;
        return this.Output;
    }

    public string? RunProgram(MillerProgramRequest request)
    {
        this.LastRequest = request;
        return this.Output;
    }
}
