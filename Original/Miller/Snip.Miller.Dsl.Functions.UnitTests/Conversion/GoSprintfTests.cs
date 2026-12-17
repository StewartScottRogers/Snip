namespace Snip.Miller.Dsl.Functions.ConversionFunctions;

/// <summary>
/// Go's <c>fmt.Sprintf</c> where mlr's DSL cannot reach it from the command line (its lexer refuses a
/// character outside the Basic Multilingual Plane in a string literal), so the expected text is Go's
/// documented bad-verb form for a verb that is one whole character.
/// </summary>
[TestClass]
public sealed class GoSprintfTests
{
    [TestMethod]
    public void FormatInteger_VerbOutsideTheBasicMultilingualPlane_NamesTheWholeCharacter()
    {
        string formatted = GoSprintf.FormatInteger("%\U0001F600!", 17, grouped: false);

        Assert.AreEqual("%!\U0001F600(int64=17)!", formatted);
    }
}
