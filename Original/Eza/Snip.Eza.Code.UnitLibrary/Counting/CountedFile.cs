namespace Snip.Eza.Code.Counting;

/// <summary>A file eza counted.</summary>
/// <param name="Language">The name of its language.</param>
/// <param name="Lines">Its lines.</param>
internal readonly record struct CountedFile(string Language, CodeLineCounts Lines);
