using Snip.Bat.Decorations.Changes;
using Snip.Bat.Decorations.Style;

namespace Snip.Bat;

/// <summary>The <c>changes</c> column in colour: green for added, yellow for modified and red for removed lines.</summary>
/// <param name="markers">The input's markers.</param>
internal sealed class ColouredLineChangeMarkers(LineChangeMarkers markers) : ILineChangeMarkers
{
    /// <inheritdoc/>
    public string MarkerFor(int lineNumber) => markers.ColouredMarkerFor(lineNumber);
}
