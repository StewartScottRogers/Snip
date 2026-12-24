---
id: BL-824
title: Print snip view's help and diagnostic report when a config file is bad, as bat does
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Bat/Snip.Bat.Options.UnitLibrary, Original/Bat/Snip.Bat.Options.UnitTests]
requirement: none
created: 2026-12-23
completed:
---
# BL-824 — Print snip view's help and diagnostic report when a config file is bad, as bat does

## Goal

snip view -h and --help print the help, and --diagnostic its report, also when a config file or BAT_OPTS holds a bad option or an open quote, as bat 0.27.0 does.

## Context

Found by BL-647. bat's `App::matches` (src/bin/bat/app.rs at a1a7917) skips BAT_OPTS and the config files, but not the BAT_* variables, for --diagnostic as for --no-config. For help it parses with them and falls back to the BAT_* variables and the command line when that fails; an open quote counts as no config. Measured on 2026-12-23 (Linux x64) with `--bogus` in a config file: bat -h and bat --diagnostic exit 0, snip view answers "unexpected argument '--bogus' found" with exit 2. A bad file for every user now takes the help from everyone. Start at `BatOptionsParser.ParseMain`.

## Acceptance criteria

- [ ] Unit tests pin -h, --help and --diagnostic with a bad option and with an open quote in the config file and in BAT_OPTS, each measured with the pinned bat first.
- [ ] A theme or pager in a good config file still applies to the help.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for the changed libraries.

## Notes

## Log

- 2026-12-23: Created.
