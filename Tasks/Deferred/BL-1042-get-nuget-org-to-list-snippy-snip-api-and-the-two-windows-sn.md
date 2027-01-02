---
id: BL-1042
title: Get nuget.org to list Snippy.Snip.Api and the two Windows snip packages
priority: High
assignee: Stewart
pipeline: direct
depends-on: []
touches: []
requirement: none
created: 2026-12-31
completed:
---
# BL-1042 — Get nuget.org to list Snippy.Snip.Api and the two Windows snip packages

## Goal

nuget.org lists all 15 packages of a release.

## Context

Seen on 2026-12-31. Each upload was accepted ('Your package was pushed'), yet nuget.org does not list:
`Snippy.Snip.Api` preview.7 to .9, `Snippy.Snip.win-x64` preview.7 to .9, `Snippy.Snip.win-arm64` preview.8 and .9.
These are the three packages pushed with a `.snupkg` (the managed builds). A pattern, not a proven cause.
Only the package owner can see why: nuget.org, Manage Packages (a version validating or failed), or NuGet's email;
then nuget.org support. Installing the snip tool on Windows is expected to fail for these versions (not tried).

## Acceptance criteria

- [ ] The reason nuget.org gives, or support's answer, is recorded in Notes.
- [x] All 15 packages of the next release are listed.

## Notes

- 2026-12-31: preview.9's push run again: all 15 packages answered 'already exists', the three unlisted ones too, so
  nuget.org holds them and is not publishing them. Pushing again cannot help.
- 2026-12-31: preview.10, over two hours after its release: `Snippy.Snip` and `Snippy.Snip.Mcp` list it;
  `Snippy.Snip.Api` still stops at preview.6, `win-x64` at preview.6 and `win-arm64` at preview.7.

- 2027-01-01: nuget.org's index: `Snippy.Snip.Api` and `win-x64` still end at preview.6, `win-arm64` at preview.7.
  A Microsoft Defender scan of preview.10's three unlisted `.nupkg` and their `.snupkg` found no threats. That is not
  nuget.org's own scan, so it does not rule one out. preview.6 (listed) and preview.7 have the same assets, `.snupkg` included.

- 2027-01-01, correction: the `.nupkg` scan above missed the DLL inside. Unpacked, all three hold
  `Snip.Csvkit.Sqlite.UnitLibrary.dll`, which Defender detects as a trojan (BL-1045); the listed Mcp win-x64 package does
  not hold it. Likely, not proven, why nuget.org does not list them.

- 2027-01-01, later (seen by Snippy, checked): nuget.org now lists `Snippy.Snip.win-x64` preview.10. preview.7 to .9 of it,
  `Snippy.Snip.Api` after preview.6 and `win-arm64` after preview.7 are still missing. Nobody has tried installing preview.10
  with Defender on.

- 2027-01-01, tried on a windows-latest runner with Defender on (run 53155729897, signatures 1.469.72.0): `dotnet tool
  install Snippy.Snip` preview.10 succeeds and `--version` runs; Defender removes the SQLite library (BL-1045), and
  `snip csv csvsql` crashes with FileNotFoundException. An on-demand scan of the `Api` package's library found nothing
  there, so a clean scan on a runner proves nothing.

- 2027-01-01, later: nuget.org lists all 15 packages of preview.11, so the second criterion is met. nuget.org never gave a reason
  for the missing ones; the Defender detection (BL-1045) is the likely cause, not a proven one.

## Log

- 2026-12-31: Created.
- 2027-01-01: Backlog -> Deferred. All packages are listed from preview.11; nuget.org never gave a reason. Look again only if a package goes unlisted.
