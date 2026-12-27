using Snip.Miller.Dsl.Functions;

namespace Snip.Miller;

/// <summary>
/// Processes that start no program whose name, arguments, directory, variables or command line .NET would change (<see cref="NonUtf8Text"/>):
/// <c>system</c> and <c>exec</c> give <c>(error)</c>, a <c>| command</c> or <c>tee -p</c> stops the run, and a <c>--prepipex</c> input does not open.
/// </summary>
/// <param name="processes">The processes that start what is not refused.</param>
/// <param name="windows">Whether this is Windows, where nothing is refused.</param>
/// <param name="copyVariables">Adds the variables a program gets to a dictionary; the DSL can set one to a value from a record.</param>
internal sealed class NonUtf8CommandRefusingProcesses(IMillerProcesses processes, bool windows, Action<IDictionary<string, string?>> copyVariables)
    : IMillerProcesses
{
    /// <inheritdoc/>
    public string? HostName => processes.HostName;

    /// <inheritdoc/>
    public string OperatingSystemName => processes.OperatingSystemName;

    /// <inheritdoc/>
    public bool CommandsAreDisabled => processes.CommandsAreDisabled;

    /// <inheritdoc/>
    public bool ShellIsCmd => processes.ShellIsCmd;

    /// <inheritdoc/>
    public string? RunShellCommand(string commandLine) => this.IsRefused([commandLine]) ? null : processes.RunShellCommand(commandLine);

    /// <inheritdoc/>
    public string? RunProgram(MillerProgramRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        IEnumerable<string?> texts = [request.Program, request.WorkingDirectory, .. request.Arguments, .. request.Environment ?? []];
        return this.IsRefused(texts) ? null : processes.RunProgram(request);
    }

    /// <inheritdoc/>
    public TextWriter Start(string command)
    {
        this.ThrowIfRefused(command);
        return processes.Start(command);
    }

    /// <inheritdoc/>
    public Stream StartReading(string command, string? inputFile, TextReader standardInput)
    {
        this.ThrowIfRefused(command);
        return processes.StartReading(command, inputFile, standardInput);
    }

    /// <inheritdoc/>
    public void EndCommands() => processes.EndCommands();

    private void ThrowIfRefused(string command)
    {
        if (this.IsRefused([command]))
        {
            throw new IOException(NonUtf8Text.CommandReason);
        }
    }

    private bool IsRefused(IEnumerable<string?> texts)
    {
        Dictionary<string, string?> variables = new(StringComparer.Ordinal);
        copyVariables(variables);
        return texts.Concat(variables.Values).Any(text => NonUtf8Text.IsRefused(windows, text));
    }
}
