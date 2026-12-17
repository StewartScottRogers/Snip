namespace Snip.Fzf.Options;

/// <summary>What reading the <c>FZF_DEFAULT_OPTS_FILE</c> file gave: its text, or the reason it could not be read.</summary>
/// <param name="Text">The file's text, or <see langword="null"/> when it could not be read.</param>
/// <param name="Error">
/// Why the file could not be read, as the operating system says it (fzf prints
/// <c>$FZF_DEFAULT_OPTS_FILE: open PATH: ERROR</c>), or <see langword="null"/> when it was read.
/// </param>
public sealed record FzfDefaultOptionsFile(string? Text, string? Error);
