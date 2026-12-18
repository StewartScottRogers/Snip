namespace Snip.Miller.Verbs.Stats.CountDistinct;

[TestClass]
public sealed class CountDistinctVerbTests
{
    /// <summary>Each case's expected text was measured from mlr 6.24.0 on the same fixture: <c>mlr {arguments} {fixture}</c>.</summary>
    [TestMethod]
    [DataRow("abixy.dkvp", "count-distinct -f a", "a=pan,count=2\na=eks,count=3\na=wye,count=2\na=zee,count=2\na=hat,count=1\n--- stderr\n--- exit 0\n")]
    [DataRow("abixy.dkvp", "count-distinct -f a,b", "a=pan,b=pan,count=1\na=eks,b=pan,count=1\na=wye,b=wye,count=1\na=eks,b=wye,count=1\na=wye,b=pan,count=1\na=zee,b=pan,count=1\na=eks,b=zee,count=1\na=zee,b=wye,count=1\na=hat,b=wye,count=1\na=pan,b=wye,count=1\n--- stderr\n--- exit 0\n")]
    [DataRow("abixy.dkvp", "count-distinct -f a,b -u", "field=a,value=pan,count=2\nfield=a,value=eks,count=3\nfield=a,value=wye,count=2\nfield=a,value=zee,count=2\nfield=a,value=hat,count=1\nfield=b,value=pan,count=4\nfield=b,value=wye,count=5\nfield=b,value=zee,count=1\n--- stderr\n--- exit 0\n")]
    [DataRow("abixy.dkvp", "count-distinct -n -f a", "count=5\n--- stderr\n--- exit 0\n")]
    [DataRow("abixy.dkvp", "count-distinct -f a -o N", "a=pan,N=2\na=eks,N=3\na=wye,N=2\na=zee,N=2\na=hat,N=1\n--- stderr\n--- exit 0\n")]
    [DataRow("abixy.dkvp", "count-distinct -x i,x,y", "a=pan,b=pan,count=1\na=eks,b=pan,count=1\na=wye,b=wye,count=1\na=eks,b=wye,count=1\na=wye,b=pan,count=1\na=zee,b=pan,count=1\na=eks,b=zee,count=1\na=zee,b=wye,count=1\na=hat,b=wye,count=1\na=pan,b=wye,count=1\n--- stderr\n--- exit 0\n")]
    [DataRow("abixy.dkvp", "count-distinct -u -f a,nosuch", "field=a,value=pan,count=2\nfield=a,value=eks,count=3\nfield=a,value=wye,count=2\nfield=a,value=zee,count=2\nfield=a,value=hat,count=1\n--- stderr\n--- exit 0\n")]
    [DataRow("mixed.dkvp", "count-distinct -f a,y", "a=pan,y=2,count=2\na=eks,y=5,count=1\na=eks,y=0x10,count=1\n--- stderr\n--- exit 0\n")]
    [DataRow("mixed.dkvp", "count-distinct -u -f a,y", "field=a,value=pan,count=3\nfield=a,value=eks,count=2\nfield=y,value=2,count=2\nfield=y,value=5,count=1\nfield=y,value=-2,count=1\nfield=y,value=0x10,count=1\n--- stderr\n--- exit 0\n")]
    [DataRow("-", "count-distinct", "--- stderr\nmlr count-distinct: -g or -x field names required\n--- exit 1\n")]
    [DataRow("-", "count-distinct -n -u -f a", "--- stderr\nmlr count-distinct: -n requires -a (uniqify entire records)\n--- exit 1\n")]
    [DataRow("abixy.dkvp", "count-distinct -n -f a,b", "count=10\n--- stderr\n--- exit 0\n")]
    [DataRow("abixy.dkvp", "count-distinct -x a -f b", "a=pan,i=1,x=0.3467901443380824,y=0.7268028627434533,count=1\na=eks,i=2,x=0.7586799647899636,y=0.5221511083334797,count=1\na=wye,i=3,x=0.20460330576630303,y=0.33831852551664776,count=1\na=eks,i=4,x=0.38139939387114097,y=0.13418874328430463,count=1\na=wye,i=5,x=0.5732889198020006,y=0.8636244699032729,count=1\na=zee,i=6,x=0.5271261600918548,y=0.49322128674835697,count=1\na=eks,i=7,x=0.6117840605678454,y=0.1878849191181694,count=1\na=zee,i=8,x=0.5985540091064224,y=0.976181385699006,count=1\na=hat,i=9,x=0.03144187646093577,y=0.7495507603507059,count=1\na=pan,i=10,x=0.5026260055412137,y=0.9526183602969864,count=1\n--- stderr\n--- exit 0\n")]
    [DataRow("strs.dkvp", "count-distinct -f k,x", "k=a,x=hello,count=1\nk=a,x=wo,count=1\nk=b,x=,count=1\nk=a,x=0xff,count=1\nk=b,x=-3,count=1\n--- stderr\n--- exit 0\n")]
    [DataRow("-", "count-distinct -f a -x b -n", "count=0\n--- stderr\n--- exit 0\n")]
    [DataRow("-", "count-distinct -f a -S", "--- stderr\nmlr count-distinct: option \"-S\" not recognized\n--- exit 1\n")]
    [DataRow("-", "count-distinct -f a -o", "--- stderr\nmlr count-distinct: option \"-o\" missing argument(s)\n--- exit 1\n")]
    public void Registration_MeasuredCase_MatchesMlr(string fixture, string arguments, string expected)
    {
        string input = StatsFixtures.Get(fixture);

        string actual = StatsVerbRunner.Run(arguments, input);

        Assert.AreEqual(expected, actual);
    }
}
