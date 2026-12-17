namespace Snip.Command.Abstractions;

/// <summary>The upstream utility a Snip command ports, for attribution and help text.</summary>
/// <param name="Name">The upstream's name, such as <c>fd</c>.</param>
/// <param name="Repository">The upstream's repository URL.</param>
public sealed record UpstreamReference(string Name, Uri Repository);
