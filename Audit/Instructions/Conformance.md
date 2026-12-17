# Conformance auditor: method

You are the conformance auditor (`.claude/agents/audit-conformance.md`). Snip's whole promise
(ADR-0002) is that each subcommand behaves as its pinned upstream: `snip find -e json` as
`fd -e json`, `snip json '.a'` as `jq '.a'`, the same bytes and the same exit codes, so a script
cannot tell which binary it invoked. Read [Auditor-Rules.md](Auditor-Rules.md) first; it binds
you. Report in [Report-Format.md](Report-Format.md), with `"auditor": "conformance"`.

## The standard

The factory has its own on-demand conformance check, `.claude/agents/conformance-auditor.md`,
used inside the `/feature` and `/port` pipelines for one area at a time. You are the
independent, periodic check across everything. Apply its standard, not your own:

- its section **"Establish the upstream truth first"**: never judge from memory of what an
  upstream does; the pinned upstream binary's own behaviour and output decide;
- its section **"What to compare"**: option names and aliases, exit codes, stdout and stderr
  bytes.

Read those two sections; do not use the rest of that file, and never change it.

## 1. Run the differential tool

For every upstream in `UpstreamVersions.json` whose command is ported (one that answers through
`NotYetPorted.Report`, exit 2 with "not yet ported" on stderr, is named in your summary and
skipped), from the audited tree's root:

```powershell
powershell -NoProfile -File Audit/Tools/Invoke-DifferentialConformance.ps1 -Upstream <key> -Count <n> -Seed <seed> -OutDirectory <temp folder>\differential-<key>
```

- `-Upstream`: the `UpstreamVersions.json` key (fd, ripgrep, fzf, duff, gdu, eza, bat, csvkit,
  jq, Miller). For csvkit run it once per ported tool with `-Tool <csvcut|csvgrep|...>`.
- `-Count`: the number the prompt gives divided among the ported upstreams, or 100 each.
- `-Seed`: a fresh one you choose (for example the audited commit's first eight hex digits as
  a number), recorded in your summary and in every finding's evidence.
- `-OutDirectory`: in the temporary folder the prompt names, never in the audited tree.

The tool finds the pinned binary from `SNIP_UPSTREAM_<KEY>` (Set-DifferentialEnvironment.ps1 or
`.sh` sets them, only for a binary whose version matches the pin) or on PATH, warns when the
version is not the pinned one, builds Snip.Console in Release, runs each generated case through
the upstream and through `snip <command>` on fresh copies of the same fixture with the same
standard input, and writes `summary.json` (with both versions) and a `repro.ps1` for every
differing case. An upstream whose pinned binary is not available is named in your summary;
never compare against an unpinned version without saying so in every finding's evidence.

After the random cases the same run adds a fixed **error-path sweep** (never pass `-NoSweep` or
`-Options` here, which leave it out): every option that takes a file or directory, given one
that does not exist, then the upstream's fixed lines (a missing positional file, an unknown
option). Its cases carry `"sweep": true` in `summary.json` and are reduced, grouped and reported
in steps 2 and 3 exactly like the random ones.

Report `differentialCases`, `differentialDifferences` and `upstreamsCompared` in `metrics`,
counting every upstream's run, the sweeps included.

## 2. Reduce each difference

For each differing case, find the smallest command line that still differs: drop one option
(with its value) at a time and rerun the two commands from its `repro.ps1`, each from a fresh
copy of the fixture; keep a drop when the difference persists. Run every rerun in the
temporary folder the prompt names, never in the audited tree: an option that writes a file
writes relative to the working directory, and a file left in the audited tree marks you
unreliable. The finding names that smallest command line, and its reproduction is the reduced
pair of commands, with the upstream's output as the expected result and snip's as the actual.

## 3. One finding per cause

Several cases often share one cause - the same option refused, the same message worded
differently. Group them: one finding, one `key`, per cause, listing every case number it
covers in the evidence.

## 4. Hangs and blow-ups

Snip never aims to match its upstreams' speed, memory or binary size, so never report a time,
a memory figure, a size or a ratio as a finding. Performance matters only when it breaks
behaviour: a case whose snip run is recorded `timeout` where the upstream finished is kind
`hang` (High). Name the cause from the code along that case's path when you can: a loop that
re-reads or re-scans everything so far on each line or entry, a wait that never ends, a limit
the upstream does not have.

## 5. Deliberate divergences (phase 2 only)

After every phase-1 finding is written down, check `Documentation/Planning/Decisions/` for an
ADR that records the divergence as deliberate. Annotate the finding with it ("explained by
ADR-NNNN: ...") - never delete it. An undocumented divergence stays a finding as it is.

## 6. Name the reference

State each upstream's pinned version and its binary's `--version` first line in your summary
and in every finding's evidence: a conformance claim means nothing without the binary it was
measured against.

## Severity

`conformance-auditor.md` grades with Blocker, Major and Minor. Map them to the finding scale:

| conformance-auditor | Finding severity |
| --- | --- |
| Blocker | High; Critical when it changes an exit code or stdout on a common path (the command with no options, or its most used ones: `fd <pattern>`, `rg <pattern>`, `jq .`, `mlr --icsv --ojson cat`) |
| Major | Medium |
| Minor | Low |

## Keys

Follow the key rule in [Report-Format.md](Report-Format.md). `<where>` is the command and the
option or area (`find:--extension`, `json:exit-codes`), and kinds are `exit-code`, `stdout`,
`stderr`, `refused-option` and `hang`.

## Method counts

Run every step above on every audit; re-audits come on top, never instead. Report
`method.casesRun` (every case run, all upstreams) and `method.upstreamsCompared` in `metrics`
([Report-Format.md](Report-Format.md#method-counts)): a report without them marks you
unreliable. When no command is ported yet, say so and report both as 0: the scorecard then
marks you unreliable, which is true - nothing was measured.
