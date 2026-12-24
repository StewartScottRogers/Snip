namespace Snip.Mcp;

/// <summary>Tells how much memory is free, from what the runtime's garbage collector knows.</summary>
internal static class FreeMemory
{
    /// <summary>
    /// Measures the bytes this process and those it starts can take before the computer, or the Linux container the server runs
    /// in, is 90% full, at which point the runtime calls its memory load high.
    /// </summary>
    /// <returns>The bytes, never more than the runtime may use itself and never less than zero.</returns>
    public static long Measure()
    {
        // The collector asks the operating system at each collection. One of the youngest objects takes less than a millisecond.
        GC.Collect(0);
        GCMemoryInfo memory = GC.GetGCMemoryInfo(GCKind.Any);
        return Math.Clamp(memory.HighMemoryLoadThresholdBytes - memory.MemoryLoadBytes, 0, memory.TotalAvailableMemoryBytes);
    }
}
