---
id: BL-653
title: Add the YAML library's licence notices to THIRD-PARTY-NOTICES.txt
priority: High
assignee: Claude
pipeline: direct
depends-on: [BL-614, BL-624]
touches: [THIRD-PARTY-NOTICES.txt, Hosts/Snip/Snip.Console.UnitTests/ThirdPartyNoticesTests.cs]
requirement: none
created: 2026-12-23
completed:
---
# BL-653 — Add the YAML library's licence notices to THIRD-PARTY-NOTICES.txt

## Goal

THIRD-PARTY-NOTICES.txt holds the licence notices of go-yaml, which `Snip.Miller.Yaml` is ported from.

## Context

BL-624 ported `go.yaml.in/yaml/v3` v3.0.6 into `Original/Miller/Snip.Miller.Yaml.UnitLibrary` while BL-614 wrote the notices file, so the file lacks it. Nothing shipped references the library until BL-625 lands: do this before a release that holds BL-625. The texts are in the library's `Licences` folder: `go-yaml-LICENSE.txt` (MIT for the files from libyaml, Apache-2.0 for the rest), `go-yaml-NOTICE.txt` and `Apache-2.0.txt`. Evidence: `Documentation/Product/Upstreams/Miller.md`.

## Acceptance criteria

- [ ] THIRD-PARTY-NOTICES.txt has an entry for `go.yaml.in/yaml/v3 v3.0.6` with the whole LICENSE and NOTICE, and holds the Apache License 2.0 text.
- [ ] A test in `ThirdPartyNoticesTests` fails when that entry is removed.
- [ ] dotnet build is clean and the fast tests are green.

## Notes

## Log

- 2026-12-23: Created.
