namespace Snip.Miller.Verbs.Stats.Count;

[TestClass]
public sealed class CountVerbTests
{
    /// <summary>Each case's expected text was measured from mlr 6.24.0 on the same fixture: <c>mlr {arguments} {fixture}</c>.</summary>
    [TestMethod]
    [DataRow("abixy.dkvp", "count", "count=10\n--- stderr\n--- exit 0\n")]
    [DataRow("abixy.dkvp", "count -g a", "a=pan,count=2\na=eks,count=3\na=wye,count=2\na=zee,count=2\na=hat,count=1\n--- stderr\n--- exit 0\n")]
    [DataRow("abixy.dkvp", "count -g a,b", "a=pan,b=pan,count=1\na=eks,b=pan,count=1\na=wye,b=wye,count=1\na=eks,b=wye,count=1\na=wye,b=pan,count=1\na=zee,b=pan,count=1\na=eks,b=zee,count=1\na=zee,b=wye,count=1\na=hat,b=wye,count=1\na=pan,b=wye,count=1\n--- stderr\n--- exit 0\n")]
    [DataRow("abixy.dkvp", "count -n -g a", "count=5\n--- stderr\n--- exit 0\n")]
    [DataRow("abixy.dkvp", "count -d -g a", "--- stderr\nmlr count: option \"-d\" not recognized\n--- exit 1\n")]
    [DataRow("abixy.dkvp", "count -o NUM -g b", "b=pan,NUM=4\nb=wye,NUM=5\nb=zee,NUM=1\n--- stderr\n--- exit 0\n")]
    [DataRow("mixed.dkvp", "count -g a", "a=pan,count=3\na=eks,count=2\n--- stderr\n--- exit 0\n")]
    [DataRow("mixed.dkvp", "count -n -g a", "count=2\n--- stderr\n--- exit 0\n")]
    [DataRow("empty.dkvp", "count", "count=0\n--- stderr\n--- exit 0\n")]
    [DataRow("empty.dkvp", "count -n -g a", "count=0\n--- stderr\n--- exit 0\n")]
    [DataRow("-", "count -x", "--- stderr\nmlr count: option \"-x\" not recognized\n--- exit 1\n")]
    [DataRow("-", "count -g", "--- stderr\nmlr count: option \"-g\" missing argument(s)\n--- exit 1\n")]
    [DataRow("strs.dkvp", "count -g x", "x=hello,count=1\nx=wo,count=1\nx=,count=1\nx=0xff,count=1\nx=-3,count=1\n--- stderr\n--- exit 0\n")]
    [DataRow("abixy.dkvp", "count -g a -S", "--- stderr\nmlr count: option \"-S\" not recognized\n--- exit 1\n")]
    [DataRow("-", "count -n -x", "--- stderr\nmlr count: option \"-x\" not recognized\n--- exit 1\n")]
    public void Registration_MeasuredCase_MatchesMlr(string fixture, string arguments, string expected)
    {
        string input = StatsFixtures.Get(fixture);

        string actual = StatsVerbRunner.Run(arguments, input);

        Assert.AreEqual(expected, actual);
    }
}
