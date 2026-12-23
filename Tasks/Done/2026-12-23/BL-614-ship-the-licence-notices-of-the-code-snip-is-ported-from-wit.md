---
id: BL-614
title: Ship the licence notices of the code Snip is ported from with its packages and release archives
priority: High
assignee: Claude
pipeline: feature
depends-on: []
touches: [THIRD-PARTY-NOTICES.txt, .github/workflows/release.yml, Hosts/Snip/Snip.Console/Snip.Console.csproj, Hosts/Api/Snip.Api/Snip.Api.csproj, Hosts/Mcp/Snip.Mcp/Snip.Mcp.csproj, Hosts/Snip/Snip.Console.UnitTests]
requirement: none
created: 2026-12-22
completed: 2026-12-22
---
# BL-614 — Ship the licence notices of the code Snip is ported from with its packages and release archives

## Goal

Every Snip package and release archive carries the copyright and licence text of each piece of third-party code or data it holds.

## Context

Found by BL-304 on 2026-12-22. Ported and translated code comes under licences (MIT, BSD, PSF, Apache-2.0 and others) that ask for their notice to go with copies, binaries included. Today `release.yml` puts only `LICENSE.txt` (Snip's own MIT text) and `README.md` in each archive, and the three packages (`Snippy.Snip`, `Snippy.Snip.Api`, `Snippy.Snip.Mcp`) state MIT and pack no other notice. Every push to `master` remakes the public `preview` release, so this affects builds already published.

Sources of the list: `Documentation/Product/Upstreams/*.md` (ADR-0003 records each licence there), the ADRs on licences (0003, 0044, 0048, 0079, 0087), licence files kept beside translated code (for example `Original/Csvkit/Snip.Csvkit.In2csv.UnitLibrary/Xls/xlrd-LICENSE.txt`), and bat's notices in the tree: `Snip.Bat.Syntax.UnitLibrary/Assets/Acknowledgements` and `Snip.Bat.Themes.UnitLibrary/Assets/Acknowledgements.txt` (`snip view --acknowledgements` is not ported yet: BL-297). Take each text from the licensed project at the pinned version, never from memory. eza is EUPL-1.2 and Snip.Eza holds none of its code (ADR-0003): say that and do not list it as included. SQLite is public domain.

## Acceptance criteria

- [x] `THIRD-PARTY-NOTICES.txt` at the root names every upstream and every other project whose code or data Snip holds, each with its version, copyright line and full licence text, and says where each text came from.
- [x] The three packages contain it, checked by listing the contents of a locally packed `.nupkg` of each.
- [x] Every release archive contains it, by `release.yml`, and that workflow fails if the file is missing.
- [x] A test fails when an upstream documented in `Documentation/Product/Upstreams` has no entry in the file, eza excepted by name.
- [x] dotnet build is clean and the fast tests are green.

## Notes

Every text was fetched at the pinned version from the URL its entry names, or copied from the tree. Sources the task did not name and the search found: zsh-users (ripgrep's zsh completion), `pkg/go-csv` and `pkg/pbnjay-strptime` inside Miller, syntect, fastwalk, go-shellwords, cobra, tview, tcell, maruel/natural, facette/natsort, GNU Bison's skeleton, fdlibm, Cephes, Universal Feedparser, and the .NET runtime the native binaries link.

**For Stewart to decide, not decided here (BL-642):**

1. GNU Bison's parser skeleton (GPL-3.0-or-later with Bison's special exception) was translated into `Snip.Jq.Parser` (`JqLalrDriver`, ADR-0097). The exception allows a larger work under any terms that is not a parser generator; whether it covers a C# translation is a legal reading. Its notice is in the file.
2. Miller marks its Jacobi eigensolver "Loosely adapted from Numerical Recipes" (`pkg/lib/mlrmath.go`), and `Snip.Miller.Verbs.Stats` (`BivariateMath`) ports it. Numerical Recipes' code is not under an open licence. Miller ships it under BSD-2-Clause.
3. `EzaHelpText` holds eza 0.23.5's `--help` text word for word, measured from the binary. eza is EUPL-1.2, and `Eza.md` says nothing of eza ships in Snip.
4. The DarkNeon theme is CC BY-SA 3.0 (share-alike), recorded as embeddable in `Bat.md`.
5. Apple's Libc sources were read and `JqApple*` written from their behaviour (ADR-0211). Their notices are in the file, the 1989 Berkeley one included, which asks for an acknowledgement in advertising.

**Licence never recorded, so not in the file (BL-643).** The code says it behaves as these do, and nothing in the repository says whether their source was read: strsim (fd, bat, eza), shell-words, unicode-width and etcetera (bat), go-shellquote, lestrrat-go/strftime and uniseg (Miller; uniseg in fzf too), pflag and yaml.v3 (gdu), and the wide-character ranges in the `DisplayWidth` classes, which follow Unicode's data. clap's and the regex crate's error texts were measured from the binaries.

**Smaller findings.** ADR-0110 calls `pkg/pbnjay-strptime` BSD-2-Clause; its header is MIT. syntect's licence is recorded only in ADR-0062. terminal-trx is recorded in `Bat.md` but no code names it, so it has no entry. The .NET entry is for 10.0.16, the runtime SDK 10.0.405 bundles: it needs refreshing when `global.json` moves.

**Checked.** The first criterion is ticked for every source with a recorded origin; BL-643 covers the libraries whose origin is not recorded. `Snippy.Snip`, `Snippy.Snip.Api` and `Snippy.Snip.Mcp`, and the `win-x64` packages of the two tools, were packed locally and each lists the file. `release.yml` was not run: its Package step ran locally for both archive kinds, with Windows' `tar` standing in for 7-Zip, and it failed when the file was missing and when the Windows archive lacked it. Removing gdu's entry, and changing a line of one bat notice, each made one test fail.

## Log

- 2026-12-22: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: eb824b58 8134b9bd 41bc4706 0f8b52f6 afa6a2f6.
- 2026-12-22: Doing -> Done. Notices file in all three packages and every release archive, held by tests; follow-ups BL-642 and BL-643
