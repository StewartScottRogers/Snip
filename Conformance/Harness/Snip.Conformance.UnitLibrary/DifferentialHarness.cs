using System.Globalization;

namespace Snip.Conformance;

/// <summary>Runs one command line through the pinned upstream and through Snip on the same fixture and compares the results.</summary>
/// <param name="runner">Runs both programs.</param>
/// <param name="upstreamExecutablePath">The pinned upstream binary, normally from <see cref="UpstreamEnvironment.Find" />.</param>
/// <param name="snipExecutablePath">The <c>snip</c> executable.</param>
public sealed class DifferentialHarness(IProcessRunner runner, string upstreamExecutablePath, string snipExecutablePath)
{
    /// <summary>The most times the upstream runs for a case that sets <see cref="DifferentialCase.UpstreamGaveNoAnswer" />.</summary>
    public const int UpstreamRunLimit = 5;

    /// <summary>
    /// Writes the fixture, runs the upstream in its root and deletes it; then does the same for Snip at the
    /// same path. Each program starts from an identical tree, whatever the other changed in its own.
    /// When the case asks for it, the tree each program leaves is read before it is deleted, and compared too.
    /// When the case can tell that the upstream gave no answer, the upstream runs again, each time on a fresh fixture. If it
    /// never answers, the outcome is a difference that says so, whatever Snip gave.
    /// </summary>
    /// <param name="differentialCase">The command line to compare.</param>
    /// <param name="fixture">The tree both programs run in.</param>
    /// <param name="fixtureRootPath">Where the tree is written; nothing may exist there yet.</param>
    /// <param name="cancellation">Stops the running program.</param>
    /// <returns>Both results and their differences.</returns>
    public async Task<DifferentialOutcome> RunAsync(
        DifferentialCase differentialCase, FixtureTreeBuilder fixture, string fixtureRootPath, CancellationToken cancellation)
    {
        ArgumentNullException.ThrowIfNull(differentialCase);
        ArgumentNullException.ThrowIfNull(fixture);
        (ProcessResult upstream, WrittenFiles upstreamFiles, string noAnswer) = await RunUpstreamUntilItAnswersAsync().ConfigureAwait(false);
        (ProcessResult snip, WrittenFiles snipFiles) = await RunOnFreshFixtureAsync(snipExecutablePath, [.. differentialCase.Subcommand, .. differentialCase.Arguments]).ConfigureAwait(false);
        return new DifferentialOutcome(
            upstream,
            snip,
            noAnswer + ProcessResultComparer.DescribeDifferences(upstream, snip) + WrittenFiles.DescribeDifferences(upstreamFiles, snipFiles));

        async Task<(ProcessResult Result, WrittenFiles Files, string NoAnswer)> RunUpstreamUntilItAnswersAsync()
        {
            for (int run = 1; ; run++)
            {
                (ProcessResult result, WrittenFiles files) = await RunOnFreshFixtureAsync(upstreamExecutablePath, differentialCase.Arguments).ConfigureAwait(false);
                if (differentialCase.UpstreamGaveNoAnswer?.Invoke(result) is not true)
                {
                    return (result, files, string.Empty);
                }

                if (run == UpstreamRunLimit)
                {
                    return (result, files, string.Create(CultureInfo.InvariantCulture, $"the upstream gave no answer in {run} runs; its last run is shown\n"));
                }
            }
        }

        async Task<(ProcessResult Result, WrittenFiles Files)> RunOnFreshFixtureAsync(string executablePath, IReadOnlyList<string> arguments)
        {
            using FixtureTree tree = fixture.WriteTo(fixtureRootPath);
            ProcessCommand command = new(executablePath, arguments, tree.RootPath)
            {
                StandardInput = differentialCase.StandardInput,
                Environment = differentialCase.Environment,
            };
            ProcessResult result = await runner.RunAsync(command, cancellation).ConfigureAwait(false);
            return (result, differentialCase.ComparesWrittenFiles ? WrittenFiles.ReadFrom(tree.RootPath) : WrittenFiles.None);
        }
    }
}
