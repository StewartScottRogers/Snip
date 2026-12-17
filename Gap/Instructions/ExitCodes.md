# Gap analyst method: exit codes

The `gap-exitcodes` analyst follows `Gap/Instructions/Analyst-Rules.md` first and this
method second. It reads `<run>/measurements/<platform>/exitcodes.json`, written by
`Gap/Tools/Measure-BehaviourGap.ps1`, whose header says how each code is compared.

## What the measurement holds

One item per exit status of each upstream, `exitcodes:<upstream>:<code>`: every status
`Gap/Tools/GapUpstreams.json` lists for it (`exitCodes`, from its documents), plus any
other status a case in `Gap/Cases/<upstream>.json` made the reference exit with.

| State | Means |
| --- | --- |
| `match` | Every case that made the reference exit with the code made snip exit with it too. |
| `gap` | At least one such case made snip exit with another code; `actual` names it and the case. |
| `unmeasured` (`no-case`) | No case reaches the code yet. Not a gap: say in `notes` which case would reach it. |

The reproduction for a group is the case through the whole tool:

```powershell
powershell -NoProfile -File Gap\Tools\Measure-BehaviourGap.ps1 -Upstream fd -OutDirectory <temp>
```

## Grouping

Put every `gap` item in exactly one group, per upstream:

1. **Not yet ported.** When snip exits 2 through `NotYetPorted.Report` for every case, all
   the upstream's exit-code gaps are one group, `exitcodes:<upstream>:not-yet-ported`.
2. **Error paths.** Codes the reference gives on an error (a bad pattern, a missing file, a
   parse error) that snip maps to another code are one group per error kind
   (`exitcodes:ripgrep:regex-error-code`). The suggestion names where the port maps the
   error to its exit code.
3. **The rest**, one group per remaining cause.

## Severity

| Gap | Severity |
| --- | --- |
| The success or "nothing found" code differs (fd and ripgrep's 0 and 1, jq's `-e` codes) | Critical |
| An error code differs | High |
| Anything else | Medium |

A group takes the highest severity of its items.

## Example report block

```json
{
  "analyst": "gap-exitcodes",
  "area": "exitcodes",
  "run": "2026-12-16_1430",
  "groups": [
    {
      "key": "exitcodes:fd:bad-pattern-code",
      "title": "snip find exits 2 on a bad regex where fd exits 1",
      "severity": "High",
      "introducedIn": null,
      "items": ["exitcodes:fd:1"],
      "evidence": "Case bad-regex: fd '[' exits 1; snip find '[' exits 2. Reproduce: powershell -NoProfile -File Gap\\Tools\\Measure-BehaviourGap.ps1 -Upstream fd -OutDirectory $env:TEMP\\gap",
      "suggestion": "Map a pattern that does not compile to exit 1 in Snip.Fd.UnitLibrary, with fd's error text, as doc/fd.1's EXIT STATUS section says.",
      "touches": ["Snip.Fd.UnitLibrary", "Snip.Fd.UnitTests"]
    }
  ],
  "notes": ""
}
```
