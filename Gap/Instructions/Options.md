# Gap analyst method: options

The `gap-options` analyst follows `Gap/Instructions/Analyst-Rules.md` first and this method
second. It reads `<run>/measurements/<platform>/options.json`, written by
`Gap/Tools/Measure-OptionGap.ps1`, whose header says how each option is probed.

## What the measurement holds

One item per option the pinned release documents, per upstream (ADR-0002: every subcommand
takes its upstream's own options), keyed as `Gap-Format.md` section 3 says:

| Key | Probe | A gap means |
| --- | --- | --- |
| `options:<upstream>:<option>` | `<program> <option>` and `snip <command> <option>`, empty stdin, in an empty folder | The exit code or the standard error differs. |
| `options:csvkit:<tool>:<option>` | `<tool> <option>` and `snip csv <tool> <option>` | The same, for one csvkit tool. |

The inventory comes from the documents `Gap/Tools/GapUpstreams.json` names for the upstream
(fd's `doc/fd.1`, ripgrep's `crates/core/flags/defs.rs`, jq's `docs/content/manual/manual.yml`,
csvkit's `docs/scripts/<tool>.rst`, ...). Each item's `expected` and `actual` hold the exit
code and standard error of the reference and of Snip; its `evidence` holds both command
lines. When the measurement's `referenceFallback` is `docs`, the upstreams it lists had no
reference binary of the pinned version: their items are gaps only where Snip says the option
is unknown or the command is not yet ported.

The reproduction for a group is the probe, or the whole tool for one upstream:

```powershell
powershell -NoProfile -File Gap\Tools\Invoke-GapProbe.ps1 -Upstream fd -- --hidden
powershell -NoProfile -File Gap\Tools\Measure-OptionGap.ps1 -Upstream fd -OutFile <temp>\options.json
```

## Grouping

Work in this order, and put every `gap` item in exactly one group:

1. **A port not yet started.** When every item of an upstream is a gap because
   `snip <command>` answers through `NotYetPorted.Report` (exit 2), put them all in one group,
   `options:<upstream>:not-yet-ported`. The suggestion is to port the command's argument
   parsing first, from `Original/<Upstream>/`.
2. **Unknown options, by parsing component.** Options Snip refuses as unknown are grouped by
   the Snip library that would parse them, so one task can close them all: one group per
   option family the upstream's own documents use (fd's filter options, ripgrep's output
   options, Miller's I/O format flags), keyed `options:<upstream>:unknown-<family>-options`.
   A family with more than about twenty options is split, so the task stays one `/task-run`.
3. **One message, many options.** Options that fail the same way (every missing-argument
   message differs, every short alias is refused) are one group keyed by the message or rule
   (`options:fd:missing-argument-message`), not one per option.
4. **The rest**, one group per remaining cause.

Read `Snip.<Upstream>.UnitLibrary` (the `ISnipCommand` and its argument parser) to find where
each cause lives before writing its suggestion.

## Severity

| Gap | Severity |
| --- | --- |
| A different exit code or output for an option on the upstream's common path (the options its README shows first) | Critical |
| An option Snip does not know at all | High |
| A missing-argument message, alias or message text that differs | Medium |
| Anything else | Low |

A group takes the highest severity of its items.

## Suggestions

Name where `Snip.<Upstream>.UnitLibrary` parses the option and the part library that carries
out its effect, with the upstream document section that defines it. Every options suggestion
ends with: "Keep `--ai-help` right for the options this changes (CLAUDE.md)." `touches`
names the port's library and its `.UnitTests` project, plus each part library the effect
needs.

## Example report block

```json
{
  "analyst": "gap-options",
  "area": "options",
  "run": "2026-12-16_1430",
  "groups": [
    {
      "key": "options:fd:hidden-file-options",
      "title": "fd's --hidden and --no-hidden are unknown to snip find",
      "severity": "High",
      "introducedIn": null,
      "items": ["options:fd:--hidden", "options:fd:--no-hidden"],
      "evidence": "fd --hidden: exit 0, no stderr; snip find --hidden: exit 2, 'unexpected argument --hidden'. Reproduce: powershell -NoProfile -File Gap\\Tools\\Measure-OptionGap.ps1 -Upstream fd -OutFile $env:TEMP\\options.json",
      "suggestion": "Parse --hidden and --no-hidden in Snip.Fd.UnitLibrary's argument parser (doc/fd.1, OPTIONS) and pass them to Snip.Walk.UnitLibrary's hidden-file rule. Keep --ai-help right for the options this changes (CLAUDE.md).",
      "touches": ["Snip.Fd.UnitLibrary", "Snip.Fd.UnitTests"]
    }
  ],
  "notes": ""
}
```
