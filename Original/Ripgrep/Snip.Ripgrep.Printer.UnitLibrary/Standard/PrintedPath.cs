namespace Snip.Ripgrep.Printer.Standard;

/// <summary>A file's path as the printer was given it (what a hyperlink resolves) and the bytes it prints for it.</summary>
/// <param name="Given">The path as the searcher gave it.</param>
/// <param name="Printed">The bytes printed, after <c>--path-separator</c> and, at a terminal, without control characters.</param>
internal sealed record PrintedPath(string Given, byte[] Printed);
