using Snip.Miller.Verbs.Contracts;

namespace Snip.Miller.Verbs.Values;

/// <summary>Every expectation is measured from the pinned mlr 6.24.0.</summary>
[TestClass]
public sealed class SubstitutionVerbsTests
{
    private const string Input = "abc=hello,bcd=5,x=,y=hollow\n";

    [TestMethod]
    [DataRow("sub", new[] { "-f", "abc,bcd,y", "l", "X" }, "abc=heXlo,bcd=5,x=,y=hoXlow\n", DisplayName = "sub, named fields")]
    [DataRow("sub", new[] { "-f", "y", "l", "X" }, "abc=hello,bcd=5,x=,y=hoXlow\n", DisplayName = "sub, one field")]
    [DataRow("sub", new[] { "-f", "", "l", "X" }, "abc=hello,bcd=5,x=,y=hollow\n", DisplayName = "sub, no names")]
    [DataRow("sub", new[] { "-a", "^$", "X" }, "abc=hello,bcd=5,x=,y=hollow\n", DisplayName = "sub, an empty value stays")]
    [DataRow("sub", new[] { "-r", "-f", "^a,\"^Y\"i", "(l+)", "<\\1\\0\\2>" }, "abc=he<llll>o,bcd=5,x=,y=ho<llll>ow\n", DisplayName = "sub, regexes and captures")]
    [DataRow("sub", new[] { "-r", "-a", "l", "X" }, "abc=heXlo,bcd=5,x=,y=hoXlow\n", DisplayName = "sub, -a after -r")]
    [DataRow("sub", new[] { "-a", "-r", "l", "X" }, "abc=heXlo,bcd=5,x=,y=hoXlow\n", DisplayName = "sub, -r after -a")]
    [DataRow("sub", new[] { "-a", "-f", "y", "l", "X" }, "abc=hello,bcd=5,x=,y=hoXlow\n", DisplayName = "sub, -f after -a")]
    [DataRow("sub", new[] { "-f", "y", "-a", "l", "X" }, "abc=heXlo,bcd=5,x=,y=hoXlow\n", DisplayName = "sub, -a after -f")]
    [DataRow("sub", new[] { "-a", "l", "\\t" }, "abc=he\tlo,bcd=5,x=,y=ho\tlow\n", DisplayName = "sub, a tab")]
    [DataRow("sub", new[] { "-a", "l", "\\\\1" }, "abc=helo,bcd=5,x=,y=holow\n", DisplayName = "sub, an escaped backslash still makes a capture")]
    [DataRow("gsub", new[] { "-a", "l", "X" }, "abc=heXXo,bcd=5,x=,y=hoXXow\n", DisplayName = "gsub")]
    [DataRow("gsub", new[] { "-a", "", "X" }, "abc=XhXeXlXlXoX,bcd=5,x=,y=XhXoXlXlXoXwX\n", DisplayName = "gsub, an empty regex")]
    [DataRow("gsub", new[] { "-f", "nosuch", "(", "X" }, "abc=hello,bcd=5,x=,y=hollow\n", DisplayName = "gsub, a bad regex no field meets")]
    [DataRow("ssub", new[] { "-a", "\\x6c", "\\1" }, "abc=he\\1lo,bcd=5,x=,y=ho\\1low\n", DisplayName = "ssub, escapes in both")]
    [DataRow("ssub", new[] { "-a", "(", "X" }, "abc=hello,bcd=5,x=,y=hollow\n", DisplayName = "ssub, no regex")]
    [DataRow("ssub", new[] { "-a", "", "X" }, "abc=Xhello,bcd=5,x=,y=Xhollow\n", DisplayName = "ssub, nothing to find")]
    public void Run_Flags_SubstitutesAsMiller(string verb, string[] flags, string expected) =>
        Assert.AreEqual(expected, Run(verb).Run(Input, flags));

    [TestMethod]
    [DataRow("sub", new[] { "-a", "(", "X" }, "mlr: error parsing regexp: missing closing ): `(`\n")]
    [DataRow("sub", new[] { "-r", "-f", "a,(", "l", "X" }, "mlr sub: invalid regex \"(\": error parsing regexp: missing closing ): `(`\n")]
    [DataRow("ssub", new[] { "-r", "-f", "a(,b", "l", "X" }, "mlr sub: invalid regex \"a(\": error parsing regexp: missing closing ): `a(`\n")]
    public void Run_RegexThatDoesNotCompile_StopsWithMillersMessage(string verb, string[] flags, string expected)
    {
        VerbStoppedException exception = Assert.ThrowsExactly<VerbStoppedException>(() => Run(verb).Run(Input, flags));

        Assert.AreEqual(expected, exception.StandardErrorText);
    }

    [TestMethod]
    [DataRow("sub")]
    [DataRow("sub", "-q", "a", "b")]
    [DataRow("sub", "l", "X")]
    [DataRow("sub", "-r", "l", "X")]
    [DataRow("gsub", "-a")]
    [DataRow("gsub", "-a", "l")]
    [DataRow("ssub", "-f", "a", "l")]
    public void Parse_WrongArguments_WritesOnlyTheUsage(string verb, params string[] flags)
    {
        VerbParseResult result = Run(verb).Parse(flags);

        Assert.AreEqual((VerbParseOutcome.Failed, Entry(verb).Usage, 1), (result.Outcome, result.StandardError, result.ExitCode));
    }

    [TestMethod]
    public void Parse_FieldsFlagWithoutValue_IsRefused() =>
        Assert.AreEqual("mlr ssub: option \"-f\" missing argument(s)\n", Run("ssub").Parse("-f").StandardError);

    private static VerbTestRun Run(string verb) => new(Entry(verb));

    private static VerbEntry Entry(string verb) => ValuesVerbCatalogue.Verbs.Single(entry => entry.Name == verb);
}
