namespace Snip.Miller.Verbs.Records;

/// <summary>A record a verb hands on at the end of the stream, with the context it was read with.</summary>
/// <param name="Record">The record.</param>
/// <param name="Context">Its context.</param>
internal readonly record struct HeldRecord(MillerMap Record, RecordContext Context);
