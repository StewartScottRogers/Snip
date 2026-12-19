using Snip.Eza.Sorting;

namespace Snip.Eza.Listing;

/// <summary>One FILE argument that could be read.</summary>
/// <param name="Path">The argument as given.</param>
/// <param name="Parent">The parent eza prints before its file name, with its separator; empty for none.</param>
/// <param name="Entry">The entry the filters and sorts see, named by its file name.</param>
internal sealed record EzaArgument(string Path, string Parent, EzaEntry Entry);
