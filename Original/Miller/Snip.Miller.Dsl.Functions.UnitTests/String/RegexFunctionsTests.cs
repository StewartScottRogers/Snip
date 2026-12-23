namespace Snip.Miller.Dsl.Functions.StringFunctions;

/// <summary>Expected values measured with <c>mlr -n put 'end{print ...}'</c> on the pinned mlr 6.24.0.</summary>
[TestClass]
public sealed class RegexFunctionsTests
{
    [TestMethod]
    [DataRow("sub", "s:abcabc|s:b|s:X", "string:aXcabc")]
    [DataRow("gsub", "s:abcabc|s:b|s:X", "string:aXcaXc")]
    [DataRow("sub", "s:abcde|s:(b)(c)|s:<\\2\\1>", "string:a<cb>de")]
    [DataRow("gsub", "s:abab|s:(a)(b)|s:\\2\\1\\3", "string:baba")]
    [DataRow("sub", "s:abc|s:(b)|s:\\0\\1\\9", "string:abbc")]
    [DataRow("sub", "s:ab|s:(?P<x>a)|s:<\\1>", "string:<a>b")]
    [DataRow("sub", "s:ABC|s:\"b\"i|s:x", "string:AxC")]
    [DataRow("sub", "s:ABC|s:/b/i|s:x", "string:AxC")]
    [DataRow("sub", "s:abc|s:\"b\"|s:x", "string:axc")]
    [DataRow("sub", "s:abc|s:/b/|s:x", "string:axc")]
    [DataRow("sub", "s:a.c|s:.|s:x", "string:x.c")]
    [DataRow("sub", "i:12345|s:3|s:x", "error")]
    [DataRow("sub", "s:abc|i:1|s:x", "error")]
    [DataRow("sub", "s:abc|s:b|i:1", "error")]
    [DataRow("sub", "absent|s:b|s:x", "absent")]
    [DataRow("sub", "s:abc|absent|s:x", "absent")]
    [DataRow("sub", "s:abc|s:b|absent", "absent")]
    [DataRow("sub", "error|s:b|s:x", "error")]
    [DataRow("sub", "empty|s:^|s:x", "string:x")]
    [DataRow("sub", "s:abc|s:z|s:x", "string:abc")]
    [DataRow("gsub", "s:abc|empty|s:-", "string:-a-b-c-")]
    [DataRow("gsub", "s:aaa|s:a*|s:-", "string:-")]
    [DataRow("gsub", "s:héllo|s:l|s:L", "string:héLLo")]
    [DataRow("gsub", "s:a b  c|s:\\s+|s:_", "string:a_b_c")]
    [DataRow("gsub", "s:a1b22|s:\\d|s:#", "string:a#b##")]
    [DataRow("regextract", "s:abc123def456|s:[0-9]+", "string:123")]
    [DataRow("regextract", "s:abc|s:[0-9]+", "absent")]
    [DataRow("regextract", "i:12345|s:3", "error")]
    [DataRow("regextract", "s:abc|i:1", "error")]
    [DataRow("regextract", "absent|s:a", "error")]
    [DataRow("regextract", "s:ABC|s:\"b\"i", "string:B")]
    [DataRow("regextract", "empty|s:x*", "error")]
    [DataRow("regextract_or_else", "s:abc123|s:[0-9]+|s:no", "string:123")]
    [DataRow("regextract_or_else", "s:abc|s:[0-9]+|s:no", "string:no")]
    [DataRow("regextract_or_else", "s:abc|s:[0-9]+|i:7", "int:7")]
    [DataRow("regextract_or_else", "i:12|s:1|s:no", "error")]
    [DataRow("regextract_or_else", "absent|s:1|s:no", "error")]
    [DataRow("regextract_or_else", "s:abc|s:[0-9]+|absent", "absent")]
    [DataRow("strmatch", "s:abc|s:\"B\"i", "bool:true")]
    [DataRow("strmatch", "s:abc|s:x", "bool:false")]
    [DataRow("strmatch", "i:12345|s:34", "bool:true")]
    [DataRow("strmatch", "i:12345|i:34", "error")]
    [DataRow("strmatch", "absent|s:a", "error")]
    [DataRow("strmatch", "s:a|absent", "error")]
    [DataRow("strmatch", "error|s:a", "error")]
    [DataRow("strmatch", "empty|empty", "bool:true")]
    [DataRow("strmatch", "true|s:t", "bool:true")]
    [DataRow("strmatch", "map1|s:a", "error")]
    [DataRow("strmatchx", "s:abc|s:x", "map:{matched=bool:false}")]
    [DataRow("strmatchx", "s:abc|s:b", "map:{matched=bool:true,full_capture=string:b,full_start=int:2,full_end=int:2}")]
    [DataRow("strmatchx", "s:héllo|s:(l+)", "map:{matched=bool:true,full_capture=string:ll,full_start=int:3,full_end=int:4,captures=array:[string:ll],starts=array:[int:3],ends=array:[int:4]}")]
    [DataRow("strmatchx", "i:12345|s:3(4)", "map:{matched=bool:true,full_capture=string:34,full_start=int:3,full_end=int:4,captures=array:[string:4],starts=array:[int:4],ends=array:[int:4]}")]
    [DataRow("strmatchx", "s:abcd|s:(b)(x)?(c)", "map:{matched=bool:true,full_capture=string:bc,full_start=int:2,full_end=int:3,captures=array:[string:b,empty,string:c],starts=array:[int:2,int:-1,int:3],ends=array:[int:2,int:-1,int:3]}")]
    [DataRow("strmatchx", "absent|s:a", "error")]
    [DataRow("strmatchx", "s:a|i:1", "error")]
    public void Call_Input_GivesMeasuredValue(string name, string input, string expected)
    {
        string result = StringCalls.CallAndDescribe(name, input);

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [DataRow("strmatch", "s:abc|s:(", "mlr: error parsing regexp: missing closing ): `(`")]
    [DataRow("regextract", "s:abc|s:[", "mlr: error parsing regexp: missing closing ]: `[`")]
    [DataRow("sub", "s:abc|s:)|s:x", "mlr: error parsing regexp: unexpected ): `)`")]
    [DataRow("strmatch", "s:ab|s:a(?=b)", "mlr: error parsing regexp: invalid or unsupported Perl syntax: `(?=`")]
    [DataRow("strmatch", "s:ab|s:(?!a)b", "mlr: error parsing regexp: invalid or unsupported Perl syntax: `(?!`")]
    [DataRow("strmatch", "s:ab|s:(?>a)", "mlr: error parsing regexp: invalid or unsupported Perl syntax: `(?>`")]
    [DataRow("strmatch", "s:ab|s:[(?=]\\((?<=a)b", "mlr: error parsing regexp: invalid named capture: `(?<=a)b`")]
    [DataRow("strmatch", "s:ab|s:/(?<!a)b/i", "mlr: error parsing regexp: invalid named capture: `(?<!a)b`")]
    [DataRow("sub", "s:aab|s:(a)\\1b|s:x", "mlr: error parsing regexp: invalid escape sequence: `\\1`")]
    public void Call_PatternThatDoesNotParse_ThrowsMillersMessage(string name, string input, string expected)
    {
        MillerRegexException exception = Assert.ThrowsExactly<MillerRegexException>(() => StringCalls.Call(name, input));

        Assert.AreEqual(expected, exception.Message);
    }

    [TestMethod]
    public void Call_PatternErrorSnipDoesNotMap_ThrowsWithDotNetDescription()
    {
        MillerRegexException exception = Assert.ThrowsExactly<MillerRegexException>(() => StringCalls.Call("strmatch", "s:abc|s:a{2,1}"));

        Assert.StartsWith("mlr: error parsing regexp: ", exception.Message);
        Assert.IsNotNull(exception.InnerException);
    }

    [TestMethod]
    public void Call_BalancingGroup_ThrowsWithDotNetDescription()
    {
        MillerRegexException exception = Assert.ThrowsExactly<MillerRegexException>(() => StringCalls.Call("strmatch", "s:abc|s:(?<b>x)(?<a-b>y)"));

        Assert.StartsWith("mlr: error parsing regexp: ", exception.Message);
    }

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = false)]
    public void Call_NestedRepetition_DoesNotBacktrack()
    {
        string text = new string('a', 5_000) + "!";

        Assert.AreEqual("string:" + text, StringCalls.CallAndDescribe("sub", $"s:{text}|s:(a+)+$|s:x"));
    }

    [TestMethod]
    public void Call_MorePatternsThanAreKept_StillMatches()
    {
        for (int number = 0; number < 600; number++)
        {
            Assert.AreEqual("string:<x>", StringCalls.CallAndDescribe("sub", $"s:<{number}>|s:{number}|s:x"));
        }
    }

    [TestMethod]
    public void MillerRegexException_Constructors_KeepTheMessage()
    {
        Assert.IsNotNull(new MillerRegexException().Message);
        Assert.AreEqual("m", new MillerRegexException("m").Message);
    }
}
