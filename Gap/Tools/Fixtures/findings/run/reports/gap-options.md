Analysis of the options area. An earlier draft block, superseded:

```json
{ "analyst": "gap-options", "area": "options", "run": "draft", "groups": [], "notes": "draft" }
```

Final report block:

```json
{
  "analyst": "gap-options",
  "area": "options",
  "run": "2026-10-09_1430",
  "groups": [
    {
      "title": "Hidden-file options are missing",
      "severity": "High",
      "introducedIn": "v10.0.0",
      "items": ["options:fd:--hidden", "options:fd:--no-hidden"],
      "evidence": "fd --hidden exits 0 on the reference and snip find --hidden exits 2.",
      "suggestion": "Parse --hidden and --no-hidden in Snip.Fd.Options and pass them to Snip.Walk.",
      "touches": ["Snip.Fd.Options.UnitLibrary", "Snip.Fd.Options.UnitTests"]
    },
    {
      "title": "Max-depth option is missing",
      "severity": "High",
      "introducedIn": null,
      "items": ["options:fd:--max-depth", "options:fd:--min-depth"],
      "evidence": "snip find --max-depth 1 exits 2.",
      "suggestion": "Parse --max-depth in Snip.Fd.Options.",
      "touches": ["Snip.Fd.Options.UnitLibrary"]
    }
  ],
  "notes": ""
}
```
