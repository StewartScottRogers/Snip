namespace Snip.Fzf.Source.Commands;

/// <summary>A shell command whose standard output is the finder's candidates.</summary>
/// <param name="Text">The command, its placeholders already replaced.</param>
/// <param name="Environment">
/// The variables set on top of the finder's own environment: the <c>FZF_*</c> variables for a reload; none for
/// <c>FZF_DEFAULT_COMMAND</c>, which fzf runs with its own environment.
/// </param>
/// <param name="TemporaryFiles">
/// The files the command's <c>f</c> placeholders wrote (an <c>FzfExpandedCommand</c>), deleted by disposing it once the
/// command has ended or will never run; <see langword="null"/> when there are none.
/// </param>
public sealed record FzfSourceCommand(
    string Text,
    IReadOnlyList<KeyValuePair<string, string>> Environment,
    IDisposable? TemporaryFiles = null);
