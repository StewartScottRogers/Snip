namespace Snip.Ripgrep.Matcher;

/// <summary>
/// A search with a pattern was given up: it took longer than <see cref="MatcherOptions.BacktrackingLimit"/>, or .NET's regular expressions
/// failed on the text.
/// </summary>
/// <param name="message">What to tell the user, without <c>rg: </c> and the file.</param>
/// <param name="innerException">.NET's own exception; null when there is none.</param>
public sealed class PatternSearchException(string message, Exception? innerException = null) : Exception(message, innerException);
