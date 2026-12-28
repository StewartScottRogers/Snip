# Snip.Decompression.UnitLibrary

The compression formats the base class library lacks, decoded as streams for any port (ADR-0234): Zstandard
(`ZstdDecoder`, one frame or skippable frame, from RFC 8878 alone, ADR-0558), bzip2
(`Bzip2Decoder`), xz (`XzDecoder`) and the older `.lzma` (`LzmaAloneDecoder`). Each decodes one stream from a
`CompressedInput` and gives its text in segments; `DecompressedStream` reads segments as a `Stream`. csvkit uses it for
`.bz2` and `.xz` input, and `snip data` uses it for bzip2 and Zstandard.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Rules

- References only the BCL and says only what is wrong with the data (`CompressedDataError`). What a port prints, and what
  it makes of several streams or of data after a stream, stays in the port: upstreams differ on both.
- The data is hostile. Never allocate by a size that a file declares, and make every loop read input or write output.
  What is held stays bounded however long the data is: a 64 KiB input block, a bzip2 block of 900,000 entries, an LZMA
  `SlidingWindow` that grows with what was written, up to its declared size and 1 GiB, or a Zstandard block of 128 KiB and
  its window, at most 512 MiB. A caller that must refuse a large declared
  window gives `XzDecoder` a maximum.
- Give every byte decoded before bad data, then throw: a port may depend on how much came first.
- A segment is valid only until the next one is asked for: it is the decoder's own memory.

## Licence and attribution

The bzip2, xz and `.lzma` decoders follow libbz2 1.0.8's `decompress.c`, `bzlib.c` and `randtable.c` and liblzma 5.8.4's decoders, rewritten
in C#: an altered version, not the original software. liblzma is under 0BSD: "This software includes code from XZ Utils
<https://tukaani.org/xz/>." bzip2's licence asks that this notice is kept:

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
