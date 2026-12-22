namespace Snip.Fzf.Options;

[TestClass]
public sealed class FzfFieldExpressionsTests
{
    [TestMethod]
    [DataRow("1", 1, 1)]
    [DataRow("-1", -1, -1)]
    [DataRow("01", 1, 1)]
    [DataRow("..2", null, 2)]
    [DataRow("2..", 2, null)]
    [DataRow("..", null, null)]
    [DataRow("-2..-1", -2, -1)]
    [DataRow("3..1", 3, 1)]
    [DataRow("2..1", 2, 1)]
    [DataRow("-1..-2", -1, -2)]
    [DataRow("1..-1", 1, -1)]
    [DataRow("9999999999", int.MaxValue, int.MaxValue)]
    [DataRow("-9999999999", -int.MaxValue, -int.MaxValue)]
    [DataRow("1..9999999999", 1, int.MaxValue)]
    public void TryParseRanges_ValidRange_GivesBounds(string expression, int? begin, int? end)
    {
        IReadOnlyList<FzfFieldRange>? ranges = FzfFieldExpressions.TryParseRanges(expression);

        Assert.AreEqual(new FzfFieldRange(begin, end), ranges!.Single());
    }

    [TestMethod]
    [DataRow("0")]
    [DataRow("1,,2")]
    [DataRow("1, 2")]
    [DataRow("1.2")]
    [DataRow("a..")]
    [DataRow("..b")]
    [DataRow("1...")]
    [DataRow("")]
    [DataRow("+1")]
    [DataRow("-")]
    [DataRow("99999999999999999999")]
    [DataRow("-3..1")]
    [DataRow("-2..1")]
    [DataRow("-1..0")]
    [DataRow("1..2..3")]
    [DataRow("...")]
    [DataRow("1\n")]
    [DataRow("1\0")]
    public void TryParseRanges_InvalidRange_GivesNull(string expression) =>
        Assert.IsNull(FzfFieldExpressions.TryParseRanges(expression));

    [TestMethod]
    [DataRow("{n}")]
    [DataRow("x{} {2}")]
    [DataRow("{1..2}y")]
    [DataRow("{0}")]
    [DataRow("{,}")]
    [DataRow("{-3..1}")]
    [DataRow("{99999999999999999999}")]
    public void ParseSelection_TemplateWithPlaceholder_KeepsTheTemplate(string template)
    {
        FzfFieldSelection selection = FzfFieldExpressions.ParseSelection(template);

        Assert.AreEqual(template, selection.Expression);
        Assert.IsNull(selection.Ranges);
    }

    /// <summary>Measured with fzf 0.76.0: a value of field index characters only is a range list, so a bad one is no template.</summary>
    [TestMethod]
    [DataRow("--nth", "-3..1", "invalid format: -3..1")]
    [DataRow("--nth", "", "invalid format: ")]
    [DataRow("--nth", "{0}", "invalid format: {0}")]
    [DataRow("--id-nth", "-2..1", "invalid format: -2..1")]
    [DataRow("--with-nth", "-3..1", "invalid format: -3..1")]
    [DataRow("--accept-nth", "-3..1", "invalid format: -3..1")]
    [DataRow("--with-nth", "0", "invalid format: 0")]
    [DataRow("--accept-nth", "0", "invalid format: 0")]
    [DataRow("--with-nth", "1,", "invalid format: 1,")]
    [DataRow("--accept-nth", "1,", "invalid format: 1,")]
    [DataRow("--with-nth", ",", "invalid format: ,")]
    [DataRow("--accept-nth", ",", "invalid format: ,")]
    [DataRow("--with-nth", "", "template should include at least 1 placeholder: ")]
    [DataRow("--accept-nth", "+1", "template should include at least 1 placeholder: +1")]
    [DataRow("--with-nth", "{}", "template should include at least 1 placeholder: {}")]
    [DataRow("--accept-nth", "{+1}", "template should include at least 1 placeholder: {+1}")]
    public void Parse_FieldExpressionFzfRefuses_GivesItsMessage(string option, string value, string message)
    {
        FzfOptionsParseResult result = Parse(option, value);

        Assert.IsNull(result.Options);
        Assert.AreEqual(message, result.ErrorMessage);
    }

    /// <summary>Measured with fzf 0.76.0: a placeholder that names no field is still a template, and prints as nothing.</summary>
    [TestMethod]
    [DataRow("{0}")]
    [DataRow("{,}")]
    public void Parse_TemplateNamingNoField_IsATemplateForBothOptions(string template)
    {
        FzfFieldSelection expected = new(template, null);

        Assert.AreEqual(expected, Parse("--with-nth", template).Options!.WithNth);
        Assert.AreEqual(expected, Parse("--accept-nth", template).Options!.AcceptNth);
    }

    /// <summary>Measured with fzf 0.76.0: an index past 32 bits is a range naming a field no record has.</summary>
    [TestMethod]
    public void Parse_IndexPast32Bits_IsARangeForBothOptions()
    {
        FzfFieldRange expected = new(int.MaxValue, int.MaxValue);

        Assert.AreEqual(expected, Parse("--with-nth", "9999999999").Options!.WithNth!.Ranges!.Single());
        Assert.AreEqual(expected, Parse("--accept-nth", "9999999999").Options!.AcceptNth!.Ranges!.Single());
    }

    private static FzfOptionsParseResult Parse(string option, string value) =>
        FzfOptionsParser.Parse([$"{option}={value}"], static _ => null, static _ => throw new InvalidOperationException("No default options file is named."));
}
