---
id: BL-902
title: Describe in snip --ai-help only options that the commands take
priority: High
assignee: Claude
pipeline: direct
depends-on: []
touches: [Original/Fd/Snip.Fd.UnitLibrary/FdAiHelp.cs, CommandLine/Cli/Snip.Cli.UnitLibrary, CommandLine/Cli/Snip.Cli.UnitTests, CommandLine/Output/Snip.Output.UnitLibrary, CommandLine/Output/Snip.Output.UnitTests, Hosts/Snip/Snip.Console.UnitTests/AiHelpPromises, Original/Bat/Snip.Bat.UnitLibrary/BatAiHelp.cs, Original/Fzf/Snip.Fzf.UnitLibrary/FzfAiHelp.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduAiHelp.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerAiHelp.cs, Original/Ripgrep/Snip.Ripgrep.UnitLibrary/RipgrepAiHelp.cs, Documentation/Product/Technical-Requirements.md, Documentation/Wiki/Debugging-and-Native-AOT.md, Documentation/Planning/Decisions/ADR-0021-snip-output-shared-writers-colour-and-path-display.md, Documentation/Planning/Decisions/ADR-0023-snip-ai-help-categories-from-each-command.md, Documentation/Planning/Decisions/README.md, DOWNLOAD.md, llms.txt]
requirement: none
created: 2026-12-24
completed: 2026-12-24
---
# BL-902 — Describe in snip --ai-help only options that the commands take

## Goal

`snip --ai-help` describes only options that a command takes, so an agent that follows it gets no usage error.

## Context

Reported by Snippy for 0.1.0-preview.2 and seen again at 7997badd. `snip --ai-help output` says that `--output json` writes one JSON value per line. No command takes `--output`: `snip find`, `snip list` and `snip duplicates` refuse it with exit 2, and `snip --output json` is an unknown command. `CLAUDE.md` says that nothing is described as working before it does, and that Snip's own options are only `--help`, `--version` and `--ai-help` (ADR-0002: each subcommand takes its upstream's own options). `OutputFormatOption` and `JsonLineWriter` in `Snip.Output` (ADR-0021) were written for it.

Decided by Claude under Stewart's delegation: the help changes, not the commands. The `output` category names instead what each command really offers for a program that reads it: `snip search --json`, `snip disk -o-`, `snip csv csvjson`, `snip json`, `snip data --ojson`, NUL ends such as `find -0`, and that the others have text only. Check each by running it.

## Acceptance criteria

- [x] No help text, README, requirement or project document says that a command takes `--output text|json`; ADR-0021 and ADR-0023 say what was decided.
- [x] A test runs every example and option that `snip --ai-help` and each of its categories names and fails on one that is refused or not yet ported.
- [x] Code that only this option used is removed, or Notes say who uses it.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for the changed libraries.

## Notes

- Decision and the form of the help texts: ADR-0386. The test is `AiHelpPromisesTests` in `Snip.Console.UnitTests`.
- `touches` widened: the test lives where all ten commands are composed; five commands' texts named something not taken as written, or
  not in a form the test can read; DOWNLOAD.md, llms.txt and the wiki said what no longer held.
- Wrong in the texts and mended: `snip view` `-name`, `-N:` and `--terminal-width +N`; `snip search` `-exclude`, `-files` and the like, which are
  endings and not options; `snip fuzzy` `--walker*` and `--tiebreak index,...`; `snip data` `--X2Y`; `snip disk` `--mouse` and
  `--collapse-path`, said to be refused, which only the terminal UI does. Nothing wrong was found in a file another task holds.
- After the rebase over BL-722, which no longer holds it, one sentence of the `snip find` text took the form for what is refused.
- Only their own tests used `OutputFormat`, `OutputFormatOption` and `JsonLineWriter`: removed. Miller's types of a like name are its own.
- Proved by breaking two texts, not committed: `--total-sizes` in `snip list` and `snip disk --output json` in `output` each failed it.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: fc5dbc01 918b1357 b191e7a3 8374a2f7.
- 2026-12-24: Doing -> Done. snip --ai-help names only what the commands take, and a fast test runs every command line and option it names
