# Snip.Fzf.Filter.UnitLibrary

Headless --filter mode: reading candidates, ranking, tiebreaks and printing. Part of the fzf port behind `snip fuzzy`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Rules

- Translated from fzf 0.76.0's `--filter` path of `src/core.go`, `src/result.go`, the reader and `src/ansi.go` (MIT); see ADR-0049.
- `FzfFilter.RunAsync` reads the candidates, prints the matches and returns 0 or 1. Without sorting, `--tac` and `--sync` it prints what
  each read completes before the next read (`FzfStreamingFilter`, ADR-0425); otherwise it ranks once the input has ended. Parse its query with
  `FzfQuerySettings.WithPositions` on: fzf ranks by where the best match begins.
- Rank points live in `FzfRanking`, match order in `FzfMatchOrder`, input splitting in `FzfCandidateReader`.
- `FzfFieldTemplate` is a `--with-nth`/`--accept-nth` template (fzf's `nthTransformer`); `FzfFilterItem.Create` is the one
  place that applies it, for the filter and the finder. `FzfFilterSettings.From` maps the options, ranges or
  template, for both. `{n}` is the item's index, which
  counts every record read, header lines and those `--tail` drops included.
- `FzfAnsiEscapes` of `Snip.Fzf.Terminal` is the one reader of escape sequences: add none here.
- `--with-nth` match text drops the white space the joined fields end with, except what a background colour covers
  under `--ansi` (`FzfAnsiCodes.StripAndTrimEnd`). The colours left open at the end of one line run on into the next
  (`FzfCarriedColour`, ADR-0336), so items are built in input order: the filter's by `FzfFilterItem.CreateAll`, the finder's by `CreateNext`. An empty query with `--tail` skips the header
  count from the first record kept (`FzfCandidateReader.SelectCandidates`).
- `--bench` (`FzfBench`) reads the whole input, repeats the ranked search and prints timings; it keeps only totals, so a long duration
  takes no memory. `--threads` spreads the ranked search over at most as many threads as there are processors (ADR-0601).
- `--no-sort` without `--tac`, `--sync` or `--bench` ignores `--tail`: fzf streams there (`FzfStreamingFilter.Handles`).
