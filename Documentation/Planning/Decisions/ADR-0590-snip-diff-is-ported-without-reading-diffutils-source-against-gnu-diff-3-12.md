# ADR-0590 — `snip diff` is ported without reading diffutils' source, against GNU diff 3.12

- **Status:** Accepted
- **Date:** 2026-12-30
- **Decided by:** Stewart (approval of `snip diff`); the licence rule, the pin and how it is fetched by Claude under
  Stewart's delegation

## Context

Snippy asked for `snip diff` on 2026-12-30, and Stewart approved it the same day in Snip's coordinating session. It is the
one new command: Snip's subcommands are otherwise ports of the ten upstreams. ADR-0003 asks for the licence to be recorded
before anything else.

## Licence

GNU diffutils is GPL-3.0-or-later: `diff --version` of the pinned release says "License GPLv3+". Snip is not, so **no
diffutils source is ever opened or read**, not a file, not a source tarball, not a distribution's source package and not a
page that quotes it. `snip diff` is an independent implementation from GNU diffutils' manual, published algorithms and the
observed behaviour of the pinned binary. The binaries below are downloaded and run by the differential tests only; Snip
ships none of them.

## The pin

GNU diff 3.12, the newest release on `ftp.gnu.org/gnu/diffutils/` on 2026-12-30. GNU publishes source only and no GitHub
release, so it is pinned in `UpstreamVersions.json` under `oracles`, not `upstreams`, with one address and SHA-256 per
platform. `upstreams` is what the audit and gap offices' scripts iterate, and they expect a GitHub release and a port for
every entry; they do not measure `diff` until Stewart has them taught to.

| Platform | Source | SHA-256 checked against |
|---|---|---|
| Windows x64, arm64 | Git for Windows' `MinGit` 2.56.1.2 zip (an MSYS build) | the release notes of `v2.56.1.windows.2` |
| Linux x64, arm64 | Debian's `diffutils` 3.12-1 (arm64: 3.12-1+b1) package from `snapshot.debian.org` | Debian's `Packages` index for forky |
| macOS | none | - |

`Get-UpstreamBinaries.ps1` downloads it, refuses a file with any other SHA-256 before unpacking it, and puts `diff` in the
cache's `diffutils` folder. `Set-DifferentialEnvironment.ps1` and `.sh` then set `SNIP_UPSTREAM_DIFFUTILS`.

Where the differential tests end Inconclusive:

- **macOS:** no trustworthy GNU diff 3.12 binary has a plain, stable address. macOS's own `diff` is not GNU's.
- **Linux with glibc older than 2.38** (Debian 12, Ubuntu 22.04): Debian's build needs 2.38. Without `dpkg-deb` it is not
  unpacked.

GitHub's Linux and Windows runners download it: Stewart approves each program a workflow downloads and runs (ADR-0015),
and approved these on 2026-12-30. `.github/integration/Install-PinnedUpstreams.ps1` installs them.

Measured on 2026-12-30: the Windows x64 and Linux x64 downloads report 3.12 and `Set-DifferentialEnvironment` finds them.
The two arm64 downloads have not been run.

## What was measured about the choice of hunks

With `diff` 3.12 on Windows (Git for Windows 2.56.1) and Debian's on Linux, which gave the same bytes for every case but
the fraction of a second in `-u`'s file times. Lines are written as letters.

| Old | New | Answer | What it shows |
|---|---|---|---|
| `a b c` | `a b b c` | `2a3` | the later of two equal lines is the added one |
| `a b b c` | `a b c` | `3d2` | the later one is deleted |
| `x x x` | `x x` | `3d2` | the same in a longer run |
| `p "" q` | `p "" n "" q` | `2a3,4` (`n ""`) | a block that could start at a blank line ends with it instead |
| `a b a` | `a b a b a` | `3a4,5` (`b a`) | a repeating pair is added at the end |
| `q a a` | `Z a a a` | `1c1,2` | a line that could be added at the end joins the change instead |
| `a a q` | `a a a Z` | `3c3,4` | the same from above |
| `a a a q` | `a a` | `3,4d2` | a deletion joins the deletion beside it |
| `a b b b c` | `a Z b b c` | `2c2` | the deletion is put opposite the insertion |
| `a b` | `b a` | `1d0` (`a`), `2a2` (`a`) | `b` is the line kept |
| `a b c a b b a` | `c b a b a c` | `1,2d0`, `4d1`, `5a3`, `7a6` | the common subsequence kept |

So a run of added or deleted lines that could sit in several places is shown **as far down as it goes, unless a place
higher up lets it join a neighbouring run of changes**, which then wins. Which of several longest common subsequences is
kept (the last two rows) is not settled by that rule; `snip diff` has to match it case by case in the differential tests.

**The default script is not always the smallest.** For two files of pseudo-random lines drawn from 20 values, default and
`--minimal` (`-d`) marked the same number of lines at 500, 1000, 2000 and 4000 lines; at 8000 lines the default marked
10242 and `-d` 10234, and at 20000 lines 25644 and 24576. So GNU diff gives up exactness on large, very different
inputs, and a shortest-script algorithm alone will not reproduce its bytes there.

Also measured:

- A CR before the newline is part of the line, on Windows as on Linux.
- A last line without a newline is followed by `\ No newline at end of file`.
- A file holding a NUL byte gives `Binary files old and new differ`, exit 1.
- Exit 0 for the same files, 1 for different ones.
- `-u` heads each file with its name, a tab and its modification time to nine digits of a second, with the zone
  (`TZ=UTC0`: `+0000`). NTFS keeps 100 ns, so the last two digits are `00` on Windows; a test sets the files' times
  itself.

## Consequences

Good: the command can be built and checked on Windows and Linux without any doubt about its origin. Bad: macOS does
not compare it with GNU diff, and large-input answers have to be matched from behaviour alone.
