namespace Snip.Gdu.Tui.Processes;

/// <summary>Starts the programs the keys run.</summary>
public interface IChildProcesses
{
    /// <summary>Runs a program on this process's own standard streams and waits for it (gdu's shell). Give the terminal back first.</summary>
    /// <param name="request">The program.</param>
    ChildProcessResult RunOnTerminal(ChildProcessRequest request);

    /// <summary>Runs a program away from the terminal, sends it its input and waits for it (gdu's clipboard and trash commands).</summary>
    /// <param name="request">The program.</param>
    ChildProcessResult Run(ChildProcessRequest request);

    /// <summary>Starts a program away from the terminal and does not wait (gdu's opening of an item).</summary>
    /// <param name="request">The program.</param>
    ChildProcessResult Start(ChildProcessRequest request);

    /// <summary>Finds a program by its name, as Go's <c>exec.LookPath</c> does.</summary>
    /// <param name="name">The name.</param>
    /// <returns>Its path, or <see langword="null"/> when <c>PATH</c> has none.</returns>
    string? Find(string name);
}
