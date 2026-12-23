namespace Snip.Ripgrep.Searching;

/// <summary>
/// Standard output cannot be written to, most often because the program reading the pipe has seen enough, as <c>head</c> has. It is
/// no <see cref="IOException"/>, so that it is not taken for a failure to read the file being searched.
/// </summary>
/// <param name="cause">What the write threw.</param>
internal sealed class OutputGoneException(IOException cause) : Exception(cause.Message, cause);
