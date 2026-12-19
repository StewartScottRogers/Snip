using System.Reflection;

namespace Snip.Bat.Syntax.Selection.Catalogue;

/// <summary>The .sublime-syntax files embedded in this library, listed in the order bat's syntax set holds them:
/// syntect adds bat's <c>assets/syntaxes</c> folder walking each directory's entries sorted by name, so every
/// <c>01_Packages</c> file (embedded under <c>Assets/Packages/</c>) comes before every <c>02_Extra</c> file
/// (<c>Assets/Extra/</c>), and within each, paths sort component by component in ordinal order.</summary>
public static class EmbeddedSyntaxResources
{
    private const string PackagesPrefix = "Assets/Packages/";
    private const string ExtraPrefix = "Assets/Extra/";
    private const string SyntaxSuffix = ".sublime-syntax";

    private static Assembly Library => typeof(EmbeddedSyntaxResources).Assembly;

    /// <summary>Lists the embedded syntax resources' names in bat's syntax set order.</summary>
    /// <returns>Resource names such as <c>Assets/Packages/C#/C#.sublime-syntax</c>.</returns>
    public static IReadOnlyList<string> ListInBatOrder()
    {
        List<string> names = [.. Library.GetManifestResourceNames().Where(IsSyntaxResource)];
        names.Sort(CompareInBatOrder);
        return names;
    }

    /// <summary>Reads one embedded syntax resource's text.</summary>
    /// <param name="resourceName">A name <see cref="ListInBatOrder"/> returned.</param>
    /// <returns>The file's text, decoded as UTF-8.</returns>
    public static string ReadText(string resourceName)
    {
        using Stream stream = Library.GetManifestResourceStream(resourceName)
            ?? throw new ArgumentException($"No embedded resource is named '{resourceName}'.", nameof(resourceName));
        using StreamReader reader = new(stream);
        return reader.ReadToEnd();
    }

    /// <summary>The name syntect gives a syntax with no <c>name</c> key: its file's name without extension.</summary>
    /// <param name="resourceName">A syntax resource's name.</param>
    /// <returns>The file stem, e.g. <c>C#</c> for <c>Assets/Packages/C#/C#.sublime-syntax</c>.</returns>
    public static string FileStem(string resourceName)
    {
        ArgumentNullException.ThrowIfNull(resourceName);
        string fileName = resourceName[(resourceName.LastIndexOf('/') + 1)..];
        return fileName[..^SyntaxSuffix.Length];
    }

    /// <summary>Orders two syntax resource names as bat's sorted folder walk visits them.</summary>
    /// <param name="left">One resource name.</param>
    /// <param name="right">The other resource name.</param>
    /// <returns>Negative when <paramref name="left"/> comes first, positive when <paramref name="right"/> does.</returns>
    public static int CompareInBatOrder(string left, string right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        int byFolder = FolderRank(left).CompareTo(FolderRank(right));
        return byFolder != 0 ? byFolder : CompareComponents(left.Split('/'), right.Split('/'));
    }

    private static bool IsSyntaxResource(string name)
        => name.EndsWith(SyntaxSuffix, StringComparison.Ordinal)
            && (name.StartsWith(PackagesPrefix, StringComparison.Ordinal) || name.StartsWith(ExtraPrefix, StringComparison.Ordinal));

    private static int FolderRank(string name) => name.StartsWith(PackagesPrefix, StringComparison.Ordinal) ? 0 : 1;

    private static int CompareComponents(string[] left, string[] right)
    {
        int shared = Math.Min(left.Length, right.Length);
        for (int index = 0; index < shared; index++)
        {
            int byComponent = string.CompareOrdinal(left[index], right[index]);
            if (byComponent != 0)
            {
                return byComponent;
            }
        }

        return left.Length.CompareTo(right.Length);
    }
}
