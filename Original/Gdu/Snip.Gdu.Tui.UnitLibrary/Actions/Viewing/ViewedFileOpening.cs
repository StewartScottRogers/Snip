namespace Snip.Gdu.Tui.Actions.Viewing;

/// <summary>What came of opening a file: its content, or why there is none, or neither when it is no regular file.</summary>
/// <param name="Content">The file, which can seek; whoever asked for it closes it.</param>
/// <param name="Failure">Go's error text.</param>
internal sealed record ViewedFileOpening(Stream? Content, string? Failure)
{
    /// <summary>Gets the answer for a directory, a pipe, a socket or a device.</summary>
    public static ViewedFileOpening NotRegular { get; } = new(null, null);
}
