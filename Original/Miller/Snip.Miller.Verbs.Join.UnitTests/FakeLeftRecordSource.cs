using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Join;

/// <summary>A left file held in memory as DKVP lines, which notes every read and how far it was enumerated.</summary>
internal sealed class FakeLeftRecordSource(params string[] lines) : IJoinLeftRecordSource
{
    public List<JoinLeftFile> Requests { get; } = [];

    public int RecordsEnumerated { get; private set; }

    public IEnumerable<MillerMap> ReadLeftRecords(JoinLeftFile leftFile)
    {
        this.Requests.Add(leftFile);
        return this.Enumerate();
    }

    private IEnumerable<MillerMap> Enumerate()
    {
        foreach (string line in lines)
        {
            this.RecordsEnumerated++;
            yield return Dkvp.Parse(line);
        }
    }
}
