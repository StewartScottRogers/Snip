namespace Snip.Miller;

/// <summary>The one file a run of <c>-I</c> reads, and where the records go that take its place.</summary>
/// <param name="Name">The file's name on the command line.</param>
/// <param name="Output">What the run writes instead of standard output: records, print text and passed comments.</param>
internal sealed record MillerRewrittenFile(string Name, TextWriter Output);
