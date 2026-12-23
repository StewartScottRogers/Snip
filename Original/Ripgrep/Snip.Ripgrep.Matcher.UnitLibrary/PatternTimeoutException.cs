namespace Snip.Ripgrep.Matcher;

/// <summary>A pattern that .NET can only match by backtracking took longer than <see cref="MatcherOptions.BacktrackingLimit"/>.</summary>
/// <param name="message">What to tell the user, without <c>rg: </c> and the file.</param>
/// <param name="innerException">.NET's own exception.</param>
public sealed class PatternTimeoutException(string message, Exception innerException) : Exception(message, innerException);
