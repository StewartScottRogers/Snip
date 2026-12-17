namespace Snip.Miller.Dsl.Functions;

/// <summary>Reads a path's status for <c>stat</c>.</summary>
public interface IMillerFileStatusReader
{
    /// <summary>Reads the status of <paramref name="path"/>.</summary>
    /// <param name="path">The path, as the program gave it.</param>
    /// <returns>The status, or <see langword="null"/> when the path cannot be read (<c>stat</c> then gives <c>(error)</c>).</returns>
    MillerFileStatus? ReadStatus(string path);
}
