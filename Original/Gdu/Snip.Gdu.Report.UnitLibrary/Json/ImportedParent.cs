using Snip.Gdu.Scanner;

namespace Snip.Gdu.Report.Json;

/// <summary>The directory an imported entry is read under.</summary>
/// <param name="name">Its name, the whole path at the top.</param>
/// <param name="device">The device its entries lie on, from the export's <c>dev</c> or inherited from the directory above; 0 at the top without one.</param>
/// <param name="above">The directory it is in, or <see langword="null"/> at the top.</param>
internal sealed class ImportedParent(string name, ulong device, ImportedParent? above)
{
    /// <summary>Gets its name, the whole path at the top.</summary>
    public string Name => name;

    /// <summary>Gets the device its entries lie on.</summary>
    public ulong Device => device;

    private ImportedParent? Above => above;

    /// <summary>Joins its path, as gdu's GetPath does. Only an error shows it, so it is not kept.</summary>
    /// <param name="separator">The separator between names in a path.</param>
    /// <returns>The path.</returns>
    public string PathWith(char separator)
    {
        Stack<string> names = new();
        for (ImportedParent? directory = this; directory is not null; directory = directory.Above)
        {
            names.Push(directory.Name);
        }

        return TreePath.Join(string.Empty, names, separator);
    }
}
