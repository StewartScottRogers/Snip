---
id: BL-643
title: Record the licences of the libraries the ports follow without a record
priority: High
assignee: Claude
pipeline: docs
depends-on: []
touches: [THIRD-PARTY-NOTICES.txt, Documentation/Product/Upstreams]
requirement: none
created: 2026-12-22
completed:
---
# BL-643 — Record the licences of the libraries the ports follow without a record

## Goal

Every library whose behaviour the code says it follows has a recorded licence, and a notice if Snip holds any of it.

## Context

BL-614 found libraries the doc comments name with no record of their licence or of whether their source was read: strsim (fd, bat, eza), shell-words, unicode-width and etcetera (bat), go-shellquote, lestrrat-go/strftime and rivo/uniseg (Miller; uniseg in fzf too), spf13/pflag and gopkg.in/yaml.v3 (gdu), and the Unicode data behind the `DisplayWidth` classes. Git history and the finished tasks say who wrote each part and from what. A copyleft licence found on the way goes to Stewart.

## Acceptance criteria

- [ ] For each library named in the Context, its upstream document under `Documentation/Product/Upstreams` records its version, its licence with the URL it was read at, and whether Snip holds code or data from it.
- [ ] Each of them whose code or data Snip holds has an entry in `THIRD-PARTY-NOTICES.txt` with its full licence text.
- [ ] The upstream documents record syntect 5.2.0 as MIT and `pkg/pbnjay-strptime` as MIT, the licence in its header.

## Notes

BL-624 ports mlr's YAML module (go-yaml v3: MIT and Apache-2.0, with a NOTICE file). It had not landed when BL-614 finished: once it has, its licence and NOTICE text need an entry in `THIRD-PARTY-NOTICES.txt`.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: c8a2490b 19c5630f c0b6d13b.
