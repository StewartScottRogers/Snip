using Snip.Miller.Formats.Abstractions;

namespace Snip.Miller.Formats.FormatCatalogue;

/// <summary>What a format's folder tells <see cref="RecordReaderCatalogue"/>: an input format name mlr 6.24.0 accepts and how to make its reader.</summary>
/// <param name="FormatName">The input format name, such as <c>yaml</c>.</param>
/// <param name="MakeReader">Makes the reader, or <see langword="null"/> while it is not ported.</param>
internal sealed record RecordReaderRegistration(string FormatName, Func<InputFormatSettings, IRecordReader>? MakeReader);
