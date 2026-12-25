namespace Snip.Miller.Verbs.Join;

/// <summary>A left file held in memory as DKVP lines, every record under one header, which notes every read and how far it was enumerated.</summary>
internal sealed class FakeLeftRecordSource(params string[] lines) : IJoinLeftRecordSource
{
    public static IReadOnlyList<string> Header { get; } = ["id", "lv"];

    public List<JoinLeftFile> Requests { get; } = [];

    public int RecordsEnumerated { get; private set; }

    public IEnumerable<JoinLeftRecord> ReadLeftRecords(JoinLeftFile leftFile)
    {
        this.Requests.Add(leftFile);
        return this.Enumerate();
    }

    private IEnumerable<JoinLeftRecord> Enumerate()
    {
        foreach (string line in lines)
        {
            this.RecordsEnumerated++;
            yield return new JoinLeftRecord(Dkvp.Parse(line), Header);
        }
    }
}
