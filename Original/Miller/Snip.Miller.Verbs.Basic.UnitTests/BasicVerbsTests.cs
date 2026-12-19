namespace Snip.Miller.Verbs.Basic;

[TestClass]
public sealed class BasicVerbsTests
{
    [TestMethod]
    public void All_ListsTheTenBasicVerbs()
    {
        string[] names = [.. BasicVerbs.All.Select(verb => verb.Name)];

        CollectionAssert.AreEqual(new[] { "cat", "cut", "having-fields", "head", "label", "rename", "reorder", "sort", "tail", "uniq" }, names);
    }

    [TestMethod]
    public void Find_KnownName_GivesTheVerb()
    {
        BasicVerb? verb = BasicVerbs.Find("sort");

        Assert.AreSame(SortVerb.Verb, verb);
    }

    [TestMethod]
    public void Find_UnknownName_GivesNull()
    {
        BasicVerb? verb = BasicVerbs.Find("stats1");

        Assert.IsNull(verb);
    }

    [TestMethod]
    public void Parse_VerbInsideCommandLine_ReadsFromItsIndex()
    {
        VerbParse parse = HeadVerb.Verb.Parse(["--icsv", "head", "-n", "1", "then", "cat"], 1);

        Assert.AreEqual(4, parse.End);
        Assert.IsNotNull(parse.Transformer);
    }

    [TestMethod]
    public void Parse_PanicInsideCommandLine_CountsTheProgramName()
    {
        VerbParse parse = HeadVerb.Verb.Parse(["--icsv", "head", "-n"], 1);

        Assert.AreEqual("panic: runtime error: index out of range [4] with length 4\n", parse.ErrorText);
    }
}
