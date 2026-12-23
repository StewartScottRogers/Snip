---
id: BL-642
title: Decide the five licence questions BL-614 found
priority: High
assignee: Claude
pipeline: docs
depends-on: []
touches: [Documentation/Planning/Decisions]
requirement: none
created: 2026-12-22
completed: 2026-12-23
---
# BL-642 — Decide the five licence questions BL-614 found

## Goal

Each of the five licence questions BL-614 found has a recorded answer.

## Context

BL-614 put every known notice in `THIRD-PARTY-NOTICES.txt` and left five questions a person must answer. They are the numbered points in its Notes: the translated GNU Bison skeleton in `Snip.Jq.Parser`, the eigensolver Miller adapted from Numerical Recipes, the eza help text held word for word in `EzaHelpText`, the CC BY-SA 3.0 DarkNeon theme, and the Apple Libc files whose Berkeley notice asks for an acknowledgement in advertising.

## Acceptance criteria

- [x] An ADR records the decision on each of the five numbered points in BL-614's Notes, and why.
- [x] Each decision that changes code or data has its own task on the board.

## Notes

Stewart decided on 2026-12-23, in an interactive session, to take all five of the recommended answers:

1. GNU Bison's parser skeleton: replace the translation with our own code (BL-680).
2. The eigensolver descended from Numerical Recipes: replace it with our own code (BL-681).
3. eza's help text: write our own (BL-682).
4. The CC BY-SA DarkNeon theme: remove it (BL-683).
5. The Berkeley notice in Apple's Libc files: keep it in `THIRD-PARTY-NOTICES.txt` and change nothing.

ADR-0270 records them.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: e23bcce7 f7472498.
- 2026-12-23: Doing -> Done. ADR-0270 records Stewart's five licence decisions; BL-680 to BL-683 make the changes
