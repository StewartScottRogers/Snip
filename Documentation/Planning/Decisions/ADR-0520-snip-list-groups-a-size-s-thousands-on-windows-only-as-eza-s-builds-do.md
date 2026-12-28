# ADR-0520: snip list groups a size's thousands on Windows only, as eza's builds do

- Status: Accepted
- Date: 2026-12-27
- Decided by Claude under Stewart's delegation (BL-561)

## Context

ADR-0045 wrote every size with commas between thousands, as measured on the Windows build of
eza 0.23.5. The Linux x86_64 musl release, measured in a container, writes none: `-lB` shows `5063`
and `1234567` under `LC_ALL` C, en_US.UTF-8 and de_DE.UTF-8 alike, `-l` shows `1000k` for 999,500
bytes, and `-lb` shows `1023Ki`. A device's `major,minor` keeps its comma, with neither number
grouped. eza publishes no macOS binary, so macOS was not measured.

## Decision

`EntrySizeFormatter` takes `groupsDigits`, and the renderer passes `RenderSettings.Windows`: commas
on Windows, none elsewhere. macOS follows Linux, as it does for `--code` (ADR-0201). This replaces
ADR-0045's rule that thousands separators are always commas.

## Consequences

The size and blocksize columns match each platform's eza. Both answers are pinned by unit tests that
run on every OS.
