namespace Snip.Conformance;

/// <summary>Runs one command line through the pinned upstream and through Snip on the same fixture and compares the results.</summary>
/// <param name="runner">Runs both programs.</param>
/// <param name="upstreamExecutablePath">The pinned upstream binary, normally from <see cref="UpstreamEnvironment.Find" />.</param>
/// <param name="snipExecutablePath">The <c>snip</c> executable.</param>
public sealed class DifferentialHarness(IProcessRunner runner, string upstreamExecutablePath, string snipExecutablePath)
{
    /// <summary>
    /// Writes the fixture, runs the upstream in its root and deletes it; then does the same for Snip at the
    /// same path. Each program starts from an identical tree, whatever the other changed in its own.
    /// When the case asks for it, the tree each program leaves is read before it is deleted, and compared too.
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
        (ProcessResult upstream, WrittenFiles upstreamFiles) = await RunOnFreshFixtureAsync(upstreamExecutablePath, differentialCase.Arguments).ConfigureAwait(false);
        (ProcessResult snip, WrittenFiles snipFiles) = await RunOnFreshFixtureAsync(snipExecutablePath, [.. differentialCase.Subcommand, .. differentialCase.Arguments]).ConfigureAwait(false);
        return new DifferentialOutcome(
            upstream,
            snip,
            ProcessResultComparer.DescribeDifferences(upstream, snip) + WrittenFiles.DescribeDifferences(upstreamFiles, snipFiles));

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
