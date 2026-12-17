# Gap analyst method: features

The `gap-features` analyst follows `Gap/Instructions/Analyst-Rules.md` first and this method
second. It reads `<run>/measurements/<platform>/features.json`, written by
`Gap/Tools/Measure-FeatureGap.ps1`, whose header says how each feature is compared.

## What the measurement holds

Per-upstream feature coverage, from the listings `Gap/Tools/GapUpstreams.json` names
(`featureListings`):

| Upstream | Listing | Key |
| --- | --- | --- |
| jq | `jq -n -r 'builtins[]'` | `features:jq:builtins:<name/arity>` |
| Miller | `mlr help list-verbs`, `mlr help list-functions` | `features:Miller:verbs:<verb>`, `features:Miller:functions:<function>` |
| csvkit | each tool's `--help` | `features:csvkit:programs:<tool>` |
| bat | `bat --list-languages`, `bat --list-themes` | `features:bat:languages:<language>`, `features:bat:themes:<theme>` |
| ripgrep | `rg --type-list` | `features:ripgrep:types:<type>` |

The reference's listing is the inventory. A listing item is a `gap` when the same command
on `snip <command>` does not list the feature; a csvkit tool is a `gap` when
`snip csv <tool> --help` exits differently from `<tool> --help`. fd, fzf, duff, gdu and eza
have no listing: their features are their options, in the options area. With no reference
of the pinned version, a listing is one item, `unmeasured` with reason `no-reference`.

The reproduction for a group is the whole tool for one upstream:

```powershell
powershell -NoProfile -File Gap\Tools\Measure-FeatureGap.ps1 -Upstream jq -OutFile <temp>\features.json
```

## Grouping

Put every `gap` item in exactly one group:

1. **A listing not yet ported.** When `snip <command>` cannot print the listing at all,
   every item of it is one group, `features:<upstream>:<listing>-listing-missing`; the
   suggestion ports the listing command first.
2. **Features of one family.** Otherwise group by the family upstream's own documents use:
   jq's builtins by manual section (`features:jq:path-builtins`, `features:jq:sql-builtins`),
   Miller's verbs and functions by their help section, bat's languages by the syntax set
   that provides them, csvkit by tool (one tool is one group).
3. **The rest**, one group per remaining cause.

## Severity

| Gap | Severity |
| --- | --- |
| A whole csvkit tool, or a listing snip cannot print | High |
| A builtin, verb, function, language, theme or file type the reference lists and Snip does not | High |
| A feature Snip lists that the reference does not | Medium |
| Anything else | Low |

A group takes the highest severity of its items.

## Example report block

```json
{
  "analyst": "gap-features",
  "area": "features",
  "run": "2026-12-16_1430",
  "groups": [
    {
      "key": "features:jq:path-builtins",
      "title": "jq's path builtins are missing from snip json",
      "severity": "High",
      "introducedIn": null,
      "items": ["features:jq:builtins:paths/0", "features:jq:builtins:getpath/1", "features:jq:builtins:setpath/2"],
      "evidence": "jq -n -r 'builtins[]' lists paths/0, getpath/1 and setpath/2; snip json -n -r 'builtins[]' does not. Reproduce: powershell -NoProfile -File Gap\\Tools\\Measure-FeatureGap.ps1 -Upstream jq -OutFile $env:TEMP\\features.json",
      "suggestion": "Add paths, getpath and setpath to Snip.Jq.UnitLibrary's builtin table, as jq's manual section 'Builtin operators and functions' defines them, with a differential test per builtin.",
      "touches": ["Snip.Jq.UnitLibrary", "Snip.Jq.UnitTests"]
    }
  ],
  "notes": ""
}
```
