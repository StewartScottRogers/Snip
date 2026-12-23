namespace Snip.Gdu.Scanner.ExclusiveUsage;

/// <summary>How one operating system tells a regular file's own bytes from those it shares.</summary>
internal interface IUsageSplitReader
{
    /// <summary>Reads the two parts of a regular file's usage.</summary>
    /// <param name="path">The file's absolute path.</param>
    /// <param name="diskUsage">The bytes allocated to it.</param>
    /// <param name="fileSystemCannot">Whether the refusal is the file system's, so no other file on it is worth asking about.</param>
    /// <returns>The two parts, or <see langword="null"/> when the system refuses.</returns>
    UsageSplit? Read(string path, long diskUsage, out bool fileSystemCannot);
}
