# Snip wiki

Cross-cutting explanations that belong to no single project, and the glossary. The wiki
lives in the repository, not in the GitHub Wiki, so it changes in the same pull request
as the code it describes.

| Page | What it covers |
| --- | --- |
| [Glossary](Glossary.md) | One term, one meaning, one name in code. |
| [Test diagnostics](Test-Diagnostics.md) | The START, END and SLOW: lines every test writes, and the ARRANGE, ACT, ASSERT, BYTES, DIFF and PHASE lines a test adds through `TestDiagnostics`. |
| [Differential testing](Differential-Testing.md) | Running a `snip` subcommand and its pinned upstream binary on the same fixture, and pointing the tests at those binaries with `Set-DifferentialEnvironment`. |
| [Adversarial testing](Adversarial-Testing.md) | The method and rules every per-project adversarial black-box test task follows: boundaries, malformed input, invalid partitions, state and concurrency. |
| [Running on Linux and macOS](Running-On-Linux-And-macOS.md) | Preparing a remote Linux or macOS machine with `Setup-UnixFactoryHost.sh`, logging in, starting a dark factory shift and watching it with `herdr --remote`. |
| [Debugging and Native AOT](Debugging-and-Native-AOT.md) | Loading symbols and Source Link for a Snip package, debugging a native AOT `snip` on each OS, the supported platforms and the AOT limitations (ADR-0122). |
