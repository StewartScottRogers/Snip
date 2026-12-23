namespace Snip.Miller.Verbs.Sampling;

/// <summary>A record held until the end of the stream, with the context it came with, which it is emitted with (ADR-0240).</summary>
/// <param name="Record">The record.</param>
/// <param name="Context">Where it sat in its stream.</param>
internal readonly record struct HeldRecord(MillerMap Record, RecordContext Context);
