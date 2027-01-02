namespace Snip.Diff;

/// <summary>Starts the program that paginates, for <c>-l</c>.</summary>
internal interface IDiffPager
{
    /// <summary>Starts it, with <paramref name="title"/> as the heading of its pages.</summary>
    /// <param name="program">The program's full path.</param>
    /// <param name="title">The heading, one argument however it is spelled.</param>
    /// <param name="output">Takes what it writes to standard output.</param>
    /// <param name="error">Takes what it writes to standard error.</param>
    /// <param name="cancellation">Stops it.</param>
    /// <returns>The running program.</returns>
    /// <exception cref="System.ComponentModel.Win32Exception">It cannot be started.</exception>
    IDiffPagerRun Start(string program, string title, Action<byte[], int> output, Action<string> error, CancellationToken cancellation);
}

/// <summary>A running paginating program. Disposing one that has not finished stops it.</summary>
internal interface IDiffPagerRun : IDisposable
{
    /// <summary>Gives it bytes to paginate; one that reads no more loses them.</summary>
    /// <param name="bytes">The bytes.</param>
    void Write(ReadOnlySpan<byte> bytes);

    /// <summary>Ends its input and waits until all it writes is taken.</summary>
    /// <returns>Its exit status.</returns>
    int Finish();
}

/// <summary>Trouble that ends the whole run, not only one comparison.</summary>
internal sealed class DiffFatalException(string message) : Exception(message);

/// <summary>
/// One comparison's output on its way through <c>pr</c>, which is started when there is first something for it, after
/// <see cref="SideEffects.SideEffectGate"/> allows it. The pinned Windows build has no <c>pr</c>, so on Windows none is started
/// (ADR-0597).
/// </summary>
/// <param name="pager">Starts the program.</param>
/// <param name="title">The heading of its pages.</param>
/// <param name="windows">Whether to answer as the Windows build does.</param>
/// <param name="output">Takes what the program writes.</param>
/// <param name="error">Takes what it complains of.</param>
/// <param name="cancellation">Stops it.</param>
internal sealed class DiffPage(
    IDiffPager pager,
    string title,
    bool windows,
    Action<byte[], int> output,
    Action<string> error,
    CancellationToken cancellation) : IDisposable
{
    /// <summary>The program, by its full path, so that no search can find another.</summary>
    public const string Program = "/usr/bin/pr";

    private const int CouldNotBeInvoked = 126;
    private const int NotFound = 127;
    private const int NoSuchFileError = 2;

    private IDiffPagerRun? run;

    /// <summary>Gives the program bytes.</summary>
    /// <param name="bytes">The bytes.</param>
    public void Write(ReadOnlySpan<byte> bytes) => (run ??= Start()).Write(bytes);

    /// <summary>Waits for the program to end.</summary>
    /// <param name="startEmpty">Whether it is run even when there was nothing for it.</param>
    /// <exception cref="DiffFatalException">It failed.</exception>
    public void Finish(bool startEmpty)
    {
        if (startEmpty)
        {
            run ??= Start();
        }

        if (run?.Finish() is { } status && status != 0)
        {
            throw Failure(HowItFailed(status));
        }
    }

    // A shell's two statuses for a program it could not run have their own words.
    private static string HowItFailed(int status) => status switch
    {
        CouldNotBeInvoked => "could not be invoked",
        NotFound => "not found",
        _ => $"failed (exit status {status})",
    };

    public void Dispose() => run?.Dispose();

    private IDiffPagerRun Start()
    {
        if (windows)
        {
            throw Failure("not found");
        }

        // Who refused says so (SideEffectRefusingCommand), as for the other commands: a line here would say it twice.
        if (SideEffects.SideEffectGate.FindProgramRefusal(Program) is not null)
        {
            throw new DiffFatalException(string.Empty);
        }

        try
        {
            return pager.Start(Program, title, output, error, cancellation);
        }
        catch (System.ComponentModel.Win32Exception failure)
        {
            throw Failure(failure.NativeErrorCode == NoSuchFileError ? "not found" : "could not be invoked");
        }
    }

    private static DiffFatalException Failure(string how) => new($"diff: subsidiary program '{Program}' {how}\n");
}
