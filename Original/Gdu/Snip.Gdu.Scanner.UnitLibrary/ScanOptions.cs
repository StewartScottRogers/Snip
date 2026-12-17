namespace Snip.Gdu.Scanner;

/// <summary>gdu's scan options: <c>--sequential</c>, <c>--max-cores</c>, <c>--no-cross</c> and <c>--follow-symlinks</c>.</summary>
public sealed record ScanOptions
{
    /// <summary>Gets a value indicating whether directories are scanned one at a time (<c>--sequential</c>).</summary>
    public bool Sequential { get; init; }

    /// <summary>Gets how many directories are read at once (<c>--max-cores</c>); outside 1 to the processor count it means the processor count.</summary>
    public int MaxCores { get; init; } = Environment.ProcessorCount;

    /// <summary>Gets a value indicating whether file systems mounted below a root are left out (<c>--no-cross</c>).</summary>
    public bool NoCross { get; init; }

    /// <summary>Gets a value indicating whether a symbolic link to a file counts that file's size (<c>--follow-symlinks</c>).</summary>
    public bool FollowSymlinks { get; init; }

    /// <summary>Gets how many directories are read at once, as gdu caps <see cref="MaxCores"/>.</summary>
    /// <param name="processorCount">The machine's processor count.</param>
    /// <returns>The degree of parallelism.</returns>
    public int EffectiveCores(int processorCount) =>
        MaxCores >= 1 && MaxCores <= processorCount ? MaxCores : processorCount;
}
