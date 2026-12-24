namespace Snip.Gdu;

/// <summary>An export could not be written.</summary>
/// <param name="message">gdu's error text.</param>
/// <param name="innerException">The failure .NET raised, or <see langword="null"/>.</param>
internal sealed class GduOutputFileException(string message, Exception? innerException) : Exception(message, innerException);
