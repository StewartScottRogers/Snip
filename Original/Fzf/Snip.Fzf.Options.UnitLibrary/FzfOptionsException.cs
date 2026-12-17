namespace Snip.Fzf.Options;

/// <summary>An option error, carrying fzf's message; caught by <see cref="FzfOptionsParser"/>.</summary>
/// <param name="message">fzf's error message.</param>
internal sealed class FzfOptionsException(string message) : Exception(message);
