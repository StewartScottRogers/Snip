using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Basic;

/// <summary>A record held until a later record or the end of the stream, with the context it came with, which it is emitted with (ADR-0240).</summary>
/// <param name="Record">The record.</param>
/// <param name="Context">Where it sat in its stream.</param>
internal readonly record struct HeldRecord(MillerMap Record, RecordContext Context);
