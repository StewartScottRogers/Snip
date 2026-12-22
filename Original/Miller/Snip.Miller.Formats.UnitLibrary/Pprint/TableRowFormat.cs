namespace Snip.Miller.Formats.Pprint;

/// <summary>How one tabular format reads a line: the fields it splits out, the text it reads as an empty value, and its name in errors.</summary>
/// <param name="DisplayName">The format's name in the header/data length mismatch error.</param>
/// <param name="SplitRow">Splits a non-empty line into its fields, or gives <see langword="null"/> for a line that is a border or separator rather than a row.</param>
/// <param name="EmptyValueText">The text that stands for an empty value, or <see langword="null"/> when there is none.</param>
/// <param name="DropsByteOrderMark">Whether a byte order mark at the start of the first line is dropped.</param>
/// <param name="BlockEnded">Called at each empty line, which ends a block, for a format whose row splitting depends on the block; <see langword="null"/> when it does not.</param>
internal sealed record TableRowFormat(string DisplayName, Func<string, List<string>?> SplitRow, string? EmptyValueText, bool DropsByteOrderMark, Action? BlockEnded = null);
