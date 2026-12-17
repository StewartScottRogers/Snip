namespace Snip.Fzf.Options;

/// <summary>One fzf option: how it takes its value, fzf's message when a required value is missing, and its effect.</summary>
/// <param name="Kind">How the option takes its value.</param>
/// <param name="MissingMessage">fzf's message when a required value is missing.</param>
/// <param name="Apply">Gives the options with this option applied; the value is <see langword="null"/> for a flag or a left-out optional value.</param>
internal sealed record FzfOptionSpec(FzfValueKind Kind, string MissingMessage, Func<FzfOptions, string?, FzfOptions> Apply);
