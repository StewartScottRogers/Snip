namespace Snip.Gdu.Report.Devices;

/// <summary>What the system answered about one mounted file system's capacity.</summary>
/// <param name="Capacity">The capacity, when there is no error.</param>
/// <param name="Error">The system's reason in Go's words, or <see langword="null"/>.</param>
public readonly record struct DiskCapacityReading(DiskCapacity Capacity, string? Error);
