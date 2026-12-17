# ADR-0097: Miller's system functions answer through seams and give (error) where Go panics

- Status: Accepted
- Date: 2026-12-17
- Decided by Claude under Stewart's delegation (BL-193)

## Context

Miller 6.24.0's System class (`exec hostname next os stat system version`, `pkg/bifs/system.go`)
starts processes and reads the disk, and its Hashing class (`md5 sha1 sha256 sha512`,
`pkg/bifs/hashing.go`) digests strings. Measured on the pinned mlr with
`mlr -n put 'end{print ...}'`:

- A hash or `system`/`stat` argument that is not a string or empty is `(error)`, including an int
  read from data (`a=1` gives `md5($a)` = `(error)`).
- `stat` gives `mode` as Go's `FileMode` printed in octal with a leading zero: `0666` for a file,
  `020000000777` (bit 31, Go's `ModeDir`, set) for a directory; as a number it is 2147484159.
- `next()` reads a record only in `mlr script` mode; in `put` it is `(error)`, in `end` and per record.
- `exec` with an options argument that is not a map, or a `combined_output` that is not a boolean,
  panics: `Internal coding error detected at file mlrval_get.go line 163` (or `148`), exit 1.

## Decision

- Every process, the host name, the OS name and every file status come through the context's
  `IMillerSystemRunner` and `IMillerFileStatusReader`; no unit test starts a process or reads the disk.
- `stat` treats `MillerFileStatus.Mode` as the permission bits and sets bit 31 itself when
  `IsDirectory`, so a reader need not know Go's mode layout. The value is an int whose text is
  `0` followed by the octal digits, as Go's `FromIntShowingOctal` gives.
- `next()` gives `(error)`: snip has no `mlr script` mode.
- Where Go panics in `exec` (options not a map, `combined_output` not a boolean) snip gives
  `(error)` instead: the panic is a Go internal-coding-error trap, not designed behaviour, and the
  function contract has no fatal path. A map or array where `exec` wants text (the program, an
  argument, an `env` element, `dir`, `stdin_string`) also gives `(error)`; Go would pass its JSON
  text, and a program named by JSON text cannot run.
- `version()` gives the pinned release, `6.24.0`.

## Consequences

- A differential case on `exec` with a non-map options argument differs from mlr in exit code
  and output; such a case is recorded in `KnownDifferences.txt` if one is ever added.
- The host's real runner decides what `system` and `exec` output looks like on each platform
  (Go trims only `\n`, so `\r` from a Windows shell stays).
