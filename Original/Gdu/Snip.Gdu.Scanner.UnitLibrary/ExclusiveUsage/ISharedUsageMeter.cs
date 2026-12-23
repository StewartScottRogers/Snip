namespace Snip.Gdu.Scanner.ExclusiveUsage;

/// <summary>Tells the bytes a file alone uses from those it shares with others (gdu's <c>--exclusive-size</c>). Calls may run at once.</summary>
public interface ISharedUsageMeter
{
    /// <summary>Measures one file.</summary>
    /// <param name="path">The file's absolute path; a symbolic link there is not followed.</param>
    /// <param name="diskUsage">The bytes allocated to it.</param>
    /// <returns>Its usage in two parts, or <see langword="null"/> when it cannot be measured and keeps <paramref name="diskUsage"/>.</returns>
    UsageSplit? Measure(string path, long diskUsage);
}
