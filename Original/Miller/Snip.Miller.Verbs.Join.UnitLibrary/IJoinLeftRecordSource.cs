using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Join;

/// <summary>The seam join reads its left file through (ADR-0075), so this library never references the formats library.</summary>
public interface IJoinLeftRecordSource
{
    /// <summary>
    /// Reads the left file's records lazily, in file order: the sorted join (<c>-s</c>) reads only
    /// as far as the right records need. A file that cannot be read throws when enumerated, with
    /// mlr's message (<c>mlr: open nosuch.dkvp: ...</c>).
    /// </summary>
    /// <param name="leftFile">The file and the input flags given for it.</param>
    /// <returns>The left records.</returns>
    IEnumerable<MillerMap> ReadLeftRecords(JoinLeftFile leftFile);
}
