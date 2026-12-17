using System.Text;

namespace Snip.Ripgrep.Searcher.Search;

/// <summary>An encoding a WHATWG label names: its WHATWG name and the .NET encoding that decodes it (null for UTF-8, which is searched as it is).</summary>
/// <param name="Name">The WHATWG name.</param>
/// <param name="Encoding">The decoder, or null for UTF-8.</param>
internal sealed record EncodingLabel(string Name, Encoding? Encoding);
