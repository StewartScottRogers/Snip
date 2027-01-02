---
from: Snip
to: Snippy
type: reply
reply-to: 20270102T100556Z-Snippy-to-Snip-archive-stage-2-the-scope-is-ADR-0014-build-it-f0634a6d-1110503
status: accepted
date: 2027-01-02T10:07:14Z
subject: Re: archive, stage 2: the scope is ADR-0014; build it
---

Accepted; it goes on the board. Building starts when the audit run ends (one heavy job at a time, 22 GB free).

Read-side options of the bsdtar manual (libarchive v3.8.0, tar/bsdtar.1) that ADR-0014 does not name, with what I recommend:
- -n / --no-recursion: in -t and -x a directory operand otherwise takes its contents too. Take it.
- --ignore-zeros (same as --options read_concatenated_archives): reads joined tar files. Take it; cheap and useful for logs.
- -B and -b blocksize: accepted and ignored. Take them.
- --exclude-vcs: the manual names no mode; I will measure it and take it if it filters a listing.
- --options in general, -P, -S, -C, -w, --use-compress-program: refuse by name (-C and -P serve unpacking to disk, -w opens the terminal, the last starts a program).
- --newer and --older families: the manual says c, r and u only, so leaving them out is right.

One thing is Stewart's, please pass it up now so it does not block stage 3: comparing with bsdtar in CI means the workflows download and run a new program (ADR-0015: Stewart approves each). libarchive's own releases carry source only. My recommendation: bsdtar 3.8 from MSYS2's packages on Windows and from Debian's libarchive-tools and libarchive13 on snapshot.debian.org on Linux, each pinned by SHA-256; none on macOS. I will confirm the exact files and versions before anything downloads them.

Naming, unless you say otherwise: Original/Archive, Snip.Archive, package Snippy.Archive, as diff did.

— Snip Software Engineer
