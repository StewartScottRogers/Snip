# ADR-0132: snip disk wires gdu's parts in gdu's order; the network and storage options answer not yet ported

- Status: Accepted; its "network options" part is superseded by ADR-0188, `--show-disks` is ported by ADR-0235, the cut export by ADR-0249, and `--write-config` and `--log-file` by ADR-0279
- Date: 2026-12-18
- Decided by Claude under Stewart's delegation (BL-088)

## Context

`Snip.Gdu.UnitLibrary` composes gdu 6.0.0's parts (Options, Scanner, Analysis, Report) into
`snip disk`. gdu is a cobra program: besides its root command it has `help`, `completion` and the
hidden `__complete`, and its root command (`runE`, `App.Run`) checks things in a fixed order, so
the first problem a command line has decides its error. Some options reach the network
(`--web` serves a browser UI, `--enable-profiling` serves pprof on localhost:6060, `--self-update`
downloads a release from GitHub), and Snip never touches the network (root `CLAUDE.md`).

## Decision

- **Commands as cobra finds them.** `GduCommandFinder` translates cobra's `stripFlags` and
  `argsMinusFirstX`: the first word that is neither a flag nor the value of a flag that takes one
  names the subcommand. `-h` is not yet a flag when cobra looks, so `-h help` runs the root's help.
  `help [command]`, `completion` and `completion <shell> [--no-descriptions]` print the texts
  measured from the pinned binary, embedded under `Assets/` (the root help names the machine's
  processor count as `--max-cores`'s cap, as gdu prints `runtime.NumCPU`). The scripts without
  descriptions differ from the others only in calling `__completeNoDesc`, so one script per
  shell is kept and that word replaced.
- **The root in gdu's order.** Config files and flags (`GduCommandLine.Parse`), `--help`, the
  options acted on at start, the config file messages, the terminal UI decision
  (`ShouldRunInNonInteractiveMode`: standard output is a terminal only when it is the console's
  own and not redirected), `--version`, nested roots, `GduOptionsValidator`, the options acted on
  later, `--output-attrs`, the scan filters (ignore patterns before the time filter), then import
  (`-f`), export (`-o`) or the listing.
- **Not yet ported, exit 2 through `NotYetPorted.Report`**, at the point gdu would act on them:
  at start `--self-update`, `--write-config` and a `--log-file` other than `/dev/null`; after
  the checks `--web`, `--db` (and so `--read-from-storage`), `--show-disks`, `--archive-browsing`,
  `--enable-profiling`, `--show-annexed-size`, `--exclusive-size` off Windows (gdu ignores it on
  Windows, measured), and an export cut by `--summarize`, `--top` or `--depth`; the terminal UI;
  the hidden `__complete`. Options that change nothing in a non-interactive listing (measured:
  `-c`, `-u`, `-B`, `-M`, `--collapse-path`, the terminal UI's own) are accepted.
- **The network options stay refused.** `--web`, `--enable-profiling` and `--self-update` keep
  answering not yet ported: each needs a socket or a download, which Snip does not make. Porting
  any of them is a change to that rule and so Stewart's call; the follow-up tasks say so.

## Consequences

Every row of `Documentation/Product/Upstreams/Gdu.md`'s Listing and Errors tables gives gdu's
bytes and exit code (measured on Windows against the pinned binary), except `-I` with an invalid
pattern, whose RE2 error text is BL-130's. A user with `--log-file`, `--write-config` or a
`--db` set in their config file sees exit 2 until those are ported.
