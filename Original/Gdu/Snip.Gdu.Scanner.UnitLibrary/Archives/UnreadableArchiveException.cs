namespace Snip.Gdu.Scanner.Archives;

/// <summary>An archive is damaged, or asks for more than <see cref="ArchiveLimits"/> allows; gdu then counts it as the file it is.</summary>
/// <param name="message">What is wrong with it.</param>
internal sealed class UnreadableArchiveException(string message) : Exception(message);
