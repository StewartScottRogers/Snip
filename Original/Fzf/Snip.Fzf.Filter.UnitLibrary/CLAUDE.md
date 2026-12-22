# Snip.Fzf.Filter.UnitLibrary

Headless --filter mode: reading candidates, ranking, tiebreaks and printing. Part of the fzf port behind `snip fuzzy`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Rules

- Translated from fzf 0.76.0's `--filter` path of `src/core.go`, `src/result.go`, the reader and `src/ansi.go` (MIT); see ADR-0049.
- `FzfFilter.RunAsync` reads every candidate, prints the ranked matches and returns 0 or 1. Parse its query with
  `FzfQuerySettings.WithPositions` on: fzf ranks by where the best match begins.
- Rank points live in `FzfRanking`, match order in `FzfMatchOrder`, input splitting in `FzfCandidateReader`.
- `FzfFieldTemplate` is a `--with-nth`/`--accept-nth` template (fzf's `nthTransformer`); `FzfFilterItem.Create` is the one
  place that applies it, for the filter and the finder. `FzfFilterSettings.From` maps the options, ranges or
  template, for both. `{n}` is the item's index, which
  counts every record read, header lines and those `--tail` drops included.
- `--with-nth` match text drops the white space the joined fields end with, except what a background colour covers
  under `--ansi` (`FzfAnsiCodes.StripAndTrimEnd`, `FzfSgrBackground`). An empty query with `--tail` skips the header
  count from the first record kept (`FzfCandidateReader.SelectCandidates`).
- `FzfRecordText` decodes a record as Go does, one U+FFFD per invalid byte; never decode a record with `Encoding.UTF8`.
  fzf prints the bytes as read only for a `--with-nth` item without `--accept-nth`, so `FzfFilterItem.Print` does too.
