namespace Snip.Fzf.Options;

/// <summary>
/// The value of <c>--with-nth</c> or <c>--accept-nth</c>: a field index expression, or a template
/// holding <c>{N}</c> placeholders.
/// </summary>
/// <param name="Expression">The value as given on the command line.</param>
/// <param name="Ranges">
/// The ranges when <paramref name="Expression"/> is a field index expression, or <see langword="null"/>
/// when it is a template.
/// </param>
public sealed record FzfFieldSelection(string Expression, IReadOnlyList<FzfFieldRange>? Ranges);
