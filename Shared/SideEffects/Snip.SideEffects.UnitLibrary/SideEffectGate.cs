using System.Collections.Concurrent;
using System.Diagnostics;

namespace Snip.SideEffects;

/// <summary>
/// The only way Snip's commands start a program or create, change or delete a file. It is open until a host whose
/// caller is not the user, the MCP server, closes it for the whole process; nothing opens it again (ADR-0187).
/// </summary>
/// <remarks>
/// Whether it is closed belongs to the process, not to a call, so no thread, task or callback a command starts can miss it.
/// </remarks>
public sealed class SideEffectGate
{
    private readonly AsyncLocal<ConcurrentQueue<string>?> currentRefusals = new();
    private volatile bool isClosed;

    /// <summary>Initializes a new instance of the <see cref="SideEffectGate"/> class that is open.</summary>
    internal SideEffectGate()
    {
    }

    /// <summary>Gets the gate every command of this process goes through.</summary>
    public static SideEffectGate ForThisProcess { get; } = new();

    /// <summary>Refuses every program start and file change from now on, for the rest of the process.</summary>
    public void Close() => isClosed = true;

    /// <summary>
    /// Starts a list of what is refused to the caller and to the threads and tasks it starts from now on, so that a host can
    /// report a refusal that the command itself did not.
    /// </summary>
    /// <returns>The list, which grows as the gate refuses.</returns>
    public IReadOnlyCollection<string> CollectRefusals()
    {
        ConcurrentQueue<string> refusals = new();
        currentRefusals.Value = refusals;
        return refusals;
    }

    /// <summary>Starts <paramref name="process"/>, as <see cref="Process.Start()"/> does.</summary>
    /// <param name="process">The process, with its start information set.</param>
    /// <returns>Whether a new process was started.</returns>
    /// <exception cref="SideEffectRefusedException">The gate is closed.</exception>
    public bool Start(Process process)
    {
        ArgumentNullException.ThrowIfNull(process);
        ThrowIfProgramRefused(process.StartInfo.FileName);
        return process.Start();
    }

    /// <summary>
    /// Opens a file, as <see cref="FileStream(string, FileStreamOptions)"/> does. A closed gate lets through only opening an
    /// existing file to read it.
    /// </summary>
    /// <param name="path">The file.</param>
    /// <param name="options">How to open it.</param>
    /// <returns>The open file.</returns>
    /// <exception cref="SideEffectRefusedException">The gate is closed and opening the file could create, change or delete it.</exception>
    public FileStream OpenFile(string path, FileStreamOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (!OnlyReads(options))
        {
            ThrowIfFileChangeRefused(path);
        }

        return new FileStream(path, options);
    }

    /// <summary>Moves a file, as <see cref="File.Move(string, string, bool)"/> does.</summary>
    /// <param name="source">The file to move.</param>
    /// <param name="target">Its new path.</param>
    /// <param name="replaceExisting">Whether a file already at <paramref name="target"/> is replaced.</param>
    /// <exception cref="SideEffectRefusedException">The gate is closed.</exception>
    public void MoveFile(string source, string target, bool replaceExisting)
    {
        ThrowIfFileChangeRefused(target);
        File.Move(source, target, replaceExisting);
    }

    /// <summary>Deletes a file, as <see cref="File.Delete(string)"/> does.</summary>
    /// <param name="path">The file.</param>
    /// <exception cref="SideEffectRefusedException">The gate is closed.</exception>
    public void DeleteFile(string path)
    {
        ThrowIfFileChangeRefused(path);
        File.Delete(path);
    }

    /// <summary>Throws when the gate is closed; for code that starts a program in a way <see cref="Start"/> cannot.</summary>
    /// <param name="program">The program, as the refusal names it.</param>
    /// <exception cref="SideEffectRefusedException">The gate is closed.</exception>
    public void ThrowIfProgramRefused(string program) => ThrowIfClosed($"refused to start the program \"{program}\"");

    /// <summary>Throws when the gate is closed; for code that changes a file in a way the other members cannot.</summary>
    /// <param name="path">The file, as the refusal names it.</param>
    /// <exception cref="SideEffectRefusedException">The gate is closed.</exception>
    public void ThrowIfFileChangeRefused(string path) => ThrowIfClosed($"refused to write the file \"{path}\"");

    private static bool OnlyReads(FileStreamOptions options) =>
        options is { Mode: FileMode.Open, Access: FileAccess.Read } && !options.Options.HasFlag(FileOptions.DeleteOnClose);

    private void ThrowIfClosed(string refusal)
    {
        if (isClosed)
        {
            currentRefusals.Value?.Enqueue(refusal);
            throw new SideEffectRefusedException(refusal);
        }
    }
}
