---
id: BL-017
title: Create the Snippy cookbook recipe harness and its first recipe
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-010]
touches: [Snip.Cookbook.IntegrationTests, Snip.slnx]
requirement: none
created: 2026-12-16
completed:
---
# BL-017 — Create the Snippy cookbook recipe harness and its first recipe

## Goal

One Snippy recipe, find the files changed in the last 24 hours, runs against snip and is checked.

## Context

Recipe contract: Documentation/Product/Technical-Requirements.md section 4. Create `Cookbook/Snip.Cookbook.IntegrationTests` with the new-project skill.

## Acceptance criteria

- [ ] The recipe file states ID, purpose, fixture, command, expected exit code and output.
- [ ] A test builds the fixture with controlled timestamps, runs the recipe's command through SnipClient and passes.

## Notes

## Log

- 2026-12-16: Created at repository setup.
- 2026-12-17: Backlog -> Doing. Criteria at claim: b11b0bb0 00db44f8.
