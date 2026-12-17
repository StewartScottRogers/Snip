# Gap analyst method: environment

The `gap-environment` analyst follows `Gap/Instructions/Analyst-Rules.md` first and this
method second. It reads `<run>/measurements/<platform>/environment.json`, written by
`Gap/Tools/Measure-BehaviourGap.ps1`, whose header says how each variable is compared.

## What the measurement holds

One item per environment variable the pinned release's documents name,
`environment:<upstream>:<NAME>`, found with the documents and pattern
`Gap/Tools/GapUpstreams.json` gives (`environmentDocuments`, `environmentPattern`): for
example `LS_COLORS` and `NO_COLOR` for fd, `RIPGREP_CONFIG_PATH` for ripgrep,
`FZF_DEFAULT_OPTS` for fzf, `BAT_THEME` for bat, `JQ_COLORS` for jq and `MLRRC` for Miller.

| State | Means |
| --- | --- |
| `match` | Every case in `Gap/Cases/<upstream>.json` that sets the variable is a behaviour match. |
| `gap` | At least one such case differs; `actual` names it. |
| `unmeasured` (`no-case`) | No case sets the variable yet. Not a gap: say in `notes` which case would measure it. |

Every run starts from an empty home folder (`HOME`, `USERPROFILE`, `APPDATA`,
`XDG_CONFIG_HOME` point at a fresh temporary folder), so a configuration file a variable
names is the case's own.

The reproduction for a group is the case through the whole tool:

```powershell
powershell -NoProfile -File Gap\Tools\Measure-BehaviourGap.ps1 -Upstream fd -OutDirectory <temp>
```

## Grouping

Put every `gap` item in exactly one group, per upstream:

1. **Colour variables** (`NO_COLOR`, `LS_COLORS`, `JQ_COLORS`, `BAT_THEME`, ...): one group
   per upstream, `environment:<upstream>:colour-variables`, when they share the port's
   colour handling.
2. **Configuration variables** (`RIPGREP_CONFIG_PATH`, `MLRRC`, `FZF_DEFAULT_OPTS`,
   `BAT_CONFIG_PATH`): one group per variable, since each has its own file or syntax.
3. **The rest**, one group per remaining cause.

## Severity

| Gap | Severity |
| --- | --- |
| A variable that changes the default output bytes (a default-options or config variable) | High |
| A colour or paging variable that differs | Medium |
| Anything else | Low |

A group takes the highest severity of its items.

## Example report block

```json
{
  "analyst": "gap-environment",
  "area": "environment",
  "run": "2026-12-16_1430",
  "groups": [
    {
      "key": "environment:ripgrep:ripgrep-config-path",
      "title": "snip search ignores RIPGREP_CONFIG_PATH",
      "severity": "High",
      "introducedIn": null,
      "items": ["environment:ripgrep:RIPGREP_CONFIG_PATH"],
      "evidence": "Case config-file: rg prints matches with line numbers from the config's --line-number; snip search prints none. Reproduce: powershell -NoProfile -File Gap\\Tools\\Measure-BehaviourGap.ps1 -Upstream ripgrep -OutDirectory $env:TEMP\\gap",
      "suggestion": "Read RIPGREP_CONFIG_PATH in Snip.Ripgrep.UnitLibrary and prepend its arguments, one per line, as ripgrep's GUIDE.md 'Configuration file' section says.",
      "touches": ["Snip.Ripgrep.UnitLibrary", "Snip.Ripgrep.UnitTests"]
    }
  ],
  "notes": ""
}
```
