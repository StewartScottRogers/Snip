namespace Snip.Jq.Builtins.Dates.UnitTests;

/// <summary>
/// <c>mktime</c> against jq-1.8.2 on Windows: <c>_mkgmtime</c> normalises fields out of range, takes a starting year
/// from 1969 to 3002, answers from 1969-12-31T12:00:00Z to 3001-01-19T21:59:59Z, and returns -1 and -2 as its own
/// failure values.
/// </summary>
[TestClass]
public sealed class JqMktimeBuiltinTests
{
    [TestMethod]
    [DataRow("[2015,2,5,23,51,47,4,63]|mktime", "1425599507")]
    [DataRow("[2015,2,5,23,51,47.9,4,63]|mktime", "1425599507")]
    [DataRow("[2015,2,5]|mktime", "1425513600")]
    [DataRow("[2015,2,5.5]|mktime", "1425513600")]
    [DataRow("[2015.7,2.9,5.9,1.9,1.9,1.9]|mktime", "1425517261")]
    [DataRow("[2015,14,40,25,61,61]|mktime", "1460253721")]
    [DataRow("[2015,0,-5,0,0,0]|mktime", "1419552000")]
    [DataRow("[2015,-25,1,0,0,0]|mktime", "1354320000")]
    [DataRow("[2015,2,5,1,1,1,1,1,1,1]|mktime", "1425517261")]
    [DataRow("[2015,2,5,0,0,0,0,0,\"x\"]|mktime", "1425513600")]
    [DataRow("[2015,2,5,1,1,1e300]|mktime", "3573000907")]
    [DataRow("[2015,0,1,0,0,2147483647]|mktime", "3567554047")]
    [DataRow("[1970,0,1,0,0,0]|mktime", "0")]
    [DataRow("[1969,12,1,0,0,0]|mktime", "0")]
    [DataRow("[1969,11,31,12,0,0]|mktime", "-43200")]
    [DataRow("[1970,0,1,0,0,-3]|mktime", "-3")]
    [DataRow("[3001,0,19,21,59,59]|mktime", "32536850399")]
    [DataRow("[3002,-12,1,0,0,0]|mktime", "32535216000")]
    [DataRow("[1970,0,1,0,0,-1]|mktime", ": invalid gmtime representation")]
    [DataRow("[1969,11,31,23,59,58]|mktime", ": mktime not supported on this platform")]
    [DataRow("[1970,0,1,0,0,-43201]|mktime", ": invalid gmtime representation")]
    [DataRow("[3001,0,19,22,0,0]|mktime", ": invalid gmtime representation")]
    [DataRow("[1968,24,1,0,0,0]|mktime", ": invalid gmtime representation")]
    [DataRow("[3003,-24,1,0,0,0]|mktime", ": invalid gmtime representation")]
    [DataRow("[0,0,1,0,0,0]|mktime", ": invalid gmtime representation")]
    [DataRow("[]|mktime", ": invalid gmtime representation")]
    [DataRow("[1e300,2,5,1,1,1]|mktime", ": invalid gmtime representation")]
    [DataRow("[-1e300,2,5,1,1,1]|mktime", ": invalid gmtime representation")]
    [DataRow("[2015,2,5,1,1,-1e300]|mktime", ": invalid gmtime representation")]
    [DataRow("[2015,2147483647,1,0,0,0]|mktime", ": invalid gmtime representation")]
    [DataRow("[2015,0,2147483647,0,0,0]|mktime", ": invalid gmtime representation")]
    [DataRow("[2015,0,1,2147483647,0,0]|mktime", ": invalid gmtime representation")]
    [DataRow("[2015,0,1,0,2147483647,0]|mktime", ": invalid gmtime representation")]
    [DataRow("\"x\"|mktime", ": mktime requires array inputs")]
    [DataRow("[2015,2,5,1,1,\"a\"]|mktime", ": mktime requires parsed datetime inputs")]
    [DataRow("[2015,2,5,1,1,1,\"x\",\"y\"]|mktime", ": mktime requires parsed datetime inputs")]
    [DataRow("[2015,2,5,0,0,0,0,null]|mktime", ": mktime requires parsed datetime inputs")]
    [DataRow("[null]|mktime", ": mktime requires parsed datetime inputs")]
    public void Invoke_BrokenDownTime_MatchesJq(string program, string expected)
    {
        Assert.AreEqual(expected, DateProgramRunner.Run(program));
    }

    [TestMethod]
    public void Invoke_GmtimeOutput_GivesTheSecondsBack()
    {
        Assert.AreEqual("1425599621", DateProgramRunner.Run("1425599621|gmtime|mktime"));
    }
}
