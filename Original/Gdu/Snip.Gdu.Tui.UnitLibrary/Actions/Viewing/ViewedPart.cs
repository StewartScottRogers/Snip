namespace Snip.Gdu.Tui.Actions.Viewing;

/// <summary>What one read of a viewed file gave.</summary>
/// <param name="Lines">The lines read.</param>
internal sealed record ViewedPart(IReadOnlyList<string> Lines)
{
    /// <summary>Gets a value indicating whether there is nothing more to read.</summary>
    public bool IsLast { get; init; }

    /// <summary>Gets why reading ended after these lines, or <see langword="null"/>.</summary>
    public string? ReadFailure { get; init; }

    /// <summary>Gets why the file cannot be shown at all, or <see langword="null"/>.</summary>
    public string? OpeningFailure { get; init; }

    /// <summary>Gets a value indicating whether it cannot be shown because it is no regular file.</summary>
    public bool IsNotRegular { get; init; }

    /// <summary>A part without lines, after which there is nothing more.</summary>
    public static ViewedPart Empty { get; } = new([]) { IsLast = true };
}
