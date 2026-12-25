# Snip.Csvkit.Arguments.UnitLibrary

CPython 3.14.11's `argparse` as csvkit's tools use it: parse a tool's arguments and print its
usage, help, version and errors byte for byte (`ArgumentParser`, in `Parsing/`); and csvkit 2.2.0's
`CSVKitUtility` common layer over it (`Common/`, ADR-0083): the common options and `override_flags`,
the reader and writer arguments, `-K`, `-n`, column identifiers, the exception handler and `_expand_args` (`WindowsArgumentExpansion/`, ADR-0175); and the
input layer (`Input/`, ADR-0091): the lazily opened input file, `PythonFileOpening` (a file opened with the sharing CPython has, and its `..` followed by the system, ADR-0308), `PythonPathExistence` (`os.path.exists`), `SystemPathFollowing` (`..` and links followed for a path given to .NET, ADR-0305), Python codecs, `repr` and whitespace
splitting, `.gz`, `.bz2` and `.xz` decompression as Python reads such files (`Decompression/`, the last two over the shared `Snip.Decompression`, ADR-0234), and the surroundings a tool runs in (`CsvkitToolEnvironment`). Part of the
csvkit port behind `snip csv`. `Common/` translates csvkit's `csvkit/cli.py` and `csvkit/exceptions.py`
(MIT, see `Snip.Csvkit.UnitLibrary/CLAUDE.md`) and uses `Snip.Csvkit.Agate` for the CSV dialect and reader.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Licence and attribution

This library translates CPython's `Lib/argparse.py`, `Lib/textwrap.py` and `Lib/_colorize.py`
(ADR-0077), and from `Lib/ntpath.py`, `Lib/glob.py` and `Lib/fnmatch.py` what `_expand_args` calls
(ADR-0175), and from `Objects/exceptions.c` and `PC/errmap.h` the exception and `errno` of a file that cannot be opened
(`Input/PythonOpenError`, ADR-0184 and ADR-0304), and from `Lib/gzip.py` how a `.gz` file is read
(`Input/Decompression/GzipFileDecoder`, ADR-0091), all at tag v3.14.11. CPython is under the **PSF License Version 2**, confirmed on
2026-12-17 from `LICENSE` at that tag ("PYTHON SOFTWARE FOUNDATION LICENSE VERSION 2"), which
permits preparing derivative works provided the PSF copyright notice is retained:

> Copyright (c) 2001 Python Software Foundation; All Rights Reserved.

Whatever ships this library carries that notice and a brief summary of the changes (a C#
translation of the parts csvkit uses).

The bzip2 and xz decoders behind `Input/Decompression/` are in `Shared/Decompression`, whose `Snip.Decompression.UnitLibrary/CLAUDE.md`
carries the notices of bzip2 and XZ Utils.

## Rules

- `Input/Decompression/` reads untrusted files: the decoders bound their own memory, and
  `DecompressedOutput`'s maximum bounds the text kept and so the work.
- The oracle is the v3.14.11 source (no Python runs in a lane, ADR-0015); every pinned text
  is a unit test that cites the source lines it was read from.
- Port only what a csvkit tool's parser uses (ADR-0077); add the rest of argparse when a tool
  needs it, with its own tests.
- `PythonText` holds the Python string behaviour messages depend on (`str`, `repr`, `int`,
  `strip`, `%`-formatting); keep Python's exact semantics there, not .NET's.
