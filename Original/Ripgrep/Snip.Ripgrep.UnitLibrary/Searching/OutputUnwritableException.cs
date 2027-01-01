using Snip.StandardStreams;

namespace Snip.Ripgrep.Searching;

/// <summary>
/// A write to standard output failed although its reader is still there, as on a full disk. ripgrep reports it against the file it
/// was printing and goes on. It is no <see cref="IOException"/>, so that it is not taken for a failure to read that file.
/// </summary>
/// <param name="cause">What the write threw.</param>
internal sealed class OutputUnwritableException(OutputWriteFailedException cause) : Exception(cause.Message, cause)
{
    /// <summary>What the write threw, which has the system's error number.</summary>
    public OutputWriteFailedException Cause { get; } = cause;
}
