namespace Snip.StandardStreams;

/// <summary>Standard output is a pipe and the program that read it has gone, as <c>head</c> has once it has enough lines.</summary>
/// <param name="message">What the operating system says.</param>
public sealed class OutputPipeClosedException(string message) : IOException(message);
