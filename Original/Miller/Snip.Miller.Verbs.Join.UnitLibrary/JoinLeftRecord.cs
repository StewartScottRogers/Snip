using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Join;

/// <summary>One record of join's left file.</summary>
/// <param name="Record">The record.</param>
/// <param name="HeaderFieldNames">The header it was read under, the same list for every record under one header, or <see langword="null"/> for a format without one.</param>
public readonly record struct JoinLeftRecord(MillerMap Record, IReadOnlyList<string>? HeaderFieldNames);
