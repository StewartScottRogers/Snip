using System.Globalization;

namespace Snip.Ripgrep.Searcher.Search;

/// <summary>A file searched as one text is larger than .NET can hold as one string.</summary>
/// <param name="limit">The most bytes that can be searched so.</param>
public sealed class WholeTextTooLargeException(int limit)
    : IOException(string.Create(CultureInfo.InvariantCulture, $"it holds more than {limit} bytes, the most that snip can search across lines; --max-bytes searches its start"));
