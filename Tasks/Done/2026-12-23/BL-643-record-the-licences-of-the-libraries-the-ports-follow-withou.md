---
id: BL-643
title: Record the licences of the libraries the ports follow without a record
priority: High
assignee: Claude
pipeline: docs
depends-on: []
touches: [THIRD-PARTY-NOTICES.txt, Documentation/Product/Upstreams, Documentation/Planning/Decisions/ADR-0110-miller-local-time-functions-follow-gos-zone-rules-over-timezoneinfo.md]
requirement: none
created: 2026-12-22
completed: 2026-12-23
---
# BL-643 — Record the licences of the libraries the ports follow without a record

## Goal

Every library whose behaviour the code says it follows has a recorded licence, and a notice if Snip holds any of it.

## Context

BL-614 found libraries the doc comments name with no record of their licence or of whether their source was read: strsim (fd, bat, eza), shell-words, unicode-width and etcetera (bat), go-shellquote, lestrrat-go/strftime and rivo/uniseg (Miller; uniseg in fzf too), spf13/pflag and gopkg.in/yaml.v3 (gdu), and the Unicode data behind the `DisplayWidth` classes. Git history and the finished tasks say who wrote each part and from what. A copyleft licence found on the way goes to Stewart.

## Acceptance criteria

- [x] For each library named in the Context, its upstream document under `Documentation/Product/Upstreams` records its version, its licence with the URL it was read at, and whether Snip holds code or data from it.
- [x] Each of them whose code or data Snip holds has an entry in `THIRD-PARTY-NOTICES.txt` with its full licence text.
- [x] The upstream documents record syntect 5.2.0 as MIT and `pkg/pbnjay-strptime` as MIT, the licence in its header.

## Notes

BL-624 ports mlr's YAML module (go-yaml v3: MIT and Apache-2.0, with a NOTICE file). It had not landed when BL-614 finished: once it has, its licence and NOTICE text need an entry in `THIRD-PARTY-NOTICES.txt`.

**Delivered with BL-653** on 2026-12-23. Each licence text came from the package or module file at the version the upstream's lock file or `go.mod` pins; the crates' SHA-256 equal the lock files' checksums, and every version was also found in the pinned binary except shell-words' and etcetera's, which `bat.exe` does not name.

**Does Snip hold any of it?** No commit, finished task or ADR says whether these libraries' source was read, so the answers come from comparing the code.

- Yes: shell-words (`BatShellWords`), pflag (`GduFlagParser`), gopkg.in/yaml.v3 (number pattern, date layouts, error texts), go-shellquote (error texts, character sets).
- Not known, but the code follows it step for step: strsim (fd, bat; eza's is a copy of fd's).
- None found, origin not recorded: unicode-width, etcetera, lestrrat-go/strftime, uniseg.
- Unicode's width data: 47 of the 62 ranges in `TerminalCellWidth` are exactly runs of `EastAsianWidth.txt`, the rest simplified blocks; which version or copy they came from is not known.

All of them have a notice, the undecided ones included. **No copyleft or unclear licence was found**, so nothing here is for Stewart; BL-642 is unchanged.

`touches` widened to ADR-0110, which named `pkg/pbnjay-strptime` as BSD-2-Clause; its header is MIT. No task in Doing names that file. ADR-0062's syntect 5.2.0 and bat's pinned 5.3.0 have the same `LICENSE.txt`.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: c8a2490b 19c5630f c0b6d13b.
- 2026-12-23: Doing -> Done. Every named library has its version, licence and what Snip holds recorded, and a notice
