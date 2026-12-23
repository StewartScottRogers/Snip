using System.Diagnostics.CodeAnalysis;
using Snip.Gdu.Analysis;
using Snip.Gdu.Scanner;

namespace Snip.Gdu.Tui.Listing;

/// <summary>The name and type filters in force, and which items they leave in the listing, as gdu's <c>showDir</c> decides it.</summary>
/// <param name="order">Names items.</param>
internal sealed class ListingFilters(DiskItemOrder order)
{
    private readonly SortedDictionary<ListingFilterKind, string> texts = [];

    /// <summary>Gets the kinds whose input line is open, in the order their lines are shown.</summary>
    public IReadOnlyCollection<ListingFilterKind> Open => texts.Keys;

    /// <summary>Gets or sets a filter's text: empty while it leaves every item, and <see langword="null"/> while its input line is closed.</summary>
    /// <param name="kind">Which filter.</param>
    [DisallowNull]
    public string? this[ListingFilterKind kind]
    {
        get => texts.GetValueOrDefault(kind);
        set => texts[kind] = value;
    }

    /// <summary>Closes a filter, which then leaves every item.</summary>
    /// <param name="kind">Which filter.</param>
    public void Close(ListingFilterKind kind) => texts.Remove(kind);

    /// <summary>Closes both filters.</summary>
    public void CloseAll() => texts.Clear();

    /// <summary>Tells which items the filters leave.</summary>
    /// <param name="listed">The directory listed, which decides the names its items are shown by.</param>
    public Func<DiskItem, bool> LeftIn(DiskItem listed)
    {
        bool showsPaths = DiskItemOrder.IsVirtualTop(listed);
        string part = Lower(this[ListingFilterKind.Name] ?? string.Empty);
        string types = this[ListingFilterKind.Type] ?? string.Empty;
        HashSet<string> extensions = [.. types.Split(',').Select(TypeOf)];
        return item => Lower(showsPaths ? item.FullPath : item.Name).Contains(part, StringComparison.Ordinal)
            && (types.Length == 0 || item is DiskDirectory || HasExtension(order.BaseName(item), extensions));
    }

    // A dot before the type is dropped before the spaces are, so ". gz" means gz and " .gz" means nothing.
    private static string TypeOf(string typed)
    {
        string type = Lower(typed);
        return (type.StartsWith('.') ? type[1..] : type).Trim();
    }

    // What follows the last dot, as Go's filepath.Ext: "gz" of a.tar.gz, "profile" of .profile. No type matches a name without one.
    private static bool HasExtension(string name, HashSet<string> extensions)
    {
        int start = name.LastIndexOf('.') + 1;
        return start > 0 && start < name.Length && extensions.Contains(Lower(name[start..]));
    }

    // Go's strings.ToLower makes an i of the capital I with a dot, which .NET leaves alone.
    private static string Lower(string text) => text.Replace('İ', 'i').ToLowerInvariant();
}
