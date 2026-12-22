using Snip.Fzf.Render.List;

namespace Snip.Fzf.Render.Sections;

/// <summary>Exactly what the header shows.</summary>
/// <param name="Text">The lines of the <c>--header</c> text (<see cref="FzfSectionLines.Of"/>), colour codes included; fzf shows their colours without <c>--ansi</c> too.</param>
/// <param name="Lines">The first input lines kept as a header (<c>--header-lines</c>), in input order; under <c>--ansi</c> made with <see cref="FzfListItem.FromAnsi"/>.</param>
public sealed record FzfHeaderView(IReadOnlyList<string> Text, IReadOnlyList<FzfListItem> Lines);
