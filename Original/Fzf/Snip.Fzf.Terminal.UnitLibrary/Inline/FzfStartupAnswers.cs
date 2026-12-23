using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Terminal.Inline;

/// <summary>What the terminal answered to <see cref="FzfStartupQuery"/>.</summary>
/// <param name="CursorPosition">Where the cursor was; null when the terminal did not say in time.</param>
/// <param name="WasPasteModeOn">Whether the terminal said that bracketed paste mode was on, so that the finder leaves it on; false when it did not answer.</param>
/// <param name="OtherEvents">The events read meanwhile that were not answers (keys typed), in order, for the finder to handle first.</param>
public sealed record FzfStartupAnswers(FzfCursorPositionEvent? CursorPosition, bool WasPasteModeOn, IReadOnlyList<FzfTerminalEvent> OtherEvents);
