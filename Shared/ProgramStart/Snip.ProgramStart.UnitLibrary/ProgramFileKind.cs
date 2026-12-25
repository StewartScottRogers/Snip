namespace Snip.ProgramStart;

/// <summary>What is at a path, as far as starting it goes.</summary>
public enum ProgramFileKind
{
    /// <summary>Nothing.</summary>
    Missing,

    /// <summary>A directory.</summary>
    Directory,

    /// <summary>A file nobody may execute; never on Windows.</summary>
    NotExecutable,

    /// <summary>A file that can be started, or on Windows any file.</summary>
    Executable,
}
