using Snip.Ripgrep.Options.FileTypes;
using Snip.Ripgrep.Options.Flags;

namespace Snip.Ripgrep;

/// <summary>Applies <c>--type-add</c>, <c>--type-clear</c>, <c>-t</c> and <c>-T</c> to ripgrep's file types.</summary>
internal static class FileTypes
{
    /// <summary>The types after every change, in the order the options were given.</summary>
    /// <param name="settings">The parsed settings.</param>
    /// <exception cref="RipgrepStoppedException">A definition is not valid, or a selected type or its globs are not.</exception>
    public static FileTypeTable Read(RipgrepSettings settings)
    {
        FileTypeTable table = new();
        try
        {
            foreach (RipgrepTypeChange change in settings.TypeChanges)
            {
                Apply(change, table);
            }

            _ = table.Build();
            return table;
        }
        catch (FileTypeException problem)
        {
            throw RipgrepStoppedException.FromRipgrep(problem.Message);
        }
    }

    private static void Apply(RipgrepTypeChange change, FileTypeTable table)
    {
        switch (change.Kind)
        {
            case RipgrepTypeChangeKind.Select:
                table.Select(change.Value);
                break;
            case RipgrepTypeChangeKind.Negate:
                table.Negate(change.Value);
                break;
            case RipgrepTypeChangeKind.Add:
                table.Add(change.Value);
                break;
            default:
                table.Clear(change.Value);
                break;
        }
    }
}
