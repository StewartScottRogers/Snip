using System.Text;

namespace Snip.Ripgrep.Selecting;

/// <summary>The orders Rust gives names and paths.</summary>
internal static class PathOrder
{
    private static readonly char[] Separators = [Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar];

    /// <summary>Compares names by their UTF-8 bytes.</summary>
    public static IComparer<string> ByName { get; } = Comparer<string>.Create(CompareNames);

    /// <summary>Compares paths name by name, so that a directory's contents stay together whatever its separator sorts as.</summary>
    public static IComparer<string> ByComponents { get; } = Comparer<string>.Create(ComparePaths);

    private static int CompareNames(string? left, string? right) =>
        Encoding.UTF8.GetBytes(left!).AsSpan().SequenceCompareTo(Encoding.UTF8.GetBytes(right!));

    private static int ComparePaths(string? left, string? right)
    {
        string[] leftNames = left!.Split(Separators);
        string[] rightNames = right!.Split(Separators);
        int shared = Math.Min(leftNames.Length, rightNames.Length);
        for (int index = 0; index < shared; index++)
        {
            int order = CompareNames(leftNames[index], rightNames[index]);
            if (order != 0)
            {
                return order;
            }
        }

        return leftNames.Length.CompareTo(rightNames.Length);
    }
}
