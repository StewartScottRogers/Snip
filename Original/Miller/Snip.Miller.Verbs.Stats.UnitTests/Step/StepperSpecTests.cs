namespace Snip.Miller.Verbs.Stats.Step;

[TestClass]
public sealed class StepperSpecTests
{
    [TestMethod]
    public void Parse_ShiftLeadBeyondAnArray_IsRefused()
    {
        // mlr 6.24.0 takes the count and runs out of memory sizing its window at the first
        // record; Snip refuses it while reading the flags (a known difference, ADR-0125).
        StepperSpec? spec = StepperSpec.Parse("shift_lead_3000000000", out string errorMessage);

        Assert.IsNull(spec);
        Assert.AreEqual("stepper \"shift_lead_3000000000\": count must be a positive integer", errorMessage);
    }

    [TestMethod]
    public void Parse_ShiftLagBeyondAnArray_IsTaken()
    {
        StepperSpec? spec = StepperSpec.Parse("shift_lag_3000000000", out string errorMessage);

        Assert.AreEqual(new StepperSpec("shift_lag_3000000000", "shift_lag", 3000000000, 0, 0), spec);
        Assert.AreEqual(string.Empty, errorMessage);
    }

    [TestMethod]
    public void Parse_ShiftLead_KeepsItsCountForward()
    {
        StepperSpec? spec = StepperSpec.Parse("shift_lead_4", out _);

        Assert.AreEqual(new StepperSpec("shift_lead_4", "shift_lead", 4, 0, 4), spec);
    }
}
