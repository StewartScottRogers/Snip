# Snip.Conformance.UnitLibrary

The differential harness: runs a Snip command and the pinned upstream binary (UpstreamVersions.json) on the same fixture and compares exit code, standard output and standard error byte for byte, and on request the files each program leaves.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Writing a differential test

In a `Snip.<Area>.IntegrationTests` project that also references `Snip.Console`, which puts the `snip`
executable in `AppContext.BaseDirectory`:

1. `UpstreamEnvironment.Find("fd", Environment.GetEnvironmentVariable)` gives the pinned binary, or null: end
   the test Inconclusive. For csvkit it gives the folder holding its tools.
2. Describe the tree with `FixtureTreeBuilder` (`AddFile`, `AddFileOfSize`, `AddDirectory`). Every entry has a
   fixed timestamp unless given one.
3. `new DifferentialHarness(new ChildProcessRunner(), upstream, snip).RunAsync(...)` with a `DifferentialCase`,
   such as `new(["find"], ["-e", "json"])`, and a path that does not exist yet.
   Set `ComparesWrittenFiles` on the case when the programs write files: it also compares the tree each leaves.
4. Assert `outcome.IsMatch` with `outcome.DifferenceReport` as the message.

## Rules

- Output stays bytes; only `ProcessResultComparer` turns it into text, escaped, for the report.
- `ChildProcessRunner` is excluded from coverage (ADR-0008): put no logic there that a fast test could reach.
- The harness reports every difference. It does not read `KnownDifferences.txt` and does not sort output: an
  upstream that prints in parallel needs its own ordering or single-thread option in the case.
- An upstream that sometimes fails by a fault of its own, such as mlr's deadlock with two `head`s, gets `UpstreamGaveNoAnswer` on that
  case only, with a test as narrow as the measured fault. Only the upstream runs again, at most `UpstreamRunLimit` runs in all; when it
  never answers, the outcome is a difference. Write each repeat to the test's output (`MillerComparer.AssertMatchesRepeatingMlrDeadlocksAsync`).

## Comparing a terminal UI

`Conformance/Harness/Snip.Conformance.PseudoTerminal.IntegrationTests` runs a program in a pseudo-terminal and keeps its screen as
cells: `PtyDriver` with a `PtyScript` on Linux (ADR-0161; `FzfFinderComparer` uses it), `ConPtySession` on Windows (ADR-0310;
`GduScreens` uses it, and `PtyDriver.StartAsync` on Linux, ADR-0561). Wait for a screen, never a fixed time, and compare screens, never raw terminal bytes.
Its types are public, not `InternalsVisibleTo`: that would clash with the files `Directory.Build.props` links into every test project.
