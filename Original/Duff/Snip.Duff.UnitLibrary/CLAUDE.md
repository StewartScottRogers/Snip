# Snip.Duff.UnitLibrary

`snip duplicates`: the duff port's command (https://github.com/elmindreda/duff). Wiring only: it composes the Duff part libraries beside it and returns duff's own exit codes. Packed as `Snippy.Duff`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Licence and attribution

duff 0.5.2 is under the zlib/libpng licence, confirmed on 2026-12-17 from `COPYING`, `README` ("Duff is licensed under the zlib/libpng license") and the header of `src/duff.c` at tag 0.5.2 (ADR-0003). GitHub detects no licence (`NOASSERTION`) only because `COPYING` is not a standard licence file name. Its bundled `src/sha*.c` (sha-asaddi, Allan Saddi) are BSD-2-Clause; Snip uses the BCL's `System.Security.Cryptography` instead and never translates them.

**The port may read duff's source** and translate it to C#: the zlib licence allows altered versions, provided they are plainly marked as altered and do not misrepresent their origin. Snip's C# is such an altered version. Evidence in `Documentation/Product/Upstreams/Duff.md`.

Whatever ships code derived from duff carries this notice (an acknowledgment is appreciated, not required; the marking of the altered version is):

> snip duplicates is an altered C# port of duff 0.5.2, not the original software.
> duff - Duplicate file finder
> Copyright (c) 2005 Camilla Berglund <elmindreda@elmindreda.org>
> Licensed under the zlib/libpng licence.

## Oracle

duff publishes no release binary (ADR-0015). Its behaviour is read from tag 0.5.2's source and man page (ADR-0032) and measured against a build of that tag in a Linux container by `Sandbox/upstream-containers/Test-CsvkitAndDuff.ps1` (ADR-0195); elsewhere its differential tests end Inconclusive.

## What is here

- `DuffCommand`: `main` and `process_args`. Parses with `DuffOptionParser`, collects files with `DuffPathCollector`, groups them with Grouping's `DuffCandidateGrouper` and prints each cluster with Verification's `ClusterReport`. Exit 0 after a search, 0 for `-h`/`-v`, 1 for a getopt error, an unsupported `-d`, `%d` with `-t`, or "This cannot happen" (`DuffFatalException`).
- `DuffOptionParser`: glibc `getopt` over `0HLPad:ef:hl:pqrtvz` (ADR-0042); `DuffSampleLimit` is `-l`'s `strtoull`; `DuffMessages` holds `-h` and `-v`.
- `DuffMessageWriter`: every warning and error. Write each through it: at a terminal it shows control characters as text (ADR-0415).
  `DuffCommand` asks about standard output and standard error separately (`OutputIsTerminal`, `ErrorIsTerminal`).
- `DuffPathCollector`: `stat_path`, `process_path`, `process_directory`, `kill_trailing_slashes`. Child paths join with `/` on every platform, as duff does, except after a bare `C:` on Windows, whose root `C:/` also keeps its slash.
- `DuffNameInput`: `read_path`, the names on standard input. A name or argument ends at its first NUL. On Windows, without `-0`, a line loses one CR before its end, and the first line a byte order mark no file has in its name (ADR-0382).
- `UncertainName`: why a path is left out, asked by `DuffPathCollector` before the disk (ADR-0447, ADR-0467): half a surrogate pair that is no byte standard output takes, or a given path with U+FFFD.
- Names that are not UTF-8 (ADR-0467): off Windows arguments (`KeepArgumentBytes`), standard input, directories, `lstat`, `stat` and `open` all go by bytes, never through `System.IO` or a text import, which would take the file for the one beside it. Write every name through `WriteText`.
- `WindowsExactPath`: the `\\?\` path that every disk call on Windows uses, so that `a.` never opens `a` (ADR-0382). Never print it. A named stream (`a:s`) has no identity.
- `IDuffFileSystem` with `DiskDuffFileSystem` (Windows arm) and `UnixDuffFileStatus` (`lstat`/`stat` via the runtime's native shim, excluded from coverage as `Snip.Walk`'s is); `DuffErrorText` gives `strerror` text, or on Windows the system's, never .NET's message with the path. Tests use `FakeDuffFileSystem`.
- `DuffAiHelp`: the `snip --ai-help duplicates` section. Keep it in step with every option and exit code.
