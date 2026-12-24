namespace Snip.Miller.Records;

/// <summary>Which texts of a value a run's float format changes, and that it stays within the run.</summary>
[TestClass]
public sealed class MillerFloatOutputFormatTests
{
    private const string Read = "0.1234567";

    [TestMethod]
    public void OutputText_FloatInARunWithAFormat_IsFormattedAndTheValueIsKept()
    {
        MillerValue read = MillerValue.InferFromText(Read);
        MillerValue computed = MillerValue.FromFloat(2.5);
        using MillerFloatOutputFormat run = MillerFloatOutputFormat.StartRun();
        run.FormatFloat = Bracketed;

        Assert.AreEqual("[0.1]", read.OutputText);
        Assert.AreEqual("[2.5]", computed.OutputText);
        Assert.AreEqual(0.1234567, read.FloatValue);
    }

    [TestMethod]
    [DataRow("12")]
    [DataRow("0x1F")]
    [DataRow("abc")]
    [DataRow("")]
    public void OutputText_NotAFloatInARunWithAFormat_IsKept(string text)
    {
        using MillerFloatOutputFormat run = MillerFloatOutputFormat.StartRun();
        run.FormatFloat = Bracketed;

        Assert.AreEqual(text, MillerValue.InferFromText(text).OutputText);
    }

    [TestMethod]
    public void OriginalText_FloatInARunWithAFormat_IsTheTextReadOrElseTheFormattedOne()
    {
        using MillerFloatOutputFormat run = MillerFloatOutputFormat.StartRun();
        run.FormatFloat = Bracketed;

        Assert.AreEqual(Read, MillerValue.InferFromText(Read).OriginalText);
        Assert.AreEqual("[2.5]", MillerValue.FromFloat(2.5).OriginalText);
        Assert.AreEqual(Read, MillerValueString.OriginalKeyOf(MillerValue.InferFromText(Read)));
        Assert.AreEqual(Read.Length, MillerValueString.CodePointLengthOf(MillerValue.InferFromText(Read)));
    }

    /// <summary>mlr writes a float in a map or an array as a number: the formatted text where that is one, else the float's own digits.</summary>
    [TestMethod]
    public void Of_ArrayInARunWithAFormat_FormatsWhatStaysANumber()
    {
        MillerValue array = MillerValue.FromArray([MillerValue.InferFromText(Read)]);
        using MillerFloatOutputFormat run = MillerFloatOutputFormat.StartRun();

        run.FormatFloat = _ => "0.12";
        Assert.AreEqual("[0.12]", MillerValueString.OriginalKeyOf(array));
        run.FormatFloat = _ => "  0.12";
        Assert.AreEqual("[0.1234567]", MillerValueString.Of(array));
    }

    [TestMethod]
    public void Dispose_RunWithinARun_GivesTheOuterFormatBack()
    {
        MillerValue value = MillerValue.FromFloat(2.5);
        using (MillerFloatOutputFormat outer = MillerFloatOutputFormat.StartRun())
        {
            outer.FormatFloat = Bracketed;
            using (MillerFloatOutputFormat.StartRun())
            {
                Assert.AreEqual("2.5", value.OutputText);
            }

            Assert.AreEqual("[2.5]", value.OutputText);
        }

        Assert.AreEqual("2.5", value.OutputText);
    }

    [TestMethod]
    public async Task OutputText_OnAThreadTheRunStarts_IsFormatted()
    {
        MillerValue value = MillerValue.FromFloat(2.5);
        string? onThread = null;
        Task<string> onTask;
        using (MillerFloatOutputFormat run = MillerFloatOutputFormat.StartRun())
        {
            run.FormatFloat = Bracketed;
            Thread thread = new(() => onThread = value.OutputText);
            thread.Start();
            thread.Join();
            onTask = Task.Run(() => value.OutputText);
        }

        Assert.AreEqual("[2.5]", onThread);
        Assert.AreEqual("[2.5]", await onTask);
        Assert.AreEqual("2.5", await Task.Run(() => value.OutputText));
    }

    private static string Bracketed(double value) => FormattableString.Invariant($"[{value:0.0}]");
}
