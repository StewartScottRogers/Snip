namespace Snip.Conformance;

/// <summary>What both programs produced for one case, and how they differ.</summary>
/// <param name="Upstream">What the upstream produced: the expected result.</param>
/// <param name="Snip">What Snip produced: the actual result.</param>
/// <param name="DifferenceReport">The readable differences, empty when there are none.</param>
public sealed record DifferentialOutcome(ProcessResult Upstream, ProcessResult Snip, string DifferenceReport)
{
    /// <summary>Gets a value indicating whether exit code, standard output and standard error are all identical.</summary>
    public bool IsMatch => DifferenceReport.Length == 0;
}
