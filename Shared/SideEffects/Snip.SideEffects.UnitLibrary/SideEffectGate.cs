namespace Snip.SideEffects;

/// <summary>
/// Asked before a command writes a file, starts a program or takes over the terminal. It allows everything, except
/// inside <see cref="StartRefusing"/>, which a host uses when its caller is not the user (ADR-0213).
/// </summary>
public static class SideEffectGate
{
    // Flows into the threads and tasks a command starts, and never into another host's run in the same process.
    private static readonly AsyncLocal<SideEffectRefusalScope?> Current = new();

    /// <summary>Gets a value indicating whether file writes, programs and the terminal are refused here.</summary>
    public static bool IsRefusing => Current.Value is not null;

    /// <summary>Refuses every file write, program and use of the terminal by this caller and what it starts, until the result is disposed.</summary>
    /// <returns>The scope, which keeps the first refusal.</returns>
    public static SideEffectRefusalScope StartRefusing()
    {
        SideEffectRefusalScope? previous = Current.Value;
        SideEffectRefusalScope scope = new(() => Current.Value = previous);
        Current.Value = scope;
        return scope;
    }

    /// <summary>Asks whether a file may be created, changed or deleted.</summary>
    /// <param name="path">The file.</param>
    /// <returns>Why not, or <see langword="null"/> when it may.</returns>
    public static string? FindFileWriteRefusal(string path) => Find($"writing the file '{path}'");

    /// <summary>Asks whether a program may be started.</summary>
    /// <param name="program">The program, or the command line a shell would run.</param>
    /// <returns>Why not, or <see langword="null"/> when it may.</returns>
    public static string? FindProgramRefusal(string program) => Find($"running '{program}'");

    /// <summary>Throws when a file may not be created, changed or deleted.</summary>
    /// <param name="path">The file.</param>
    /// <exception cref="SideEffectRefusedException">File writes are refused here.</exception>
    public static void ThrowIfFileWriteRefused(string path) => ThrowIf(FindFileWriteRefusal(path));

    /// <summary>Throws when a program may not be started.</summary>
    /// <param name="program">The program, or the command line a shell would run.</param>
    /// <exception cref="SideEffectRefusedException">Programs are refused here.</exception>
    public static void ThrowIfProgramRefused(string program) => ThrowIf(FindProgramRefusal(program));

    /// <summary>Throws when the terminal may not be opened.</summary>
    /// <exception cref="SideEffectRefusedException">The terminal is refused here.</exception>
    public static void ThrowIfTerminalRefused() => ThrowIf(Find("opening the terminal"));

    private static string? Find(string sideEffect) => Current.Value?.Refuse(sideEffect);

    private static void ThrowIf(string? refusal)
    {
        if (refusal is not null)
        {
            throw new SideEffectRefusedException(refusal);
        }
    }
}
