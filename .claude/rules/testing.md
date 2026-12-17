---
paths:
  - "**/*.UnitTests/**"
  - "**/*.IntegrationTests/**"
---
# Testing rules

- Framework: MSTest, the test framework in the .NET SDK. Assertions: the built-in
  `Assert`. No third-party test, mocking, or assertion library — write a hand-rolled
  fake instead (see the root `CLAUDE.md`).
- `[TestClass]` on the class, `[TestMethod]` on each test. MSTest discovers by
  attribute, so a test method without one silently never runs.
- The MSTest analyzers are on and warnings are errors: take the fix the analyzer names
  (`Assert.IsEmpty` over `Assert.AreEqual(0, ...)`, and so on) rather than suppressing
  it. MSTest 4 removed `Assert.ThrowsException<T>`; it is `Assert.ThrowsExactly<T>` and
  `Assert.ThrowsExactlyAsync<T>` now, and they demand that exact type — a
  `TaskCanceledException` escaping where the test expects `OperationCanceledException`
  is a failure, so cancel with `CancellationToken.ThrowIfCancellationRequested()`. Assembly-level settings live in `MSTestSettings.cs` at the repository root, which
  every test project links; tests run method-level parallel, so share no state between
  them.
- Test project name: the production project with `.UnitTests` in place of
  `.UnitLibrary` (e.g. `Snip.Fd.Filters.UnitLibrary` -> `Snip.Fd.Filters.UnitTests`), in
  its own directory beside the library in the same folder (`Original/Fd/`). Never under a
  `tests/` folder.
- One test class per production class: `<ClassName>Tests`.
- Test method names: `MethodName_Condition_ExpectedResult`.
- Arrange / Act / Assert sections separated by a blank line.
- A test that touches something real outside the process (the disk beyond a temporary
  directory it creates and deletes, a child process such as a pinned upstream binary, the
  OS) gets `[TestCategory("Integration")]` and lives only in a `Snip.<Area>.IntegrationTests`
  project; the fast run excludes it with `--filter "TestCategory!=Integration"`.
- Unit tests of a port must not need `Integration`: drive it through hand-written fakes of
  its seams (file system, `TimeProvider`, the invocation's reader and writers). Needing the
  real disk or process means the seam is in the wrong place.
- Differential tests run Snip and the pinned upstream binary (`UpstreamVersions.json`) on
  the same fixture through `Conformance/Harness` and compare exit code, stdout and stderr
  byte for byte. Expected bytes are measured from the binary, never written from memory.
- No `Thread.Sleep`; use fakes for time (`TimeProvider`).
- A bug fix starts with a failing test that reproduces it.
