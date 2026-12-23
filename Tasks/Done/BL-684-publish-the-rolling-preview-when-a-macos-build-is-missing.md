---
id: BL-684
title: Publish the rolling preview when a macOS build is missing
priority: High
assignee: Claude
pipeline: direct
depends-on: []
touches: [.github/workflows/release.yml, .github/release/Test-ReleaseFiles.ps1, DOWNLOAD.md, install.sh]
requirement: none
created: 2026-12-23
completed: 2026-12-23
---
# BL-684 — Publish the rolling preview when a macOS build is missing

## Goal

A merge to `master` updates the `preview` release even when GitHub had no Mac for a macOS build.

## Context

Asked for by Stewart on 2026-12-23: the preview had stayed at 2026-12-18 because one macOS build job never got a runner. Numbered releases must still need every file (ADR-0122). Decision: ADR-0273.

## Acceptance criteria

- [x] `Test-ReleaseFiles.ps1 -SelfTest` passes, with cases for a preview without one and without every macOS build, and for a numbered release, a Linux file and half a macOS build missing, which fail.
- [x] The release notes name the missing files, checked by running the step's shell on sample folders.
- [x] `DOWNLOAD.md` and `install.sh` say what a missing macOS file means.

## Notes

The changed workflow first runs on the next merge to `master`; until then only its parts are tested. The text of this file above was restored after the move to Done, so the Log holds no criteria fingerprints.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Doing.
- 2026-12-23: Doing -> Done. The preview is published without a missing macOS build, and its notes name the files; numbered releases still need every file.
