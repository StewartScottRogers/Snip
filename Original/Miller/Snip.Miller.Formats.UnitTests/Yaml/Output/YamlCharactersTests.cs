namespace Snip.Miller.Formats.Yaml.Output;

/// <summary>Each answer shows in what mlr 6.24.0 escapes: <c>mlr --ijson --oyaml cat</c>.</summary>
[TestClass]
public sealed class YamlCharactersTests
{
    [TestMethod]
    [DataRow('\n', true, true)]
    [DataRow('\r', true, false)]
    [DataRow('\u0085', true, false)]
    [DataRow('\u2028', true, true)]
    [DataRow('\u2029', true, true)]
    [DataRow('\t', false, false)]
    [DataRow(' ', false, true)]
    [DataRow('~', false, true)]
    [DataRow('\u007f', false, false)]
    [DataRow('\u00a0', false, true)]
    [DataRow('\ud83d', false, false)]
    [DataRow('\ue000', false, true)]
    [DataRow('\ufeff', false, false)]
    [DataRow('\ufffd', false, true)]
    [DataRow('\uffff', false, false)]
    public void IsBreakAndIsPrintable_Character_AreAsInMlrsLibrary(char character, bool isBreak, bool isPrintable) =>
        Assert.AreEqual((isBreak, isPrintable), (YamlCharacters.IsBreak(character), YamlCharacters.IsPrintable(character)));
}
