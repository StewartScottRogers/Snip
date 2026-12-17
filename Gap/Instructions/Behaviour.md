# Gap analyst method: behaviour

The `gap-behaviour` analyst follows `Gap/Instructions/Analyst-Rules.md` first and this
method second. It reads `<run>/measurements/<platform>/behaviour.json`, written by
`Gap/Tools/Measure-BehaviourGap.ps1`, whose header says how each case is run and compared.

## What the measurement holds

One item per case in `Gap/Cases/<upstream>.json`, keyed `behaviour:<upstream>:<case>`
(csvkit: `behaviour:csvkit:<tool>:<case>`). A case is one command line with its fixture
files, optional standard input and environment; it runs through the pinned upstream binary
and through `snip <command>` with the same arguments, each in a fresh folder holding the
fixture.

| State | Means |
| --- | --- |
| `match` | Exit code, standard output bytes and standard error text are equal. |
| `gap` | They differ. `expected` holds the reference's exit code and the start of its output, `actual` Snip's. |
| `unmeasured` (`no-reference`) | No reference binary of the pinned version was found (`SNIP_UPSTREAM_<NAME>` or `PATH`). |
| `excluded` | `Gap/Baselines/exclusions.json` or `platform-exclusions.json` excludes the case, with its reason. |

A case states no expected output: the pinned upstream is the oracle on every run. The case
file is the reproduction's source; its format is in `Gap/Cases/README.md`.

The reproduction for a group is the case through the whole tool, or the two command lines
by hand in a folder holding the case's files:

```powershell
powershell -NoProfile -File Gap\Tools\Measure-BehaviourGap.ps1 -Upstream fd -OutDirectory <temp>
```

## Method

1. **Not yet ported first.** When `snip <command>` answers through `NotYetPorted.Report`
   (exit 2, "not yet ported" on stderr) for every case of an upstream, all its gaps are one
   group, `behaviour:<upstream>:not-yet-ported`, and the analysis of that upstream ends.
2. **Compare the outputs.** For each remaining gap, find the first difference between
   `expected` and `actual`: the exit code, the first differing line of stdout, or stderr.
   Name the difference by kind: order of results, a missing or extra entry, formatting
   (colour, separators, quoting, number formatting), an error message, a crash.
3. **Group by cause.** Gaps whose first difference has the same kind and the same port code
   path are one group (`behaviour:fd:result-order`, `behaviour:jq:number-formatting`). Read
   the port's library to find the code path before writing the suggestion.
4. **Platform causes.** Path separators, line endings and hidden-file rules differ between
   platforms; when a gap is one of these, say so in the suggestion.

## Severity

| Gap | Severity |
| --- | --- |
| The exit code or stdout differs on the upstream's common path | Critical |
| stdout differs for an option or mode | High |
| Only stderr text differs | Medium |
| Anything else | Low |

A group takes the highest severity of its items.

## Example report block

```json
{
  "analyst": "gap-behaviour",
  "area": "behaviour",
  "run": "2026-12-16_1430",
  "groups": [
    {
      "key": "behaviour:jq:number-formatting",
      "title": "snip json prints large integers in exponent form where jq keeps them",
      "severity": "Critical",
      "introducedIn": null,
      "items": ["behaviour:jq:large-integer", "behaviour:jq:identity"],
      "evidence": "Case large-integer: jq . prints 100000000000000000000 (exit 0); snip json . prints 1E+20 (exit 0). Reproduce: powershell -NoProfile -File Gap\\Tools\\Measure-BehaviourGap.ps1 -Upstream jq -OutDirectory $env:TEMP\\gap",
      "suggestion": "Keep the literal of an integer number that does not fit a double exactly in Snip.Jq.UnitLibrary's number output, as jq's manual section 'Identity: .' describes.",
      "touches": ["Snip.Jq.UnitLibrary", "Snip.Jq.UnitTests"]
    }
  ],
  "notes": ""
}
```
