namespace Snip.Bat.Decorations.Style;

/// <summary>
/// What bat's header and binary warning say about one input.
/// </summary>
/// <param name="Kind">The kind before the title (<c>File</c>), or <see langword="null"/> for standard input, whose header is the title alone.</param>
/// <param name="Title">The name shown (<c>a.txt</c>, <c>STDIN</c>, or the <c>--file-name</c>).</param>
/// <param name="Summary">The name in the binary warning (<c>file 'a.txt'</c>, <c>STDIN</c>).</param>
/// <param name="Size">The size in bytes, or <see langword="null"/> when unknown (<c>Size: -</c>).</param>
/// <param name="Content">What the input holds.</param>
public sealed record InputDescription(string? Kind, string Title, string Summary, long? Size, ContentKind Content);
