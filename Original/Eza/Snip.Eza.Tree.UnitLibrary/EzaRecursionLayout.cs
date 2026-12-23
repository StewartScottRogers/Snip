using Snip.Eza.Sorting;

namespace Snip.Eza.Tree;

/// <summary>
/// Lays out <c>--recurse</c> sections one name per line (<c>-1</c>) as eza 0.23.5 does: each directory after the
/// argument gets a <c>path:</c> heading with a blank line before it; the argument's own heading is shown only when
/// eza lists more than one argument, and its blank line only when output came before it. A directory that could not be read has
/// no lines: eza reports it on standard error.
/// </summary>
public static class EzaRecursionLayout
{
    /// <summary>Returns the lines for one argument's sections.</summary>
    /// <param name="sections">The sections, from <see cref="EzaRecursionWalker.Walk"/>.</param>
    /// <param name="headsArgument">True when the argument's own section gets a heading (more than one argument).</param>
    /// <param name="followsOutput">True when lines were already written before these.</param>
    /// <param name="nameOf">Draws an entry's name.</param>
    /// <returns>The lines, without line terminators.</returns>
    public static IReadOnlyList<string> Lines(
        IReadOnlyList<RecursionSection> sections,
        bool headsArgument,
        bool followsOutput,
        Func<EzaEntry, string> nameOf)
    {
        List<string> lines = [];
        bool wroteOutput = followsOutput;
        for (int index = 0; index < sections.Count; index++)
        {
            RecursionSection section = sections[index];
            if (section.ReadFailure is not null)
            {
                continue;
            }

            if (index > 0 || headsArgument)
            {
                AddHeading(lines, section.DirectoryPath, wroteOutput);
            }

            lines.AddRange(section.Entries.Select(nameOf));
            wroteOutput = true;
        }

        return lines;
    }

    private static void AddHeading(List<string> lines, string directoryPath, bool afterOutput)
    {
        if (afterOutput)
        {
            lines.Add(string.Empty);
        }

        lines.Add(directoryPath + ":");
    }
}
