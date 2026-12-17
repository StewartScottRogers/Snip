namespace Snip.Bat.Paging.Content;

/// <summary>
/// The content options bat 0.27.0 applies to each line.
/// </summary>
/// <param name="ShowNonprintable">Whether <c>--show-all</c> (<c>-A</c>) is on.</param>
/// <param name="Notation">The <c>--nonprintable-notation</c>.</param>
/// <param name="TabWidth">The <c>--tabs</c> width; 0 passes tabs through (and draws them 4 wide under <c>-A</c>).</param>
/// <param name="Binary">The <c>--binary</c> behaviour.</param>
/// <param name="Sanitize">Whether <c>--sanitize</c> resolved to on.</param>
public sealed record ContentOptions(
    bool ShowNonprintable = false,
    NonprintableNotation Notation = NonprintableNotation.Unicode,
    int TabWidth = 4,
    BinaryBehavior Binary = BinaryBehavior.NoPrinting,
    bool Sanitize = false);
