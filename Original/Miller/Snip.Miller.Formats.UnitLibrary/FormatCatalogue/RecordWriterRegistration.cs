using Snip.Miller.Formats.Abstractions;

namespace Snip.Miller.Formats.FormatCatalogue;

/// <summary>What a format's folder tells <see cref="RecordWriterCatalogue"/>: an output format name mlr 6.24.0 accepts and how to make its writer.</summary>
/// <param name="FormatName">The output format name, such as <c>yaml</c>.</param>
/// <param name="MakeWriter">Makes the writer, or <see langword="null"/> while it is not ported.</param>
internal sealed record RecordWriterRegistration(string FormatName, Func<OutputFormatSettings, IRecordWriter>? MakeWriter);
