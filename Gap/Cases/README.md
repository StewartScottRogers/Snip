# Gap cases

One file per upstream, `<key>.json` with the key UpstreamVersions.json uses. Each case is one
command line that `Gap/Tools/Measure-BehaviourGap.ps1` runs through the pinned upstream binary
and through the snip subcommand that ports it, in a fresh folder holding the case's `files`,
and compares exit code, stdout and stderr byte for byte. The format is in that script's help.

A case states no expected output: the pinned upstream is the oracle, measured on every run.
A case that sets an environment variable measures that variable (area `environment`); the exit
statuses the reference gives across the cases measure area `exitcodes`. Add a case whenever a
measurement reports an item `unmeasured` with reason `no-case`.

Cases produce more than one line of output only where the upstream's order is fixed (fd is
run with `--threads 1` for that reason).
