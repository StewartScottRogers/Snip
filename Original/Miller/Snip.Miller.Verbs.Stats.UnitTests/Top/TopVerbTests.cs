namespace Snip.Miller.Verbs.Stats.Top;

[TestClass]
public sealed class TopVerbTests
{
    /// <summary>Each case's expected text was measured from mlr 6.24.0 on the same fixture: <c>mlr {arguments} {fixture}</c>.</summary>
    [TestMethod]
    [DataRow("abixy.dkvp", "top -f x", "top_idx=1,x_top=0.7586799647899636\n--- stderr\n--- exit 0\n")]
    [DataRow("abixy.dkvp", "top -f x,y -n 3", "top_idx=1,x_top=0.7586799647899636,y_top=0.976181385699006\ntop_idx=2,x_top=0.6117840605678454,y_top=0.9526183602969864\ntop_idx=3,x_top=0.5985540091064224,y_top=0.8636244699032729\n--- stderr\n--- exit 0\n")]
    [DataRow("abixy.dkvp", "top -f x -g a -n 2", "a=pan,top_idx=1,x_top=0.5026260055412137\na=pan,top_idx=2,x_top=0.3467901443380824\na=eks,top_idx=1,x_top=0.7586799647899636\na=eks,top_idx=2,x_top=0.6117840605678454\na=wye,top_idx=1,x_top=0.5732889198020006\na=wye,top_idx=2,x_top=0.20460330576630303\na=zee,top_idx=1,x_top=0.5985540091064224\na=zee,top_idx=2,x_top=0.5271261600918548\na=hat,top_idx=1,x_top=0.03144187646093577\na=hat,top_idx=2,x_top=\n--- stderr\n--- exit 0\n")]
    [DataRow("abixy.dkvp", "top -f x --min -n 2 -o best", "best=1,x_top=0.03144187646093577\nbest=2,x_top=0.20460330576630303\n--- stderr\n--- exit 0\n")]
    [DataRow("abixy.dkvp", "top -f x -a -n 2", "a=eks,b=pan,i=2,x=0.7586799647899636,y=0.5221511083334797\na=eks,b=zee,i=7,x=0.6117840605678454,y=0.1878849191181694\n--- stderr\n--- exit 0\n")]
    [DataRow("abixy.dkvp", "top -f x -a -g a", "a=pan,b=wye,i=10,x=0.5026260055412137,y=0.9526183602969864\na=eks,b=pan,i=2,x=0.7586799647899636,y=0.5221511083334797\na=wye,b=pan,i=5,x=0.5732889198020006,y=0.8636244699032729\na=zee,b=wye,i=8,x=0.5985540091064224,y=0.976181385699006\na=hat,b=wye,i=9,x=0.03144187646093577,y=0.7495507603507059\n--- stderr\n--- exit 0\n")]
    [DataRow("abixy.dkvp", "top -f x -F", "top_idx=1,x_top=0.7586799647899636\n--- stderr\n--- exit 0\n")]
    [DataRow("mixed.dkvp", "top -f x,y", "top_idx=1,x_top=3,y_top=0x10\n--- stderr\n--- exit 0\n")]
    [DataRow("mixed.dkvp", "top -f z", "top_idx=1,z_top=true\n--- stderr\n--- exit 0\n")]
    [DataRow("mixed.dkvp", "top -f x -g a -a", "a=pan,x=4.5,w=7\na=eks,x=-7,y=0x10,z=\n--- stderr\n--- exit 0\n")]
    [DataRow("abixy.dkvp", "top -n 0 -f x", "--- stderr\n--- exit 0\n")]
    [DataRow("abixy.dkvp", "top -n -1 -f x", "--- stderr\npanic: runtime error: makeslice: len out of range\n--- exit 2\n")]
    [DataRow("-", "top", "--- stderr\nmlr top: -f field names required\n--- exit 1\n")]
    [DataRow("-", "top -f x -n", "--- stderr\npanic: runtime error: index out of range [5] with length 5\n--- exit 2\n")]
    [DataRow("-", "top -f x -n abc", "--- stderr\nmlr top: could not scan flag \"abc\" argument \"abc\" as int\n--- exit 1\n")]
    [DataRow("abixy.dkvp", "top --max -f x -n 1 -g a,b", "a=pan,b=pan,top_idx=1,x_top=0.3467901443380824\na=eks,b=pan,top_idx=1,x_top=0.7586799647899636\na=wye,b=wye,top_idx=1,x_top=0.20460330576630303\na=eks,b=wye,top_idx=1,x_top=0.38139939387114097\na=wye,b=pan,top_idx=1,x_top=0.5732889198020006\na=zee,b=pan,top_idx=1,x_top=0.5271261600918548\na=eks,b=zee,top_idx=1,x_top=0.6117840605678454\na=zee,b=wye,top_idx=1,x_top=0.5985540091064224\na=hat,b=wye,top_idx=1,x_top=0.03144187646093577\na=pan,b=wye,top_idx=1,x_top=0.5026260055412137\n--- stderr\n--- exit 0\n")]
    [DataRow("strs.dkvp", "top -f x,y", "top_idx=1,x_top=wo,y_top=true\n--- stderr\n--- exit 0\n")]
    [DataRow("strs.dkvp", "top -f y -a --min", "k=b,x=,y=-1.5\n--- stderr\n--- exit 0\n")]
    [DataRow("strs.dkvp", "top -f y -n 2 -g k -o idx", "k=a,idx=1,y_top=true\nk=a,idx=2,y_top=7\nk=b,idx=1,y_top=2e3\nk=b,idx=2,y_top=-1.5\n--- stderr\n--- exit 0\n")]
    [DataRow("abixy.dkvp", "top -f i -n 5", "top_idx=1,i_top=10\ntop_idx=2,i_top=9\ntop_idx=3,i_top=8\ntop_idx=4,i_top=7\ntop_idx=5,i_top=6\n--- stderr\n--- exit 0\n")]
    [DataRow("abixy.dkvp", "top -f i -n 5 --min", "top_idx=1,i_top=1\ntop_idx=2,i_top=2\ntop_idx=3,i_top=3\ntop_idx=4,i_top=4\ntop_idx=5,i_top=5\n--- stderr\n--- exit 0\n")]
    [DataRow("dups.dkvp", "top -f x -n 4", "top_idx=1,x_top=5\ntop_idx=2,x_top=3\ntop_idx=3,x_top=3\ntop_idx=4,x_top=3\n--- stderr\n--- exit 0\n")]
    [DataRow("dups.dkvp", "top -f x -n 4 --min", "top_idx=1,x_top=-4.5\ntop_idx=2,x_top=0\ntop_idx=3,x_top=1\ntop_idx=4,x_top=1\n--- stderr\n--- exit 0\n")]
    [DataRow("dups.dkvp", "top -f x -n 3 -g g -a", "g=a,x=3\ng=a,x=3\ng=a,x=2\ng=b,x=5\ng=b,x=3\ng=b,x=0\n--- stderr\n--- exit 0\n")]
    [DataRow("dups.dkvp", "top -f x -n 3 -g g --min -a", "g=a,x=-4.5\ng=a,x=1\ng=a,x=1\ng=b,x=0\ng=b,x=3\ng=b,x=5\n--- stderr\n--- exit 0\n")]
    [DataRow("dups.dkvp", "top -f x,g -n 2", "top_idx=1,x_top=5,g_top=b\ntop_idx=2,x_top=3,g_top=b\n--- stderr\n--- exit 0\n")]
    [DataRow("abixy.dkvp", "top -f y,x -a -n 3", "--- stderr\nmlr top: -a (full records) incompatible with multiple -f fields\n--- exit 1\n")]
    [DataRow("hetero.dkvp", "top -f x -n 3", "top_idx=1,x_top=8\ntop_idx=2,x_top=4\ntop_idx=3,x_top=2\n--- stderr\n--- exit 0\n")]
    [DataRow("hetero.dkvp", "top -f x,y -n 3 -g k", "k=a,top_idx=1,x_top=8,y_top=5\nk=a,top_idx=2,x_top=2,y_top=3\nk=a,top_idx=3,x_top=,y_top=2\n--- stderr\n--- exit 0\n")]
    [DataRow("-", "top -n 1.5 -f x", "--- stderr\nmlr top: could not scan flag \"1.5\" argument \"1.5\" as int\n--- exit 1\n")]
    [DataRow("-", "top -n 0x10 -f x", "--- stderr\nmlr top: could not scan flag \"0x10\" argument \"0x10\" as int\n--- exit 1\n")]
    [DataRow("-", "top -n 1_000 -f x", "--- stderr\nmlr top: could not scan flag \"1_000\" argument \"1_000\" as int\n--- exit 1\n")]
    [DataRow("-", "top -f x -S", "--- stderr\nmlr top: option \"-S\" not recognized\n--- exit 1\n")]
    [DataRow("-", "top -f x -o", "--- stderr\nmlr top: option \"-o\" missing argument(s)\n--- exit 1\n")]
    public void Registration_MeasuredCase_MatchesMlr(string fixture, string arguments, string expected)
    {
        string input = StatsFixtures.Get(fixture);

        string actual = StatsVerbRunner.Run(arguments, input);

        Assert.AreEqual(expected, actual);
    }

    // Measured: mlr 6.24.0 with then put -q 'print NR'.
    [TestMethod]
    [DataRow("top -f x -g k -a", "1,4")]
    [DataRow("top -f x -n 3 --min -a", "2,4,3")]
    [DataRow("top -f x -g k", "5,5")]
    public void Transformer_Records_GivesTheNextVerbEachRecordsOwnContext(string arguments, string expected)
    {
        string numbers = StatsVerbRunner.RecordNumbers(arguments, "k=a,x=3,y=1\nk=b,x=1,y=4\nk=a,x=2,y=2\nk=b,x=2,y=9\nz=5\n");

        Assert.AreEqual(expected, numbers);
    }
}
