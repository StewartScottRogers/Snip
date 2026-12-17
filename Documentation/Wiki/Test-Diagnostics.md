# Test diagnostics

Every test writes labelled lines to its `TestContext` output, so an AI reading the
log of a failed or slow test can debug it, or see where its time went, without running
it again.

The code is one root file, `TestDiagnostics.cs`, which `Directory.Build.props` links into
every test project beside `MSTestSettings.cs`. See the lines with
`dotnet test <project> --logger "console;verbosity=detailed"`, or in CI with
`gh run view <id> --log-failed`.

## Lines every test writes

MSTest's global test hooks (`TestDiagnosticsHooks`) write these with no change to the test:

| Line | Example |
| --- | --- |
| `START` | `START Snip.Fd.Filters.ExtensionFilterTests.Matches_ExtensionGiven_IsCaseInsensitive (Matches_ExtensionGiven_IsCaseInsensitive ("JSON",true))` - the display name in brackets only when it differs from the method name (data rows). |
| `END` | `END Snip.Fd.Filters.ExtensionFilterTests.Matches_ExtensionGiven_IsCaseInsensitive: Passed in 11 ms (arrange 0, act 0, assert 0)` - the outcome, whole milliseconds, and how many ARRANGE, ACT and ASSERT or DIFF lines the test wrote. |
| `SLOW:` | `SLOW: Snip.Fd.SampleTests.Sample took 3001 ms (budget 3000 ms)` - after `END`, only when the test took more than `TestDiagnostics.SlowTestBudgetMilliseconds` (3000 ms, Stewart's budget). |

## Lines a test writes itself

Get the test's diagnostics from its `TestContext`, then label what matters:

```csharp
using Snip.Testing;

public TestContext TestContext { get; set; } = null!;

[TestMethod]
public async Task Run_ExtensionJson_ListsJsonFiles()
{
    var diagnostics = TestDiagnostics.For(TestContext);
    diagnostics.Arrange("command line", "snip find -e json");

    int exitCode;
    using (diagnostics.Phase("walk"))
    {
        exitCode = await RunAsync("find", "-e", "json");
    }

    diagnostics.Act("exit code", exitCode);
    diagnostics.Bytes("stdout", stdout);
    diagnostics.Diff("stdout", expected, stdout);
    diagnostics.Assert("exit code", 0, exitCode);
    Assert.AreEqual(0, exitCode);
}
```

| Method | Line | Example |
| --- | --- | --- |
| `Arrange(label, value)` | `ARRANGE <label>: <value>` - an input that matters. | `ARRANGE command line: snip find -e json` |
| `Act(label, value)` | `ACT <label>: <value>` - a result. | `ACT exit code: 0` |
| `Assert(label, expected, actual)` | `ASSERT <label>: expected <e>, actual <a>` | `ASSERT exit code: expected 0, actual 0` |
| `Bytes(label, bytes)` | `BYTES <label> (<n> bytes): <hex> \| <text>` - non-printable bytes as `.`; past 256 bytes (`ByteDisplayCap`) ` ... (<m> more bytes)`. | `BYTES stdout (7 bytes): 61 2e 6a 73 0d 0a ff \| a.js...` |
| `Diff(label, expected, actual)` (bytes) | The first difference, the lengths, or equal. | `DIFF stdout: first difference at byte 2: expected 0x63 'c', actual 0x0a '.'`<br>`DIFF stdout: lengths differ, expected 3 bytes, actual 2 bytes, equal for the first 2`<br>`DIFF stdout: equal (3 bytes)` |
| `Diff(label, expected, actual)` (strings) | The same by character. | `DIFF stderr: first difference at character 1: expected 0x62 'b', actual 0x09 '.'` |
| `Phase(name)` | `PHASE <name>: <n> ms`, when the returned scope is disposed. | `PHASE walk: 42 ms` |

`ARRANGE`, `ACT`, and `ASSERT` and `DIFF` lines are counted on the `END` line, so a log
shows whether a test wrote its diagnostics. `BYTES` and `PHASE` lines are not counted.

## Rules

- Per-test state lives in the test's own `TestContext.Properties`; tests run in parallel
  at method level, so nothing static is mutable.
- Never wait for real time to test timing: the helper takes a `TimeProvider`, so a test of
  it passes a hand-written fake clock rather than sleeping.
