namespace Snip.SideEffects;

/// <summary>
/// A file write, a program or the terminal was refused by <see cref="SideEffectGate"/>. An <see cref="IOException"/>, so
/// that a port that answers failures of the operating system answers this one too.
/// </summary>
/// <param name="message">What was refused.</param>
public sealed class SideEffectRefusedException(string message) : IOException(message);
