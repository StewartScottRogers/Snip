namespace Snip.Fzf.Process.Running;

/// <summary>What a path is to someone who wants to run it.</summary>
internal enum FzfProgramFile
{
    /// <summary>Nothing is there.</summary>
    Missing,

    /// <summary>A directory.</summary>
    Directory,

    /// <summary>A file nobody may execute.</summary>
    NotExecutable,

    /// <summary>A program.</summary>
    Executable,
}
