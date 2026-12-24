using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Stats.Top;

/// <summary>
/// A whole record kept for <c>top -a</c>, with the context it was read with, which it is emitted with (ADR-0240). A class,
/// so that a keeper made for a large <c>-n</c> takes one reference for each place not filled.
/// </summary>
/// <param name="Record">The record.</param>
/// <param name="Context">Where it sat in its stream.</param>
internal sealed record TopRecord(MillerMap Record, RecordContext Context);
