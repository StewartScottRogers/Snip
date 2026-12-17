---
id: BL-211
title: Port jq's JSON writer into Snip.Jq.Json
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-210]
touches: [Original/Jq/Snip.Jq.Json.UnitLibrary/Writing, Original/Jq/Snip.Jq.Json.UnitTests/Writing, Original/Jq/Snip.Jq.Json.UnitLibrary/CLAUDE.md]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-211 — Port jq's JSON writer into Snip.Jq.Json

## Goal

Snip.Jq.Json writes values as jq-1.8.2 does: pretty (indent 0-7, -1, --tab), -c, -a, -S, -r, -j, --raw-output0, --seq record separators and -C colour with JQ_COLORS.

## Context

Filed by BL-026. Numbers: a literal keeps its canonical text; a computed double prints with 17 significant digits as measured (1e+20, 1.7976931348623157e+308). Colours: default SGR codes measured in Jq.md (null 0;90, keys 1;34, punctuation 1;39); an invalid JQ_COLORS writes `Failed to set $JQ_COLORS` and keeps the defaults. Code in Writing, tests in Writing. jq is MIT (Documentation/Product/Upstreams/Jq.md, BL-026): its own C source and src/builtin.jq at tag jq-1.8.2 may be read and translated; its bundled dtoa, decNumber and NetBSD strptime code is not translated (Original/Jq/Snip.Jq.UnitLibrary/CLAUDE.md). The pinned jq-1.8.2 binary decides every byte and exit code (ADR-0002): measure before pinning, and pin Windows (CR LF unless -b) and Linux/macOS (LF) answers separately. BCL only. Library layout and references: ADR-0081.

## Acceptance criteria

- [x] Every output option above has a unit test pinning jq-1.8.2's measured bytes.
- [x] JQ_COLORS parsing, valid and invalid, is pinned by unit tests.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Jq.Json.UnitLibrary passes every gate.

## Notes

- Plan and outcome (ADR-0105): `Writing/` holds `JqValueDumper` (`jv_dump_term`, with its own stack: the recursive first version overflowed the test host's stack on a value 10,001 levels deep), `JqNumberText`, `JqStringText`, `JqColours` (palette and `JQ_COLORS`), `JqDumpOptions`, `JqOutputOptions`, `JqResultWriter` (main.c's output step) and `JqTextModeOutput`. The writer gives LF; `JqTextModeOutput` gives the Windows build's CR LF, so both platforms' answers are pinned by tests that run everywhere. The wiring (another task) applies it on Windows unless `-b`, writes `Failed to set $JQ_COLORS` when `JqColours.TryParse` fails, and reports `JqResultWriter.NulWithRawOutput0Message` with exit 5.
- Measured with jq-1.8.2 (Windows): `--indent 0` is still pretty with no indent; `--indent -1` is `--tab`; the last of `-c`/`--indent`/`--tab` wins (option parsing's job, not the writer's). Default colours null 0;90, false/true/numbers 0;39, strings 0;32, arrays/objects 1;39, keys 1;34; arrays' commas take the array colour, objects' colons and commas the object colour, the pretty space after a colon is outside the colour. `JQ_COLORS` fields have no length limit, may be empty (`\e[m`), past eight are ignored; any character but digits and `;` keeps every default. NaN is written `null` (in colour: null's sequence inside the number's); infinities as ±1.7976931348623157e+308. Doubles use the shortest digits, exponent form when the point is ≥4 places before the digits or >15 past them (1e+16, 1000000000000000, 12345000000000000000, 1.2345e+20, 1e-05, 0.0001). `-S` sorts by code point (U+FFFF before U+1F600). `-r -a` writes a string quoted and escaped with no colour and no `--seq` separator; `-a` without `-r` dumps normally (with RS under `--seq`); `--seq` puts RS only before dumped results, not raw strings. Past 10,000 levels jq writes `<skipped: too deep>` in the skipped value's colour.
- Added `Original/Jq/Snip.Jq.Json.UnitLibrary/CLAUDE.md` to touches: its layout said the writer was still to come; no task in Doing on origin/work/dark-factory names it.
- The whole fast run had one failure in Snip.Csvkit.Agate.UnitTests (unrelated; the project passed 626/626 alone): filed BL-245.
- Quality: Measure-CodeQuality.ps1 -Library Snip.Jq.Json.UnitLibrary: 100% line, 100% branch, 0 failing members, worst CRAP 10. Snip.Jq.Json.UnitTests: 331 passed.
- The tests are platform-neutral: no files, paths or processes; expected bytes are pinned as LF with the CR LF translation tested on its own.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 4c903259 941dd15f d32b0894.
- 2026-12-17: Doing -> Done. Snip.Jq.Json writes values as jq-1.8.2: pretty/indent/tab, -c, -a, -S, -r, -j, --raw-output0, --seq, -C with JQ_COLORS, and the Windows text-mode CR LF
