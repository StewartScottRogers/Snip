namespace Snip.Csvkit.Agate.Csv;

/// <summary>What <see cref="AgateSniffer.Sniff"/> found.</summary>
/// <param name="Dialect">The sniffed dialect, or <see langword="null"/> when sniffing failed.</param>
/// <param name="Warning">
/// The <c>RuntimeWarning</c> message agate warns with when sniffing failed
/// (<c>Error sniffing CSV dialect: Could not determine delimiter</c>), or <see langword="null"/>.
/// </param>
public sealed record AgateSniffResult(CsvDialectOptions? Dialect, string? Warning);
