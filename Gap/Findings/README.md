# Gap findings

One file per cause of a gap between a snip subcommand and the upstream release it ports, as
UpstreamVersions.json pins it: `GF-####-<slug>.md`, filed by a gap run. Copy
`FINDING-TEMPLATE.md` for the front matter and sections. Every field is defined in
[`../Instructions/Gap-Format.md`](../Instructions/Gap-Format.md), section 7.

Item keys name the upstream: `options:fd:--hidden`, `behaviour:jq:compact`,
`features:Miller:verbs:sort`, `exitcodes:ripgrep:2`, `environment:bat:BAT_THEME`.

Every finding has a `platform`: `windows`, `linux` or `macos`. A finding without the field is
a `windows` one. A finding holds only gaps that are its platform's own: a linux or macos gap
that Windows (or, for macOS, Linux) also shows stays with that platform's finding.

## Statuses

- `open`: filed and accepted. Claude files the tasks for a `scope: target` finding; a
  `scope: newest` finding (an upstream release newer than the pinned one) gets none until
  UpstreamVersions.json moves to that release.
- `closed`: a run measured every item as matching.
- `rejected`: set only by Stewart. A rejected finding gets no new tasks.

There is no won't-fix status.

## Closing and reopening

- A finding closes only when a run measures every one of its items as `match`, or as
  `excluded` with a reason the run states, on the finding's platform. That run's stamp goes
  in `closed`. Another platform's measurement neither closes nor reopens it.
- A finding never closes because its task reached Done. When every task is Done and the
  latest run still measures a gap, a `Re-close GF-####` task is filed.
- A `closed` finding whose item measures `gap` again reopens: `status: open`,
  `regression: true`, `closed` emptied, and the run that saw it written in the Log.

## Sections

`Summary`, `Evidence`, `Suggestion`, `Measurements` (one line per run: the stamp and how
many items are still gaps), `Log`, in that order.
