# Differential testing

Every `snip` subcommand takes its upstream's own options and must produce its upstream's
bytes and exit codes (ADR-0002, CLAUDE.md "Ports"). The oracle is the pinned upstream
release in `UpstreamVersions.json`, never a guess: a differential test runs the `snip`
subcommand and the real upstream binary on the same fixture and compares the exit code,
standard output and standard error byte for byte, writing a `DIFF` line
([Test diagnostics](Test-Diagnostics.md)) for each difference.

The harness is `Snip.Conformance.UnitLibrary` in `Conformance/Harness`. Differential tests
start a child process, so they are Integration tests: they carry
`[TestCategory("Integration")]`, live only in a `Snip.<Area>.IntegrationTests` project and
are skipped by the fast run. A test whose upstream variable is unset ends Inconclusive
instead of running.

## The variables

One per upstream, each naming the binary of the pinned release:

| Upstream | Pinned in `UpstreamVersions.json` as | `snip` subcommand | Variable | Names |
| --- | --- | --- | --- | --- |
| fd | `fd` | `snip find` | `SNIP_UPSTREAM_FD` | `fd` (Debian and Ubuntu: `fdfind`) |
| ripgrep | `ripgrep` | `snip search` | `SNIP_UPSTREAM_RIPGREP` | `rg` |
| fzf | `fzf` | `snip fuzzy` | `SNIP_UPSTREAM_FZF` | `fzf` |
| GNU diff | `diffutils` (under `oracles`) | `snip diff` | `SNIP_UPSTREAM_DIFFUTILS` | `diff` |
| duff | `duff` | `snip duplicates` | `SNIP_UPSTREAM_DUFF` | `duff` |
| gdu | `gdu` | `snip disk` | `SNIP_UPSTREAM_GDU` | `gdu` (some distributions: `gdu-go`) |
| eza | `eza` | `snip list` | `SNIP_UPSTREAM_EZA` | `eza` |
| bat | `bat` | `snip view` | `SNIP_UPSTREAM_BAT` | `bat` (Debian and Ubuntu: `batcat`) |
| csvkit | `csvkit` | `snip csv` | `SNIP_UPSTREAM_CSVKIT` | the folder holding `csvcut`, `csvgrep`, `csvjson` and the other tools |
| jq | `jq` | `snip json` | `SNIP_UPSTREAM_JQ` | `jq` |
| Miller | `Miller` | `snip data` | `SNIP_UPSTREAM_MILLER` | `mlr` |

## Setting them: `Set-DifferentialEnvironment`

At the repository root, in PowerShell (dot-sourced, or with `&`):

```powershell
. .\Set-DifferentialEnvironment.ps1
```

or in bash on Linux, macOS, Git Bash or MSYS2 (sourced; run as a program it refuses):

```bash
. ./Set-DifferentialEnvironment.sh
```

For each upstream it looks for the executable, first in the optional upstream directory
(`-UpstreamDirectory <dir>` or `--upstream-directory <dir>`, and its `csvkit` subfolder), then
on `PATH`. It runs the executable's version option (`-v` for duff, `--version` for the rest)
and sets the variable only when the reported version is the pinned one; otherwise it unsets
the variable, so no test compares Snip with the wrong release. It prints one line per
upstream - `found`, `wrong` (with the version it did find) or `missing` - and for each one not
at its pinned version, the release page to install it from. It asks nothing, and it downloads
and installs nothing. With `-RequireAll` (`--require-all`) it fails after setting the rest when
any upstream is not at its pinned version.

eza is EUPL-1.2 (ADR-0003): running the released binary as an oracle is fine; reading its
source is not.

## Running the tests

Fast tests, which skip the differential tests (they are Integration):

```powershell
dotnet test --filter "TestCategory!=Integration"
```

The differential tests, after setting the variables:

```powershell
dotnet test --filter "TestCategory=Integration"
```
