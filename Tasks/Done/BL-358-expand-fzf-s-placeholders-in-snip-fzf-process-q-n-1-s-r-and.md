---
id: BL-358
title: Expand fzf's placeholders in Snip.Fzf.Process: {}, {+}, {q}, {n}, {1}, {s}, {r} and the flags
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-357]
touches: [Original/Fzf/Snip.Fzf.Process.UnitLibrary/Templates, Original/Fzf/Snip.Fzf.Process.UnitTests/Templates]
requirement: none
created: 2026-12-18
completed: 2026-12-18
---
# BL-358 — Expand fzf's placeholders in Snip.Fzf.Process: {}, {+}, {q}, {n}, {1}, {s}, {r} and the flags

## Goal

`FzfPlaceholderExpander` replaces fzf's placeholders in a command or action argument from a state, exactly as fzf does, and quotes each inserted value for the chosen shell.

## Context

Part of the interactive finder plan (ADR-0161, Documentation/Product/Upstreams/Fzf.md "Interactive finder"). fzf is MIT (ADR-0003), so its Go source at v0.76.0 may be translated; the pinned fzf 0.76.0 decides behaviour (ADR-0002). Translate `replacePlaceholder` and its flag parsing in `src/terminal.go`, and the `--help`'s "PREVIEW WINDOW"/"EXECUTE" text of fzf 0.76.0 (`fzf --man` section on placeholders). Cover: `{}` the current item, `{+}` the marked items (or the current), `{q}` the query, `{n}` the zero-based index, `{1}` `{-1}` `{2..4}` `{..2}` field expressions through `--delimiter`, `{s1}` (raw fields), `{+f}` (marked items written to a temp file whose path is substituted, file deleted after: put the file creation behind a seam), `{r}` raw (no quoting), `{fzf:query}`-style names (list the ones in the 0.76.0 man page), `\\{}` escapes, `{}` with `--ansi` (stripped text), and the zero-item case. Expansion takes an `IFzfPlaceholderState` (current item, marks, query, index, etc.) defined in this library, implemented by the Finder later. Verify against the pinned fzf by running `--preview 'echo {...}'` cases on a pseudo-terminal where the man page is silent (ADR-0161) and record them in the tests as comments.

## Acceptance criteria

- [x] Tests in `Snip.Fzf.Process.UnitTests/Templates` pin each placeholder form above, quoting for Unix and Windows shells, escapes, field ranges and an unknown placeholder (as fzf leaves or rejects it, measured).
- [x] The temp-file form for `{+f}` is tested through the seam, including deletion.
- [x] `dotnet build Snip.Fzf.Process.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Process.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Process.UnitLibrary` passes every gate.

## Notes

BCL survey: `System.Diagnostics.Process` / `ProcessStartInfo` (the only way to run a child; it sits behind `IFzfProcessRunner` so units use a scripted runner), `System.Text.Encoding`, `Environment.GetEnvironmentVariable` behind an injected reader. Choosing the shell and the quoting is fzf's own behaviour, hand-built; starting the real process is platform code kept behind the seam and excluded from coverage with a justification, as `ChildProcessRunner` does in the conformance harness.

Measured 2026-12-18 with fzf 0.76.0, `--multi --bind 'load:pos(N)+become(echo TEMPLATE)+abort'` over a four-line fixture: the Linux binary in WSL under `script` with a logging `$SHELL`, and the Windows `fzf.exe` with logging `SHELL` programs (unrecognised name, `cmdx.exe`, `pwshx.exe`); 58 templates at four cursor positions plus marks, `--ansi`, `--print0`, `-d :`, `-d '[:;]+'`, no-match and file-content cases. POSIX expansions matched byte for byte between the platforms. Findings: an invalid or unknown placeholder stays as written but loses its flags (`{+.}` gives `{.}`, `{q:s0}` gives `{q:0}`); `{x}`, `{nn}`, `{rn}`, `{qq}` are not placeholders; `\{}` gives `{}` and `\\{}` gives `\{}`; `{fn}` is `{nf}`; each `f` placeholder writes its own file, inserted unquoted (even a Windows path with spaces), values joined by the print separator plus a trailing one; `{n}` with no match is the literal `''` on every shell, cmd included; with no match and only item placeholders `become` does not run; `{fzf:action}` is unquoted. `{+f}`'s file is deleted after `execute` (measured). The `--man` page names no `{fzf:...}` placeholders; the source's pattern has `query`, `action` and `prompt`, all covered. The library's `CLAUDE.md` (outside touches) already points `Templates/` at BL-358; adding a line describing `FzfPlaceholderExpander` there is left for whichever task next touches it. The tokenizer is a local translation (`FzfFieldText`) because `Snip.Fzf.Query`'s is internal and referencing it would change the csproj outside touches.

## Log

- 2026-12-18: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 70215e79 0b255f17 a8ff950a.
- 2026-12-18: Doing -> Done. FzfPlaceholderExpander expands every fzf 0.76.0 placeholder form and flag, pinned from the binary on Windows and Linux; every gate green
