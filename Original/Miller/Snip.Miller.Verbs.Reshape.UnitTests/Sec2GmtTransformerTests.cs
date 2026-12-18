using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Reshape;

[TestClass]
public sealed class Sec2GmtTransformerTests
{
    // Each row's records and types measured on mlr 6.24.0: mlr {command line} {fixture}, and again
    // with then put 'for (k,v in $*) { $[k] = typeof(v) }'.
    [TestMethod]
    [DataRow("sec2gmt t,u,v,w,x,y,z,nosuch", "times", "t=1970-01-01T00:00:00Z,u=2017-07-14T02:40:00Z,v=hello,w=,x=1969-12-31T23:59:58Z,y=1970-01-01T00:04:15Z,z=1970-01-01T00:16:40Z\nt=1969-12-30T23:59:59Z,u=10000-01-01T00:00:00Z,v=55840-11-08T22:15:23Z,w=1970-01-01T00:00:17Z,x=true\nt=0000-12-31T23:59:59Z,u=2017-07-14T02:40:00Z,v=1969-12-31T23:59:59Z", "t=string,u=string,v=string,w=empty,x=string,y=string,z=string\nt=string,u=string,v=string,w=string,x=string\nt=string,u=string,v=string")]
    [DataRow("sec2gmt -3 t,u,v,w,x,y,z", "times", "t=1970-01-01T00:00:00.000Z,u=2017-07-14T02:40:00.123Z,v=hello,w=,x=1969-12-31T23:59:58.500Z,y=1970-01-01T00:04:15.000Z,z=1970-01-01T00:16:40.000Z\nt=1969-12-30T23:59:59.000Z,u=10000-01-01T00:00:00.000Z,v=55840-11-08T22:15:23.000Z,w=1970-01-01T00:00:17.000Z,x=true\nt=0000-12-31T23:59:59.000Z,u=2017-07-14T02:40:00.000Z,v=1969-12-31T23:59:59.000Z", "t=string,u=string,v=string,w=empty,x=string,y=string,z=string\nt=string,u=string,v=string,w=string,x=string\nt=string,u=string,v=string")]
    [DataRow("sec2gmt -9 --millis t,u,v,w,x,y,z", "times", "t=1970-01-01T00:00:00.000000000Z,u=1970-01-18T08:40:00.000123455Z,v=hello,w=,x=1969-12-31T23:59:59.998500000Z,y=1970-01-01T00:00:00.255000000Z,z=1970-01-01T00:00:01.000000000Z\nt=1969-12-31T23:58:33.599000000Z,u=1978-01-11T21:31:40.800000000Z,v=2023-11-14T22:13:20.123000000Z,w=1970-01-01T00:00:00.017000000Z,x=true\nt=1968-01-12T20:06:43.199000000Z,u=1970-01-18T08:40:00.000000000Z,v=1969-12-31T23:59:59.999000000Z", "t=string,u=string,v=string,w=empty,x=string,y=string,z=string\nt=string,u=string,v=string,w=string,x=string\nt=string,u=string,v=string")]
    [DataRow("sec2gmt -6 --micros t,u,v,x", "times", "t=1970-01-01T00:00:00.000000Z,u=1970-01-01T00:25:00.000000Z,v=hello,w=,x=1969-12-31T23:59:59.999998Z,y=0xff,z=1e3\nt=1969-12-31T23:59:59.913599Z,u=1970-01-03T22:23:22.300800Z,v=1970-01-20T16:13:20.000123Z,w=17,x=true\nt=1969-12-31T06:44:24.403199Z,u=1970-01-01T00:25:00.000000Z,v=1969-12-31T23:59:59.999999Z", "t=string,u=string,v=string,w=empty,x=string,y=int,z=float\nt=string,u=string,v=string,w=int,x=string\nt=string,u=string,v=string")]
    [DataRow("sec2gmt --nanos -1 t,u,v,x", "times", "t=1970-01-01T00:00:00.0Z,u=1970-01-01T00:00:01.5Z,v=hello,w=,x=1969-12-31T23:59:59.9Z,y=0xff,z=1e3\nt=1969-12-31T23:59:59.9Z,u=1970-01-01T00:04:13.4Z,v=1970-01-01T00:28:20.0Z,w=17,x=true\nt=1969-12-31T23:58:57.8Z,u=1970-01-01T00:00:01.5Z,v=1969-12-31T23:59:59.9Z", "t=string,u=string,v=string,w=empty,x=string,y=int,z=float\nt=string,u=string,v=string,w=int,x=string\nt=string,u=string,v=string")]
    [DataRow("sec2gmt -2 -5 -4 -7 -8 u", "times", "t=0,u=2017-07-14T02:40:00.12345600Z,v=hello,w=,x=-1.5,y=0xff,z=1e3\nt=-86401,u=10000-01-01T00:00:00.00000000Z,v=1700000000123,w=17,x=true\nt=-62135596801,u=2017-07-14T02:40:00.00000000Z,v=-1", "t=int,u=string,v=string,w=empty,x=float,y=int,z=float\nt=int,u=string,v=int,w=int,x=string\nt=int,u=string,v=int")]
    [DataRow("sec2gmt --millis --nanos u,v", "times", "t=0,u=1970-01-01T00:00:01Z,v=hello,w=,x=-1.5,y=0xff,z=1e3\nt=-86401,u=1970-01-01T00:04:13Z,v=1970-01-01T00:28:20Z,w=17,x=true\nt=-62135596801,u=1970-01-01T00:00:01Z,v=1969-12-31T23:59:59Z", "t=int,u=string,v=string,w=empty,x=float,y=int,z=float\nt=int,u=string,v=string,w=int,x=string\nt=int,u=string,v=string")]
    public void TransformRecord_Fixture_GivesMlrsRecords(string commandLine, string fixture, string expected, string expectedTypes)
    {
        IReadOnlyList<MillerMap> records = VerbHarness.Run(commandLine, Fixtures.Get(fixture));

        Assert.AreEqual(expected, DkvpText.Write(records));
        Assert.AreEqual(expectedTypes, DkvpText.WriteTypes(records));
    }
}
