using Snip.Miller.Verbs.Contracts;

namespace Snip.Miller.Verbs.Summaries;

/// <summary>Every expectation is measured from the pinned mlr 6.24.0.</summary>
[TestClass]
public sealed class SummaryVerbTests
{
    [TestMethod]
    [DataRow("median")]
    [DataRow("lof", "--transpose")]
    public void Run_Cancelled_StopsSortingTheValues(string summarizer, params string[] flags) =>
        Assert.ThrowsExactly<OperationCanceledException>(
            () => new VerbTestRun(SummaryVerb.Entry) { Cancellation = new CancellationToken(true) }.Run("x=2\nx=1\nx=3\n", ["-a", summarizer, .. flags]));

    // Ints, a float column with an int in it, text, empty values, and a mixed column the third record lacks.
    private const string Table =
        "i=3,f=0.5,t=pan,e=,m=1\n" +
        "i=1,f=1.25,t=eks,e=5,m=x\n" +
        "i=4,f=-3,t=pan,e=\n" +
        "i=10,f=2e2,t=wye,e=7,m=0x1F\n" +
        "i=5,f=0.5,t=zee,e=,m=2.50\n";

    [TestMethod]
    public void Run_NoFlags_ShowsTheDefaultSummarizersOfEachField() =>
        Assert.AreEqual(
            "field_name=i,field_type=int,count=5,null_count=0,distinct_count=5,mean=4.6,min=1,max=10\n" +
            "field_name=f,field_type=float-int,count=5,null_count=0,distinct_count=4,mean=39.85,min=-3,max=200\n" +
            "field_name=t,field_type=string,count=5,null_count=0,distinct_count=4,mean=,min=eks,max=zee\n" +
            "field_name=e,field_type=empty-int,count=5,null_count=3,distinct_count=3,mean=6,min=5,max=\n" +
            "field_name=m,field_type=int-string-float,count=4,null_count=0,distinct_count=4,mean=11.5,min=1,max=x\n",
            Run());

    [TestMethod]
    public void Run_AllTransposed_ShowsARecordForEachSummarizer() =>
        Assert.AreEqual(
            "field_name=field_type,i=int,f=float-int,t=string,e=empty-int,m=int-string-float\n" +
            "field_name=count,i=5,f=5,t=5,e=5,m=4\n" +
            "field_name=null_count,i=0,f=0,t=0,e=3,m=0\n" +
            "field_name=distinct_count,i=5,f=4,t=4,e=3,m=4\n" +
            "field_name=mode,i=3,f=0.5,t=pan,e=5,m=1\n" +
            "field_name=sum,i=23,f=199.25,t=0,e=12,m=34.5\n" +
            "field_name=mean,i=4.6,f=39.85,t=,e=6,m=11.5\n" +
            "field_name=stddev,i=3.361547262794322,f=89.54181983855365,t=,e=1.4142135623730951,m=16.904141504376966\n" +
            "field_name=var,i=11.3,f=8017.7375,t=,e=2,m=285.75\n" +
            "field_name=skewness,i=0.5610564277913126,f=1.0723937480108006,t=,e=0,m=0.38149342845763623\n" +
            "field_name=minlen,i=1,f=2,t=3,e=0,m=1\n" +
            "field_name=maxlen,i=2,f=4,t=3,e=1,m=4\n" +
            "field_name=min,i=1,f=-3,t=eks,e=5,m=1\n" +
            "field_name=p25,i=3,f=0.5,t=pan,e=7,m=2.50\n" +
            "field_name=median,i=4,f=0.5,t=pan,e=,m=0x1F\n" +
            "field_name=p75,i=5,f=1.25,t=wye,e=,m=x\n" +
            "field_name=max,i=10,f=200,t=zee,e=,m=x\n" +
            "field_name=iqr,i=2,f=0.75,t=,e=,m=\n" +
            "field_name=lof,i=-3,f=-1.75,t=,e=,m=\n" +
            "field_name=lif,i=0,f=-0.625,t=,e=,m=\n" +
            "field_name=uif,i=8,f=2.375,t=,e=,m=\n" +
            "field_name=uof,i=11,f=3.5,t=,e=,m=\n",
            Run("--all", "--transpose"));

    [TestMethod]
    public void Run_ChosenSummarizers_AreShownInMillersOrder() =>
        Assert.AreEqual(
            "field_name=i,p25=3,max=10,iqr=2\n" +
            "field_name=f,p25=0.5,max=200,iqr=0.75\n" +
            "field_name=t,p25=pan,max=zee,iqr=\n" +
            "field_name=e,p25=7,max=,iqr=\n" +
            "field_name=m,p25=2.50,max=x,iqr=\n",
            Run("-a", "max,p25,iqr,max"));

    [TestMethod]
    public void Run_ExcludedSummarizers_ShowsTheOthers() =>
        Assert.StartsWith(
            "field_name=i,field_type=int,count=5,null_count=0,distinct_count=5,minlen=1,maxlen=2,median=4,p75=5,max=10,iqr=2,lof=-3,lif=0,uif=8,uof=11\n",
            Run("-x", "mean,min,p25,mode,sum,var,skewness,stddev"));

    [TestMethod]
    public void Run_NoSummarizers_ShowsOnlyTheFieldNames() =>
        Assert.AreEqual("field_name=i\nfield_name=f\nfield_name=t\nfield_name=e\nfield_name=m\n", Run("-a", string.Empty));

    [TestMethod]
    [DataRow("-a", "mean,nosuch", "mlr summary: summarizer \"nosuch\" not found\n")]
    [DataRow("-a", "mean,,", "mlr summary: summarizer \"\" not found\n")]
    [DataRow("-x", "nosuch", "mlr summary: exclude summarizer \"nosuch\" not found\n")]
    public void Parse_UnknownSummarizer_IsRefused(string flag, string names, string expected) =>
        Assert.AreEqual(expected, new VerbTestRun(SummaryVerb.Entry).Parse(flag, names).StandardError);

    [TestMethod]
    [DataRow("-a")]
    [DataRow("-x")]
    public void Parse_FlagWithoutValue_IsRefused(string flag) =>
        Assert.AreEqual($"mlr summary: option \"{flag}\" missing argument(s)\n", new VerbTestRun(SummaryVerb.Entry).Parse(flag).StandardError);

    private static string Run(params string[] flags) => new VerbTestRun(SummaryVerb.Entry).Run(Table, flags);
}
