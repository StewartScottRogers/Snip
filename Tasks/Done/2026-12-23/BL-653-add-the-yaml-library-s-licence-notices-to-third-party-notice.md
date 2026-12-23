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
completed: 2026-12-23
---
# BL-653 — Add the YAML library's licence notices to THIRD-PARTY-NOTICES.txt

## Goal

THIRD-PARTY-NOTICES.txt holds the licence notices of go-yaml, which `Snip.Miller.Yaml` is ported from.

## Context

BL-624 ported `go.yaml.in/yaml/v3` v3.0.6 into `Original/Miller/Snip.Miller.Yaml.UnitLibrary` while BL-614 wrote the notices file, so the file lacks it. Nothing shipped references the library until BL-625 lands: do this before a release that holds BL-625. The texts are in the library's `Licences` folder: `go-yaml-LICENSE.txt` (MIT for the files from libyaml, Apache-2.0 for the rest), `go-yaml-NOTICE.txt` and `Apache-2.0.txt`. Evidence: `Documentation/Product/Upstreams/Miller.md`.

## Acceptance criteria

- [x] THIRD-PARTY-NOTICES.txt has an entry for `go.yaml.in/yaml/v3 v3.0.6` with the whole LICENSE and NOTICE, and holds the Apache License 2.0 text.
- [x] A test in `ThirdPartyNoticesTests` fails when that entry is removed.
- [x] dotnet build is clean and the fast tests are green.

## Notes

Delivered with BL-643. LICENSE and NOTICE in the tree equal those in the Go proxy's module file for v3.0.6. The whole of each, and of the Apache License 2.0, is in the entry (compared with trailing spaces ignored). With the entry taken out, `Notices_MlrsYamlModule_HasItsLicenceItsNoticeAndTheApacheLicence` failed; put back, it passes.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 4b28ac65 cf6e9b81 afa6a2f6.
- 2026-12-23: Doing -> Done. The notices file holds go.yaml.in/yaml/v3 v3.0.6's LICENSE, NOTICE and Apache License 2.0, held by a test
