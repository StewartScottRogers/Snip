# Snip.Csvkit.Arguments.UnitLibrary

CPython 3.14.11's `argparse` as csvkit's tools use it: parse a tool's arguments and print its
usage, help, version and errors byte for byte (`ArgumentParser`, in `Parsing/`); and csvkit 2.2.0's
`CSVKitUtility` common layer over it (`Common/`, ADR-0083): the common options and `override_flags`,
the reader and writer arguments, `-K`, `-n`, column identifiers, the exception handler and `_expand_args` (`WindowsArgumentExpansion/`, ADR-0175); and the
input layer (`Input/`, ADR-0091): the lazily opened input file, Python codecs, `repr` and whitespace
splitting, `.bz2` and `.xz` decompression (`Decompression/`), and the surroundings a tool runs in (`CsvkitToolEnvironment`). Part of the
csvkit port behind `snip csv`. `Common/` translates csvkit's `csvkit/cli.py` and `csvkit/exceptions.py`
(MIT, see `Snip.Csvkit.UnitLibrary/CLAUDE.md`) and uses `Snip.Csvkit.Agate` for the CSV dialect and reader.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Licence and attribution

This library translates CPython's `Lib/argparse.py`, `Lib/textwrap.py` and `Lib/_colorize.py`
(ADR-0077), and from `Lib/ntpath.py`, `Lib/glob.py` and `Lib/fnmatch.py` what `_expand_args` calls
(ADR-0175), and from `Objects/exceptions.c` and `PC/errmap.h` the exception and `errno` of a file that cannot be opened
(`Input/PythonOpenError`, ADR-0184), all at tag v3.14.11. CPython is under the **PSF License Version 2**, confirmed on
2026-12-17 from `LICENSE` at that tag ("PYTHON SOFTWARE FOUNDATION LICENSE VERSION 2"), which
permits preparing derivative works provided the PSF copyright notice is retained:

> Copyright (c) 2001 Python Software Foundation; All Rights Reserved.

Whatever ships this library carries that notice and a brief summary of the changes (a C#
translation of the parts csvkit uses).

`Input/Decompression/` follows libbz2 1.0.8's `decompress.c`, `bzlib.c` and `randtable.c` and liblzma 5.8.4's
decoders, rewritten in C#: an altered version, not the original software. liblzma is under 0BSD: "This software
includes code from XZ Utils <https://tukaani.org/xz/>." bzip2's licence asks that this notice is kept:

> This program, "bzip2", the associated library "libbzip2", and all documentation, are copyright (C)
> 1996-2019 Julian R Seward. All rights reserved.
>
> Redistribution and use in source and binary forms, with or without modification, are permitted provided
> that the following conditions are met:
>
> 1. Redistributions of source code must retain the above copyright notice, this list of conditions and the
>    following disclaimer.
> 2. The origin of this software must not be misrepresented; you must not claim that you wrote the original
>    software. If you use this software in a product, an acknowledgment in the product documentation would be
>    appreciated but is not required.
> 3. Altered source versions must be plainly marked as such, and must not be misrepresented as being the
>    original software.
> 4. The name of the author may not be used to endorse or promote products derived from this software without
>    specific prior written permission.
>
> THIS SOFTWARE IS PROVIDED BY THE AUTHOR ``AS IS'' AND ANY EXPRESS OR IMPLIED WARRANTIES, INCLUDING, BUT NOT
> LIMITED TO, THE IMPLIED WARRANTIES OF MERCHANTABILITY AND FITNESS FOR A PARTICULAR PURPOSE ARE DISCLAIMED. IN
> NO EVENT SHALL THE AUTHOR BE LIABLE FOR ANY DIRECT, INDIRECT, INCIDENTAL, SPECIAL, EXEMPLARY, OR CONSEQUENTIAL
> DAMAGES (INCLUDING, BUT NOT LIMITED TO, PROCUREMENT OF SUBSTITUTE GOODS OR SERVICES; LOSS OF USE, DATA, OR
> PROFITS; OR BUSINESS INTERRUPTION) HOWEVER CAUSED AND ON ANY THEORY OF LIABILITY, WHETHER IN CONTRACT, STRICT
> LIABILITY, OR TORT (INCLUDING NEGLIGENCE OR OTHERWISE) ARISING IN ANY WAY OUT OF THE USE OF THIS SOFTWARE, EVEN
> IF ADVISED OF THE POSSIBILITY OF SUCH DAMAGE.

## Rules

- `Input/Decompression/` reads untrusted files: never allocate by a size a file declares, and make every loop
  read input or write output, so `DecompressedOutput`'s maximum bounds the work.
- The oracle is the v3.14.11 source (no Python runs in a lane, ADR-0015); every pinned text
  is a unit test that cites the source lines it was read from.
- Port only what a csvkit tool's parser uses (ADR-0077); add the rest of argparse when a tool
  needs it, with its own tests.
- `PythonText` holds the Python string behaviour messages depend on (`str`, `repr`, `int`,
  `strip`, `%`-formatting); keep Python's exact semantics there, not .NET's.
