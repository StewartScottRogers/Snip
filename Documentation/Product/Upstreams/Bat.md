# bat (`snip view`)

Upstream: <https://github.com/sharkdp/bat>, pinned at v0.27.0 in `UpstreamVersions.json`.

## Licence

bat is dual-licensed, MIT or Apache-2.0 at the user's option, confirmed at tag v0.27.0 on
2026-12-17 (fetched with `gh api`) from:

- `NOTICE`: "Copyright (c) 2018-2021 bat-developers (https://github.com/sharkdp/bat). bat is made
  available under the terms of either the MIT License or the Apache License 2.0, at your option."
- `LICENSE-MIT`: "Copyright (c) 2018-2023 bat-developers (https://github.com/sharkdp/bat).",
  followed by the standard MIT permission and warranty text.
- `LICENSE-APACHE`: the Apache License, Version 2.0.
- `Cargo.toml`: `license = "MIT OR Apache-2.0"`.

GitHub's detection names only Apache-2.0 (it reads one licence file). Snip takes bat under the
MIT licence, the same licence as Snip's own code. The attribution this requires is in
`Original/Bat/Snip.Bat.UnitLibrary/CLAUDE.md`.

### Crates behind terminal colour-scheme detection

bat 0.27.0's `Cargo.lock` pins the crates `src/theme.rs` asks the terminal through. Their licences were
confirmed on 2026-12-22 (BL-295), before their source was read, from `Cargo.toml` (`license = "MIT OR
Apache-2.0"` in each), `license-mit.txt` and `license-apache.txt` in the packages crates.io serves, whose SHA-256
equals `Cargo.lock`'s checksum. Snip takes each under the **MIT** licence.

| Crate | Version | Copyright line in `license-mit.txt` |
| --- | --- | --- |
| `terminal-colorsaurus` | 1.0.3 | Copyright (c) 2024 Tau Gärtli |
| `xterm-color` | 1.0.2 | Copyright (c) 2024 Tau Gärtli |
| `terminal-trx` | 0.2.6 | Copyright (c) 2024 Tau |

### Crates behind --diagnostic and highlighting

Licences confirmed on 2026-12-22 (BL-297) from `Cargo.toml` and the licence file in the packages crates.io serves, whose SHA-256 equals
the checksum in bat 0.27.0's `Cargo.lock`; for the first three before their source was read. Snip takes each under the **MIT** licence. The texts
are in `Original/Bat/Snip.Bat.UnitLibrary/Assets/Crates`, with those of the table above.

| Crate | Version | `license` in `Cargo.toml` | Copyright line in its MIT licence |
| --- | --- | --- | --- |
| `bugreport` | 0.6.0 | MIT/Apache-2.0 | none; `Cargo.toml` names David Peter as author |
| `shell-escape` | 0.1.5 | MIT/Apache-2.0 | Copyright (c) 2014 The Rust Project Developers |
| `sysinfo` | 0.33.1 | MIT | Copyright (c) 2015 Guillaume Gomez |
| `syntect` (translated under ADR-0062) | 5.3.0 | MIT | Copyright (c) 2017 Tristan Hume, Keith Hall, Google Inc and other contributors |

### Crates behind options, the config file, directories and widths

Licences confirmed on 2026-12-23 (BL-643) from the licence file and `Cargo.toml` in the packages crates.io serves, whose SHA-256 equals
the checksum in bat 0.27.0's `Cargo.lock`. Snip takes each under the **MIT** licence, and `THIRD-PARTY-NOTICES.txt` holds the notice of each.

| Crate | Version | Licence and copyright line | Read at | Does Snip hold any of it? |
| --- | --- | --- | --- | --- |
| `strsim` | 0.11.1 | MIT, "Copyright (c) 2015 Danny Guo", "2016 Titus Wormer", "2018 Akash Kurdekar" | <https://static.crates.io/crates/strsim/strsim-0.11.1.crate> | Not known. `BatSimilarArgument.Jaro` follows its `generic_jaro` step for step; no record says whether the source was read. |
| `shell-words` | 1.1.1 | MIT/Apache-2.0, "Copyright (c) 2016 Tomasz Miąsko" | <https://static.crates.io/crates/shell-words/shell-words-1.1.1.crate> | Yes, by comparison: `BatShellWords` has the eight states of its `split`, under the same names and with the same transitions. |
| `unicode-width` | 0.2.2 | MIT OR Apache-2.0, "Copyright (c) 2015 The Rust Project Developers" | <https://static.crates.io/crates/unicode-width/unicode-width-0.2.2.crate> | None found: `DisplayWidth` is a list of ranges and .NET's character categories, the crate a packed lookup table. Where the list came from is not known. |
| `etcetera` | 0.11.0 | MIT OR Apache-2.0; its MIT text has no copyright line | <https://static.crates.io/crates/etcetera/etcetera-0.11.0.crate> | Not known. `BatDirectories` applies the one rule its `Xdg` strategy does (an absolute path in the variable, else the folder in the home directory), which the XDG specification also states; the code differs. |

`DisplayWidth`'s ranges follow Unicode's data: `Miller.md`, "Unicode's width data", records its licence.

`syntect` **5.2.0** is **MIT** too. ADR-0062 translated the parser from 5.2; ADR-0314 brought it to 5.3.0, which bat 0.27.0's `Cargo.lock` pins (the table above). The
`LICENSE.txt` of both was read on 2026-12-23 at <https://static.crates.io/crates/syntect/syntect-5.2.0.crate> and
<https://static.crates.io/crates/syntect/syntect-5.3.0.crate>, and they are the same file.

### Crates that expand wildcards on Windows

bat takes its arguments from the crate `wild`, which finds files with `glob`. Licences confirmed on 2026-12-24 (BL-956), before their source was
read, from `Cargo.toml` and the licence file in the packages crates.io serves, whose SHA-256 equals the checksum in bat 0.27.0's `Cargo.lock`. Snip
takes each under the **MIT** licence, and `THIRD-PARTY-NOTICES.txt` holds the notice of each.

| Crate | Version | Licence and copyright line | Read at |
| --- | --- | --- | --- |
| `wild` | 2.2.1 | Apache-2.0 OR MIT, "Copyright 2018 Kornel Lesiński" | <https://static.crates.io/crates/wild/wild-2.2.1.crate> |
| `glob` | 0.3.3 | MIT OR Apache-2.0, "Copyright (c) 2014 The Rust Project Developers" | <https://static.crates.io/crates/glob/glob-0.3.3.crate> |

### The crate behind the builtin pager

bat's `--pager=builtin` is the crate `minus`. Its licence was confirmed on 2026-12-27 (BL-554), before its source was read, from `Cargo.toml`
(`license = "MIT OR Apache-2.0"`), `LICENSE-MIT` and `LICENSE-APACHE` in the package crates.io serves, whose SHA-256 equals the checksum in
bat 0.27.0's `Cargo.lock`. Snip takes it under the **MIT** licence, and `THIRD-PARTY-NOTICES.txt` holds its notice.

| Crate | Version | Licence and copyright line | Read at |
| --- | --- | --- | --- |
| `minus` | 5.7.2 | MIT OR Apache-2.0; its MIT text has no copyright line, `Cargo.toml` names Arijit Dey as author | <https://static.crates.io/crates/minus/minus-5.7.2.crate> |

`crossterm`, `textwrap` and `regex`, which minus builds on, were not read.

### Bundled syntaxes and themes

bat's `assets/syntaxes` and `assets/themes` hold 94 Git submodules at v0.27.0 (`.gitmodules`):
Sublime Text syntax definitions and TextMate themes by third parties, each under its own licence,
plus `assets/patches` applied to some of them. bat ships their notices in
`assets/acknowledgements.bin`; `bat --acknowledgements` prints them (4,332 lines, measured). These
files are not covered by bat's licence. ADR-0044: each one is read or bundled only after its own
licence is recorded in the tables below.

The tables were measured on 2026-12-17 (BL-105, ADR-0048) from bat's tree at tag v0.27.0
(commit `a1a7917e6bdceb8ba0563254b339935df914c9db`): `.gitmodules` for each submodule's
repository, the tree's submodule entries for the commit v0.27.0 pins, and, for each submodule,
only its licence file at that commit (`gh api repos/<owner>/<repo>/contents/<file>?ref=<sha>`;
Zig's from Codeberg). Where a repository has no licence file, its README's licence statement was
read and is quoted. No syntax or theme content was read.

- **Embed** is `yes` when the licence allows redistribution with attribution (MIT, BSD,
  Apache-2.0, Unlicense, WTFPL, Sublime HQ's permissive notice); the import task
  copies the licence text into Snip's acknowledgements.
- **Embed** is `no` when no licence was found: with no licence, all rights are reserved and
  nothing may be redistributed. ADR-0044: such an asset is left out and listed in
  `KnownDifferences.txt`. It is also `no` for DarkNeon, under CC BY-SA 3.0, a share-alike licence:
  it was embedded until 2026-12-23 and then removed (ADR-0270, ADR-0271).
- `01_Packages` (sublimehq/Packages) is one submodule holding most of bat's syntaxes. Its
  `LICENSE` covers every file except those with their own licence text or a `-license` file
  beside them; the syntax import task records each such exception it finds as a row of its own.
- **Files in bat's own tree** (`assets/syntaxes/02_Extra/*.sublime-syntax`,
  `assets/themes/*.tmTheme`) have no licence file of their own. A file with the same name as a
  `02_Extra` submodule is bat's `.sublime-syntax` conversion of that submodule's grammar and takes
  that submodule's licence (`TypsecriptReact` from `TypeScript`, `wgsl` from `vscode-wgsl`). Every
  other file was written for bat (its commit history in bat adds it directly) and is bat's, under
  MIT OR Apache-2.0, unless the import task finds a licence notice in the file's own header.
- **Patches** (`assets/patches/*.patch`, 18 files) are bat's own, under MIT OR Apache-2.0; a patch
  does not change the licence of the asset it applies to. `TodoTxt.sublime-syntax.patch` applies
  to `TodoTxt`, which may not be embedded, so it is not needed.

Summary: of 131 syntax rows (80 submodules, 51 files in bat's tree), 117 may be embedded and 14
may not (10 submodules with no licence and the 4 in-tree conversions of them; the three
"01_Packages exception" rows BL-136 added are parts of the 01_Packages row and not counted); of 17 theme rows
(14 submodules, 3 files in bat's tree), all but DarkNeon are embedded.

#### Syntaxes

| Asset | Path at v0.27.0 | Source repository | Pinned commit | Licence (file) | Embed |
|---|---|---|---|---|---|
| 01_Packages | `assets/syntaxes/01_Packages` | <https://github.com/sublimehq/Packages> | `759d6eed9b4beed87e602a23303a121c3a6c2fb3` | Sublime HQ permissive notice ("Permission to copy, use, modify, sell and distribute this software is granted"), except files with their own licence or a `-license` file beside them (`LICENSE`) | yes |
| 01_Packages exception: Rust | `assets/syntaxes/01_Packages/Rust` | <https://github.com/sublimehq/Packages> | `759d6eed9b4beed87e602a23303a121c3a6c2fb3` | MIT (`Rust/LICENSE.txt`, found by the import, BL-136) | yes |
| 01_Packages exception: C# | `assets/syntaxes/01_Packages/C#/C#.sublime-syntax` | <https://github.com/sublimehq/Packages> | `759d6eed9b4beed87e602a23303a121c3a6c2fb3` | MIT (the file's own header, found by the import, BL-136) | yes |
| 01_Packages exception: YAML | `assets/syntaxes/01_Packages/YAML/YAML.sublime-syntax` | <https://github.com/sublimehq/Packages> | `759d6eed9b4beed87e602a23303a121c3a6c2fb3` | MIT (the file's own header, found by the import, BL-136) | yes |
| AWK | `assets/syntaxes/02_Extra/AWK` | <https://github.com/JohnNilsson/awk-sublime> | `e23926eca1b6a0bd0b572b7191aead9f77c748d1` | MIT (`LICENSE`) | yes |
| Ada | `assets/syntaxes/02_Extra/Ada` | <https://github.com/AldanTanneo/ada-sublime-syntax> | `3f17c2363e10cbfe9c66c4c56953c5aaf48d4448` | MIT (`LICENSE`) | yes |
| Apache | `assets/syntaxes/02_Extra/Apache` | <https://github.com/colinta/ApacheConf.tmLanguage> | `c438c352db7dd59c7bc0849134b1bab9b338a36e` | BSD-2-Clause (`LICENSE`) | yes |
| AsciiDoc | `assets/syntaxes/02_Extra/AsciiDoc` | <https://github.com/asciidoctor/sublimetext-asciidoc> | `e316a0a85c67c3edb73a46fc3a3ec4a9dfbbba40` | MIT (`LICENSE`) | yes |
| Assembly_(ARM) | `assets/syntaxes/02_Extra/Assembly_(ARM)` | <https://github.com/tvi/Sublime-ARM-Assembly> | `08f33d80ded128a708d83017148dba52ebdfb04a` | None found (no licence file, no licence statement in a README) | no: no licence file, so all rights reserved |
| CFML | `assets/syntaxes/02_Extra/CFML` | <https://github.com/jcberquist/sublimetext-cfml> | `b91c44a32e251c20c6359a8d9232287e1b408e6c` | MIT (`LICENSE.md`) | yes |
| CMake | `assets/syntaxes/02_Extra/CMake` | <https://github.com/zyxar/Sublime-CMakeLists> | `2560a080b3b7dcdb05e17ee85b2171776e84b8c1` | MIT (`LICENSE`) | yes |
| COBOL | `assets/syntaxes/02_Extra/COBOL` | <https://github.com/adukhan99/sublime_cobol> | `27825ee0220fb7fee73617f7404d4d214dc71b8f` | BSD-2-Clause (`LICENSE`) | yes |
| CUE | `assets/syntaxes/02_Extra/CUE` | <https://github.com/cue-lang/vscode-cue> | `16796709f36cd11a580ac64d05a0ce061418d629` | MIT (`LICENSE`) | yes |
| Caddy | `assets/syntaxes/02_Extra/Caddy` | <https://github.com/caddyserver/sublimetext> | `cd7d132da38291b632995f84ae1e920458943b18` | Apache-2.0 (`LICENSE`) | yes |
| CoffeeScript | `assets/syntaxes/02_Extra/CoffeeScript` | <https://github.com/sustained/CoffeeScript-Sublime-Plugin> | `e08f9b8cdfc84e0456ae63dca7aaefb94bf06e24` | MIT (`LICENSE`) | yes |
| Crontab | `assets/syntaxes/02_Extra/Crontab` | <https://github.com/michaelblyons/SublimeSyntax-Crontab> | `54f1fa7ff0c9d18aea3790555dba6e533ce3749b` | MIT (`LICENSE`) | yes |
| Crystal | `assets/syntaxes/02_Extra/Crystal` | <https://github.com/crystal-lang-tools/sublime-crystal> | `eb63666f35c259733d4c7fcec9adbd82e5a91dda` | Apache-2.0 (`LICENSE`) | yes |
| Dart | `assets/syntaxes/02_Extra/Dart` | <https://github.com/elMuso/Dartlight> | `2734901b014191f5a7f71c3f48678adf31239098` | MIT (`LICENSE`) | yes |
| Docker | `assets/syntaxes/02_Extra/Docker` | <https://github.com/asbjornenge/Docker.tmbundle> | `0f6b7bc87acf684f7b0790fd480731ffb4615b87` | MIT (`LICENSE`) | yes |
| DotENV | `assets/syntaxes/02_Extra/DotENV` | <https://github.com/zaynali53/DotENV> | `58201ba2abbbe6a12b2f6d0595efea3b388c1e38` | MIT (`LICENSE`) | yes |
| Elixir | `assets/syntaxes/02_Extra/Elixir` | <https://github.com/princemaple/elixir-sublime-syntax> | `4fb01891dd17434dde42887bc821917a30f4e010` | MIT (`LICENSE`) | yes |
| Elm | `assets/syntaxes/02_Extra/Elm` | <https://github.com/elm-community/SublimeElmLanguageSupport> | `e266d279c8074aa342f106554cfa87ebe839a782` | MIT (`LICENSE`) | yes |
| Email | `assets/syntaxes/02_Extra/Email` | <https://github.com/mariozaizar/email.sublime-syntax> | `e89d09d440f342b753a490918f2c9777c64836b3` | MIT (`LICENSE.md`) | yes |
| FSharp | `assets/syntaxes/02_Extra/FSharp` | <https://github.com/hoest/sublimetext-fsharp> | `9e4645c6085871d6fe4ae8dbcbafe93cb155b074` | None found (no licence file, no licence statement in a README) | no: no licence file, so all rights reserved |
| Fish | `assets/syntaxes/02_Extra/Fish` | <https://github.com/Phidica/sublime-fish> | `ef510fd7592186d3c7f6aa066986c047ec29fe81` | MIT (`LICENSE`) | yes |
| Fortran | `assets/syntaxes/02_Extra/Fortran` | <https://github.com/315234/SublimeFortran> | `dcf4f24f1cecd9eebf6b1eb388e4f5db671a7b08` | None found (no licence file, no licence statement in a README) | no: no licence file, so all rights reserved |
| GDScript-sublime | `assets/syntaxes/02_Extra/GDScript-sublime` | <https://github.com/beefsack/GDScript-sublime> | `96f5dcf29728aa987123321e2544330eed991a3e` | MIT (`LICENSE.txt`) | yes |
| GLSL | `assets/syntaxes/02_Extra/GLSL` | <https://github.com/euler0/sublime-glsl> | `59a5f8a3120358657cefdc4b830b4a883ebfbf77` | Unlicense (`LICENSE`) | yes |
| Gomod | `assets/syntaxes/02_Extra/Gomod` | <https://github.com/mitranim/sublime-gomod> | `e0200f024a394d6e7d6b7b37a070bb8ef324b19b` | WTFPL (stated in readme.md; no licence file) | yes |
| GraphQL | `assets/syntaxes/02_Extra/GraphQL` | <https://github.com/dncrews/GraphQL-SublimeText3> | `9b6f6d0a86d7e7ef1d44490b107472af7fb4ffaf` | WTFPL-2 (`LICENSE`) | yes |
| Groff | `assets/syntaxes/02_Extra/Groff` | <https://github.com/carsonoid/sublime_man_page_support> | `651091c7e266e05c0a529b137b6efd43d717894c` | MIT (`LICENSE`) | yes |
| HTML_(Twig) | `assets/syntaxes/02_Extra/HTML_(Twig)` | <https://github.com/Anomareh/PHP-Twig.tmbundle> | `aedf955eba9753554815b2cbef5e072415e42068` | BSD-3-Clause (`LICENSE`) | yes |
| INI | `assets/syntaxes/02_Extra/INI` | <https://github.com/clintberry/sublime-text-2-ini> | `8dd3e316ada5cc8bffd3982bc2a9384345729f34` | None found (no licence file, no licence statement in a README) | no: no licence file, so all rights reserved |
| Idris2 | `assets/syntaxes/02_Extra/Idris2` | <https://github.com/buzden/sublime-syntax-idris2> | `4d8eb35a38254d422030e77b4933530008dd3c6e` | Apache-2.0 (`LICENSE`, `NOTICE`) | yes |
| JavaScript_(Babel) | `assets/syntaxes/02_Extra/JavaScript_(Babel)` | <https://github.com/babel/babel-sublime> | `f4579f9107996c16208466248a85dc2296083a5f` | MIT (`LICENSE`) | yes |
| Jinja2 | `assets/syntaxes/02_Extra/Jinja2` | <https://github.com/ltrzesniewski/sublime-jinja2> | `e572427f6ac5f71fa2b9cf93e976a99bff4a3e94` | None found (no licence file, no licence statement in a README) | no: no licence file, so all rights reserved |
| Jsonnet | `assets/syntaxes/02_Extra/Jsonnet` | <https://github.com/gburiola/sublime-jsonnet-syntax> | `56ac0e6854ad75b26961bee82896af7a61c6a40e` | Apache-2.0 (`LICENSE`) | yes |
| Julia | `assets/syntaxes/02_Extra/Julia` | <https://github.com/JuliaEditorSupport/Julia-sublime> | `3366b10be91aaab7a61ae0bc0a5af5cc375e58d1` | MIT (`LICENSE`) | yes |
| Kotlin | `assets/syntaxes/02_Extra/Kotlin` | <https://github.com/guille/sublime-kotlin> | `8c44d40c94610bd2cbe8a9d6b9c33cf478e6cabb` | Unlicense (`LICENSE.md`) | yes |
| LESS | `assets/syntaxes/02_Extra/LESS` | <https://github.com/danro/LESS-sublime> | `d076a4dd416bcdb155bacf90cda72f7bf1c8abbb` | None found (no licence file, no licence statement in a README) | no: no licence file, so all rights reserved |
| LLVM | `assets/syntaxes/02_Extra/LLVM` | <https://github.com/ioncodes/LLVM.tmBundle> | `274126faa9febfb649981cc97ecd499fcd7f5b90` | MIT (`LICENSE.txt`) | yes |
| Lean | `assets/syntaxes/02_Extra/Lean` | <https://github.com/leanprover/vscode-lean4> | `514362b5c7fdcd7c43562d833fb94ff973d1da29` | Apache-2.0 (`LICENSE`) | yes |
| MediaWiki | `assets/syntaxes/02_Extra/MediaWiki` | <https://github.com/tosher/Mediawiker> | `5dceaa9dd9af0d2266f1c9e45966d8a610226213` | MIT (`license.md`) | yes |
| NSIS | `assets/syntaxes/02_Extra/NSIS` | <https://github.com/SublimeText/NSIS> | `619a65a04efbf343bdfcde875700675b9b273368` | Apache-2.0 (`LICENSE`) | yes |
| Nginx | `assets/syntaxes/02_Extra/Nginx` | <https://github.com/SublimeText/nginx> | `65f5a63c0d1760c5db2264e50e3b14a7a4567cc0` | MIT (`LICENSE.md`) | yes |
| Ninja | `assets/syntaxes/02_Extra/Ninja` | <https://github.com/pope/SublimeNinja> | `25830aaec9316b7fca6600000535214164525d7a` | MIT (`LICENSE`) | yes |
| Nix | `assets/syntaxes/02_Extra/Nix` | <https://github.com/wmertens/sublime-nix> | `48c497c709c66a2fb118c534a8de8e4e1c4c401d` | MIT (`LICENSE`) | yes |
| Org_mode | `assets/syntaxes/02_Extra/Org_mode` | <https://github.com/jezcope/Org.tmbundle> | `bb6e5d848151135ab8f87bdcb997437b2308718a` | BSD-2-Clause (`LICENSE`) | yes |
| PowerShell | `assets/syntaxes/02_Extra/PowerShell` | <https://github.com/PowerShell/EditorSyntax> | `a08b55bf1146c210f58e844be53c2aa78fd5e610` | MIT (`LICENSE`) | yes |
| Protobuf | `assets/syntaxes/02_Extra/Protobuf` | <https://github.com/VcamX/protobuf-syntax-highlighting> | `1365331580b0e4bb86f74d0c599dccc87e7bdacb` | MIT (`LICENSE`) | yes |
| Puppet | `assets/syntaxes/02_Extra/Puppet` | <https://github.com/russCloak/SublimePuppet> | `2a224343d2151b2896b6d9c48343919c06d1e695` | MIT (`LICENSE`) | yes |
| PureScript | `assets/syntaxes/02_Extra/PureScript` | <https://github.com/tellnobody1/sublime-purescript-syntax> | `1773f4fddb08560d6bcb354901088e61e9ea0908` | MIT (`LICENSE`, `NOTICE`) | yes |
| QML | `assets/syntaxes/02_Extra/QML` | <https://github.com/skozlovf/Sublime-QML> | `e3e058a21f3c44d64ef5eda93925ee84169b62ec` | MIT (`LICENSE`) | yes |
| Racket | `assets/syntaxes/02_Extra/Racket` | <https://github.com/follesoe/sublime-racket> | `7df4479c079768edd994b20052761152e277af21` | None found (no licence file, no licence statement in a README) | no: no licence file, so all rights reserved |
| Robot | `assets/syntaxes/02_Extra/Robot` | <https://github.com/andriyko/sublime-robot-framework-assistant> | `fcd3323b5631d4abe61e8e8c728d0f4329640a64` | MIT (`LICENSE`) | yes |
| SCSS_Sass | `assets/syntaxes/02_Extra/SCSS_Sass` | <https://github.com/braver/SublimeSass> | `d3d94046409db6fbbc9d51dea52b589ecc9d3d48` | MIT (`LICENSE`) | yes |
| SLS | `assets/syntaxes/02_Extra/SLS` | <https://github.com/saltstack/sublime-text> | `f8a8cf90b1185acb63127dfdfe53379a6a16c0fd` | Apache-2.0 (`LICENSE`) | yes |
| Slim | `assets/syntaxes/02_Extra/Slim` | <https://github.com/slim-template/ruby-slim.tmbundle> | `cad02689b6c6e03d67dab8eaadb22cf0fd3b436b` | MIT (`LICENSE`) | yes |
| SmartVHDL | `assets/syntaxes/02_Extra/SmartVHDL` | <https://github.com/TheClams/SmartVHDL> | `b45507ddc8a417b84872a1f28388f9650851fca5` | Apache-2.0 (`LICENSE`) | yes |
| Strace | `assets/syntaxes/02_Extra/Strace` | <https://github.com/djuretic/SublimeStrace> | `3ec51e0bca39bf60cab7f96cecfc5d003c3ea59b` | MIT (stated in README.md; no licence file) | yes |
| Stylus | `assets/syntaxes/02_Extra/Stylus` | <https://github.com/billymoon/Stylus> | `30908e3b5757d6cab4bf2ce660ef89b0c614cf62` | MIT (`LICENSE`) | yes |
| SublimeEthereum | `assets/syntaxes/02_Extra/SublimeEthereum` | <https://github.com/davidhq/SublimeEthereum> | `b60e0a3e00e68263fcf35ba1a2e0bd0f6e3544f9` | MIT (`LICENSE`) | yes |
| SublimeJQ | `assets/syntaxes/02_Extra/SublimeJQ` | <https://github.com/zogwarg/SublimeJQ> | `84770c52bd0d6cea73bd41299a2770ee931320bc` | MIT (`LICENCE`) | yes |
| Svelte | `assets/syntaxes/02_Extra/Svelte` | <https://github.com/corneliusio/svelte-sublime> | `c71f1290b061c79c027b5eb002ed06aa6d874ffe` | MIT (`LICENSE`) | yes |
| Swift | `assets/syntaxes/02_Extra/Swift` | <https://github.com/quiqueg/Swift-Sublime-Package> | `fef17119ceef28a3c4b8cf72268d6192b595365d` | MIT (`LICENSE`) | yes |
| SystemVerilog | `assets/syntaxes/02_Extra/SystemVerilog` | <https://github.com/TheClams/SystemVerilog> | `b340f1c7f6a38d4da9f77be5abd6d455e5da7641` | Apache-2.0 (`LICENSE`) | yes |
| TOML | `assets/syntaxes/02_Extra/TOML` | <https://github.com/jasonwilliams/sublime_toml_highlighting> | `f5a57e8bff694a4e6c52a491dae579aabc7427cf` | MIT (`LICENSE`) | yes |
| Terraform | `assets/syntaxes/02_Extra/Terraform` | <https://github.com/alexlouden/Terraform.tmLanguage> | `54d8350c3c5929c921ea7561c932aa15e7d96c48` | MIT (`LICENSE`) | yes |
| TodoTxt | `assets/syntaxes/02_Extra/TodoTxt` | <https://github.com/dertuxmalwieder/SublimeTodoTxt> | `071a004217f981152c78dc7a530536374a753d98` | None found (no licence file, no licence statement in a README) | no: no licence file, so all rights reserved |
| TypeScript | `assets/syntaxes/02_Extra/TypeScript` | <https://github.com/Microsoft/TypeScript-Sublime-Plugin> | `ba45efd058df5111837e30fb9598cfc8cbd51095` | Apache-2.0 (`LICENSE`) | yes |
| Verilog | `assets/syntaxes/02_Extra/Verilog` | <https://github.com/pro711/sublime-verilog> | `532e87c1b40114be14ccfe382a141247daa54be4` | None found (no licence file, no licence statement in a README) | no: no licence file, so all rights reserved |
| VimL | `assets/syntaxes/02_Extra/VimL` | <https://github.com/SalGnt/Sublime-VimL> | `fe5bf5ea7055b35035438c64d822aae1f1dfdb41` | MIT (`LICENSE`) | yes |
| Vue | `assets/syntaxes/02_Extra/Vue` | <https://github.com/vuejs/vue-syntax-highlight> | `6eb71bc6bba5e6a284b6d1d3154484da6f366e21` | MIT (`LICENSE`) | yes |
| Zig | `assets/syntaxes/02_Extra/Zig` | <https://codeberg.org/ziglang/sublime-zig-language> | `c16d871ccccb3749f5a4b824f3fd44b143114565` | MIT (Expat) (`LICENSE`) | yes |
| cmd-help | `assets/syntaxes/02_Extra/cmd-help` | <https://github.com/victor-gp/cmd-help-sublime-syntax> | `2757ac168123de230cd4374d6a44e0db9cd10f4c` | MIT (`LICENSE.txt`) | yes |
| gnuplot | `assets/syntaxes/02_Extra/gnuplot` | <https://github.com/hesstobi/sublime_gnuplot> | `04743470ff90237ba3fb34ccf77c2d256d611262` | MIT (`LICENSE`) | yes |
| hosts | `assets/syntaxes/02_Extra/hosts` | <https://github.com/tijn/hosts.tmLanguage> | `60ed92c472dc6038a13a38d033bba6bc64fd6913` | MIT (`LICENSE`) | yes |
| http-request-response | `assets/syntaxes/02_Extra/http-request-response` | <https://github.com/keith-hall/http-request-response-syntax> | `93b93261bcd8b4fbb38d7e92d3cf3734f0814e31` | MIT (`LICENSE`) | yes |
| ssh-config | `assets/syntaxes/02_Extra/ssh-config` | <https://github.com/robballou/sublimetext-sshconfig> | `bf49e9181c6bf992a86beb133144d2651e826ddc` | None found (no licence file, no licence statement in a README) | no: no licence file, so all rights reserved |
| sublime-odin | `assets/syntaxes/02_Extra/sublime-odin` | <https://github.com/odin-lang/sublime-odin> | `5d6a0ed41e41ec3709ec74f40686dc3761d6596e` | MIT (`LICENSE`) | yes |
| typst-syntax-highlight | `assets/syntaxes/02_Extra/typst-syntax-highlight` | <https://github.com/hyrious/typst-syntax-highlight> | `5f71d12fa129165bbe51aa867292555cdff6eb75` | MIT (`LICENSE.txt`) | yes |
| varlink | `assets/syntaxes/02_Extra/varlink` | <https://github.com/varlink/syntax-highlight-varlink> | `04f30d4b831232ea23ffceb5b2da61e12dae5db6` | MIT (`LICENSE`) | yes |
| vscode-wgsl | `assets/syntaxes/02_Extra/vscode-wgsl` | <https://github.com/PolyMeilex/vscode-wgsl> | `a285c38f74eba2eb5c5a06be8d95b9f581338509` | MIT (`LICENSE`) | yes |
| Apache | `assets/syntaxes/02_Extra/Apache.sublime-syntax` | <https://github.com/sharkdp/bat> | `a1a7917e6bdceb8ba0563254b339935df914c9db` (v0.27.0) | Converted from submodule `Apache`: BSD-2-Clause (`LICENSE`) | yes |
| AsciiDoc | `assets/syntaxes/02_Extra/AsciiDoc.sublime-syntax` | <https://github.com/sharkdp/bat> | `a1a7917e6bdceb8ba0563254b339935df914c9db` (v0.27.0) | Converted from submodule `AsciiDoc`: MIT (`LICENSE`) | yes |
| Assembly (ARM) | `assets/syntaxes/02_Extra/Assembly (ARM).sublime-syntax` | <https://github.com/sharkdp/bat> | `a1a7917e6bdceb8ba0563254b339935df914c9db` (v0.27.0) | Converted from submodule `Assembly_(ARM)`: None found (no licence file, no licence statement in a README) | no: converted from `Assembly_(ARM)`, which has no licence file |
| Assembly (x86_64) | `assets/syntaxes/02_Extra/Assembly (x86_64).sublime-syntax` | <https://github.com/sharkdp/bat> | `a1a7917e6bdceb8ba0563254b339935df914c9db` (v0.27.0) | bat's own (MIT OR Apache-2.0); no licence file of its own | yes |
| CSV-comma | `assets/syntaxes/02_Extra/CSV/CSV-comma.sublime-syntax` | <https://github.com/sharkdp/bat> | `a1a7917e6bdceb8ba0563254b339935df914c9db` (v0.27.0) | bat's own (MIT OR Apache-2.0); no licence file of its own | yes |
| CSV-pipe | `assets/syntaxes/02_Extra/CSV/CSV-pipe.sublime-syntax` | <https://github.com/sharkdp/bat> | `a1a7917e6bdceb8ba0563254b339935df914c9db` (v0.27.0) | bat's own (MIT OR Apache-2.0); no licence file of its own | yes |
| CSV-semi-colon | `assets/syntaxes/02_Extra/CSV/CSV-semi-colon.sublime-syntax` | <https://github.com/sharkdp/bat> | `a1a7917e6bdceb8ba0563254b339935df914c9db` (v0.27.0) | bat's own (MIT OR Apache-2.0); no licence file of its own | yes |
| CSV | `assets/syntaxes/02_Extra/CSV/CSV.sublime-syntax` | <https://github.com/sharkdp/bat> | `a1a7917e6bdceb8ba0563254b339935df914c9db` (v0.27.0) | bat's own (MIT OR Apache-2.0); no licence file of its own | yes |
| TSV | `assets/syntaxes/02_Extra/CSV/TSV.sublime-syntax` | <https://github.com/sharkdp/bat> | `a1a7917e6bdceb8ba0563254b339935df914c9db` (v0.27.0) | bat's own (MIT OR Apache-2.0); no licence file of its own | yes |
| CUE | `assets/syntaxes/02_Extra/CUE.sublime-syntax` | <https://github.com/sharkdp/bat> | `a1a7917e6bdceb8ba0563254b339935df914c9db` (v0.27.0) | Converted from submodule `CUE`: MIT (`LICENSE`) | yes |
| Cabal | `assets/syntaxes/02_Extra/Cabal.sublime-syntax` | <https://github.com/sharkdp/bat> | `a1a7917e6bdceb8ba0563254b339935df914c9db` (v0.27.0) | bat's own (MIT OR Apache-2.0); no licence file of its own | yes |
| CoffeeScript | `assets/syntaxes/02_Extra/CoffeeScript.sublime-syntax` | <https://github.com/sharkdp/bat> | `a1a7917e6bdceb8ba0563254b339935df914c9db` (v0.27.0) | Converted from submodule `CoffeeScript`: MIT (`LICENSE`) | yes |
| CpuInfo | `assets/syntaxes/02_Extra/CpuInfo.sublime-syntax` | <https://github.com/sharkdp/bat> | `a1a7917e6bdceb8ba0563254b339935df914c9db` (v0.27.0) | bat's own (MIT OR Apache-2.0); no licence file of its own | yes |
| Crystal | `assets/syntaxes/02_Extra/Crystal.sublime-syntax` | <https://github.com/sharkdp/bat> | `a1a7917e6bdceb8ba0563254b339935df914c9db` (v0.27.0) | Converted from submodule `Crystal`: Apache-2.0 (`LICENSE`) | yes |
| Dart | `assets/syntaxes/02_Extra/Dart.sublime-syntax` | <https://github.com/sharkdp/bat> | `a1a7917e6bdceb8ba0563254b339935df914c9db` (v0.27.0) | Converted from submodule `Dart`: MIT (`LICENSE`) | yes |
| DotENV | `assets/syntaxes/02_Extra/DotENV.sublime-syntax` | <https://github.com/sharkdp/bat> | `a1a7917e6bdceb8ba0563254b339935df914c9db` (v0.27.0) | Converted from submodule `DotENV`: MIT (`LICENSE`) | yes |
| Fstab | `assets/syntaxes/02_Extra/Fstab.sublime-syntax` | <https://github.com/sharkdp/bat> | `a1a7917e6bdceb8ba0563254b339935df914c9db` (v0.27.0) | bat's own (MIT OR Apache-2.0); no licence file of its own | yes |
| Group | `assets/syntaxes/02_Extra/Group.sublime-syntax` | <https://github.com/sharkdp/bat> | `a1a7917e6bdceb8ba0563254b339935df914c9db` (v0.27.0) | bat's own (MIT OR Apache-2.0); no licence file of its own | yes |
| HTML (Twig) | `assets/syntaxes/02_Extra/HTML (Twig).sublime-syntax` | <https://github.com/sharkdp/bat> | `a1a7917e6bdceb8ba0563254b339935df914c9db` (v0.27.0) | Converted from submodule `HTML_(Twig)`: BSD-3-Clause (`LICENSE`) | yes |
| INI | `assets/syntaxes/02_Extra/INI.sublime-syntax` | <https://github.com/sharkdp/bat> | `a1a7917e6bdceb8ba0563254b339935df914c9db` (v0.27.0) | Converted from submodule `INI`: None found (no licence file, no licence statement in a README) | no: converted from `INI`, which has no licence file |
| JavaScript (Babel) | `assets/syntaxes/02_Extra/JavaScript (Babel).sublime-syntax` | <https://github.com/sharkdp/bat> | `a1a7917e6bdceb8ba0563254b339935df914c9db` (v0.27.0) | Converted from submodule `JavaScript_(Babel)`: MIT (`LICENSE`) | yes |
| Lean | `assets/syntaxes/02_Extra/Lean.sublime-syntax` | <https://github.com/sharkdp/bat> | `a1a7917e6bdceb8ba0563254b339935df914c9db` (v0.27.0) | Converted from submodule `Lean`: Apache-2.0 (`LICENSE`) | yes |
| LiveScript | `assets/syntaxes/02_Extra/LiveScript.sublime-syntax` | <https://github.com/sharkdp/bat> | `a1a7917e6bdceb8ba0563254b339935df914c9db` (v0.27.0) | bat's own (MIT OR Apache-2.0); no licence file of its own | yes |
| Manpage | `assets/syntaxes/02_Extra/Manpage.sublime-syntax` | <https://github.com/sharkdp/bat> | `a1a7917e6bdceb8ba0563254b339935df914c9db` (v0.27.0) | bat's own (MIT OR Apache-2.0); no licence file of its own | yes |
| MemInfo | `assets/syntaxes/02_Extra/MemInfo.sublime-syntax` | <https://github.com/sharkdp/bat> | `a1a7917e6bdceb8ba0563254b339935df914c9db` (v0.27.0) | bat's own (MIT OR Apache-2.0); no licence file of its own | yes |
| Nim | `assets/syntaxes/02_Extra/Nim.sublime-syntax` | <https://github.com/sharkdp/bat> | `a1a7917e6bdceb8ba0563254b339935df914c9db` (v0.27.0) | bat's own (MIT OR Apache-2.0); no licence file of its own | yes |
| Ninja | `assets/syntaxes/02_Extra/Ninja.sublime-syntax` | <https://github.com/sharkdp/bat> | `a1a7917e6bdceb8ba0563254b339935df914c9db` (v0.27.0) | Converted from submodule `Ninja`: MIT (`LICENSE`) | yes |
| Nix | `assets/syntaxes/02_Extra/Nix.sublime-syntax` | <https://github.com/sharkdp/bat> | `a1a7917e6bdceb8ba0563254b339935df914c9db` (v0.27.0) | Converted from submodule `Nix`: MIT (`LICENSE`) | yes |
| Org mode | `assets/syntaxes/02_Extra/Org mode.sublime-syntax` | <https://github.com/sharkdp/bat> | `a1a7917e6bdceb8ba0563254b339935df914c9db` (v0.27.0) | Converted from submodule `Org_mode`: BSD-2-Clause (`LICENSE`) | yes |
| Passwd | `assets/syntaxes/02_Extra/Passwd.sublime-syntax` | <https://github.com/sharkdp/bat> | `a1a7917e6bdceb8ba0563254b339935df914c9db` (v0.27.0) | bat's own (MIT OR Apache-2.0); no licence file of its own | yes |
| PowerShell | `assets/syntaxes/02_Extra/PowerShell.sublime-syntax` | <https://github.com/sharkdp/bat> | `a1a7917e6bdceb8ba0563254b339935df914c9db` (v0.27.0) | Converted from submodule `PowerShell`: MIT (`LICENSE`) | yes |
| QML | `assets/syntaxes/02_Extra/QML.sublime-syntax` | <https://github.com/sharkdp/bat> | `a1a7917e6bdceb8ba0563254b339935df914c9db` (v0.27.0) | Converted from submodule `QML`: MIT (`LICENSE`) | yes |
| Racket | `assets/syntaxes/02_Extra/Racket.sublime-syntax` | <https://github.com/sharkdp/bat> | `a1a7917e6bdceb8ba0563254b339935df914c9db` (v0.27.0) | Converted from submodule `Racket`: None found (no licence file, no licence statement in a README) | no: converted from `Racket`, which has no licence file |
| Rego | `assets/syntaxes/02_Extra/Rego.sublime-syntax` | <https://github.com/sharkdp/bat> | `a1a7917e6bdceb8ba0563254b339935df914c9db` (v0.27.0) | bat's own (MIT OR Apache-2.0); no licence file of its own | yes |
| Requirementstxt | `assets/syntaxes/02_Extra/Requirementstxt.sublime-syntax` | <https://github.com/sharkdp/bat> | `a1a7917e6bdceb8ba0563254b339935df914c9db` (v0.27.0) | bat's own (MIT OR Apache-2.0); no licence file of its own | yes |
| Resolv | `assets/syntaxes/02_Extra/Resolv.sublime-syntax` | <https://github.com/sharkdp/bat> | `a1a7917e6bdceb8ba0563254b339935df914c9db` (v0.27.0) | bat's own (MIT OR Apache-2.0); no licence file of its own | yes |
| Robot | `assets/syntaxes/02_Extra/Robot.sublime-syntax` | <https://github.com/sharkdp/bat> | `a1a7917e6bdceb8ba0563254b339935df914c9db` (v0.27.0) | Converted from submodule `Robot`: MIT (`LICENSE`) | yes |
| SML | `assets/syntaxes/02_Extra/SML.sublime-syntax` | <https://github.com/sharkdp/bat> | `a1a7917e6bdceb8ba0563254b339935df914c9db` (v0.27.0) | bat's own (MIT OR Apache-2.0); no licence file of its own | yes |
| Slim | `assets/syntaxes/02_Extra/Slim.sublime-syntax` | <https://github.com/sharkdp/bat> | `a1a7917e6bdceb8ba0563254b339935df914c9db` (v0.27.0) | Converted from submodule `Slim`: MIT (`LICENSE`) | yes |
| Stylus | `assets/syntaxes/02_Extra/Stylus.sublime-syntax` | <https://github.com/sharkdp/bat> | `a1a7917e6bdceb8ba0563254b339935df914c9db` (v0.27.0) | Converted from submodule `Stylus`: MIT (`LICENSE`) | yes |
| Swift | `assets/syntaxes/02_Extra/Swift.sublime-syntax` | <https://github.com/sharkdp/bat> | `a1a7917e6bdceb8ba0563254b339935df914c9db` (v0.27.0) | Converted from submodule `Swift`: MIT (`LICENSE`) | yes |
| TypeScript | `assets/syntaxes/02_Extra/TypeScript.sublime-syntax` | <https://github.com/sharkdp/bat> | `a1a7917e6bdceb8ba0563254b339935df914c9db` (v0.27.0) | Converted from submodule `TypeScript`: Apache-2.0 (`LICENSE`) | yes |
| TypsecriptReact | `assets/syntaxes/02_Extra/TypsecriptReact.sublime-syntax` | <https://github.com/sharkdp/bat> | `a1a7917e6bdceb8ba0563254b339935df914c9db` (v0.27.0) | Converted from submodule `TypeScript`: Apache-2.0 (`LICENSE`) | yes |
| Verilog | `assets/syntaxes/02_Extra/Verilog.sublime-syntax` | <https://github.com/sharkdp/bat> | `a1a7917e6bdceb8ba0563254b339935df914c9db` (v0.27.0) | Converted from submodule `Verilog`: None found (no licence file, no licence statement in a README) | no: converted from `Verilog`, which has no licence file |
| VimHelp | `assets/syntaxes/02_Extra/VimHelp.sublime-syntax` | <https://github.com/sharkdp/bat> | `a1a7917e6bdceb8ba0563254b339935df914c9db` (v0.27.0) | bat's own (MIT OR Apache-2.0); no licence file of its own | yes |
| apt-source-list | `assets/syntaxes/02_Extra/apt-source-list.sublime-syntax` | <https://github.com/sharkdp/bat> | `a1a7917e6bdceb8ba0563254b339935df914c9db` (v0.27.0) | bat's own (MIT OR Apache-2.0); no licence file of its own | yes |
| gnuplot | `assets/syntaxes/02_Extra/gnuplot.sublime-syntax` | <https://github.com/sharkdp/bat> | `a1a7917e6bdceb8ba0563254b339935df914c9db` (v0.27.0) | Converted from submodule `gnuplot`: MIT (`LICENSE`) | yes |
| log | `assets/syntaxes/02_Extra/log.sublime-syntax` | <https://github.com/sharkdp/bat> | `a1a7917e6bdceb8ba0563254b339935df914c9db` (v0.27.0) | bat's own (MIT OR Apache-2.0); no licence file of its own | yes |
| show-nonprintable | `assets/syntaxes/02_Extra/show-nonprintable.sublime-syntax` | <https://github.com/sharkdp/bat> | `a1a7917e6bdceb8ba0563254b339935df914c9db` (v0.27.0) | bat's own (MIT OR Apache-2.0); no licence file of its own | yes |
| syslog | `assets/syntaxes/02_Extra/syslog.sublime-syntax` | <https://github.com/sharkdp/bat> | `a1a7917e6bdceb8ba0563254b339935df914c9db` (v0.27.0) | bat's own (MIT OR Apache-2.0); no licence file of its own | yes |
| wgsl | `assets/syntaxes/02_Extra/wgsl.sublime-syntax` | <https://github.com/sharkdp/bat> | `a1a7917e6bdceb8ba0563254b339935df914c9db` (v0.27.0) | Converted from submodule `vscode-wgsl`: MIT (`LICENSE`) | yes |

#### Themes

| Asset | Path at v0.27.0 | Source repository | Pinned commit | Licence (file) | Embed |
|---|---|---|---|---|---|
| 1337-Scheme | `assets/themes/1337-Scheme` | <https://github.com/MarkMichos/1337-Scheme> | `ca6a329cfda8307449d405b70f8fab34b8fd23b5` | MIT (`LICENSE`) | yes |
| Catppuccin | `assets/themes/Catppuccin` | <https://github.com/SchweGELBin/catppuccin-bat-sub> | `ccf194fdc9322d3566a7a178817763434c0dd088` | MIT (`LICENSE`) | yes |
| Coldark | `assets/themes/Coldark` | <https://github.com/ArmandPhilippot/coldark-bat> | `e44750b2a9629dd12d8ed3ad9fd50c77232170b9` | MIT (`LICENSE`) | yes |
| DarkNeon | `assets/themes/DarkNeon` | <https://github.com/RainyDayMedia/DarkNeon> | `174bd535dafffd68df7a6a8fd21312aff32600a4` | CC BY-SA 3.0 (stated in README.md; no licence file), share-alike | no (ADR-0271) |
| Nord-sublime | `assets/themes/Nord-sublime` | <https://github.com/crabique/Nord-plist> | `bf92a9e4457dc2f97efebc59bbeac95933ec6515` | MIT (`LICENSE`) | yes |
| Solarized | `assets/themes/Solarized` | <https://github.com/braver/Solarized> | `87e01090cf5fb821a234265b3138426ae84900e7` | MIT (`LICENSE`) | yes |
| TwoDark | `assets/themes/TwoDark` | <https://github.com/erremauro/TwoDark> | `8e0f6fa5b59d196658a22288f519fd8320de4c87` | MIT (`LICENSE`) | yes |
| dracula-sublime | `assets/themes/dracula-sublime` | <https://github.com/dracula/sublime> | `d490b57c08f3d110ff61a07ec6edcc1ed9e24a63` | MIT (`LICENSE`) | yes |
| github-sublime-theme | `assets/themes/github-sublime-theme` | <https://github.com/AlexanderEkdahl/github-sublime-theme> | `59e525f638237dca56f728d7e5d38b9bb41c56d4` | WTFPL-2 (`LICENSE`) | yes |
| gruvbox | `assets/themes/gruvbox` | <https://github.com/subnut/gruvbox-tmTheme> | `40503472826e51d87666e548a0634c4f1d74938c` | MIT (`LICENSE`) | yes |
| onehalf | `assets/themes/onehalf` | <https://github.com/sonph/onehalf> | `141c775ace6b71992305f144a8ab68e9a8ca4a25` | MIT (`LICENSE.txt`) | yes |
| sublime-monokai-extended | `assets/themes/sublime-monokai-extended` | <https://github.com/jonschlinkert/sublime-monokai-extended> | `0ca4e75291515c4d47e2d455e598e03e0dc53745` | MIT (`LICENSE`) | yes |
| sublime-snazzy | `assets/themes/sublime-snazzy` | <https://github.com/greggb/sublime-snazzy> | `48f43a735037195021fa69d99c1180bf12f38f78` | MIT (`LICENSE`) | yes |
| zenburn | `assets/themes/zenburn` | <https://github.com/colinta/zenburn> | `4f217457230ff5f31d594b0e20474b69294988d4` | BSD-2-Clause (`LICENSE`) | yes |
| ansi | `assets/themes/ansi.tmTheme` | <https://github.com/sharkdp/bat> | `a1a7917e6bdceb8ba0563254b339935df914c9db` (v0.27.0) | bat's own (MIT OR Apache-2.0); no licence file of its own | yes |
| base16-256 | `assets/themes/base16-256.tmTheme` | <https://github.com/sharkdp/bat> | `a1a7917e6bdceb8ba0563254b339935df914c9db` (v0.27.0) | bat's own (MIT OR Apache-2.0); no licence file of its own | yes |
| base16 | `assets/themes/base16.tmTheme` | <https://github.com/sharkdp/bat> | `a1a7917e6bdceb8ba0563254b339935df914c9db` (v0.27.0) | bat's own (MIT OR Apache-2.0); no licence file of its own | yes |

## How the port is made

**The port may read bat's own source** (Rust, `src/` and `build/`) and translate it to C#.
ADR-0003 asks for the licence to be confirmed first, and it is, above. The bat 0.27.0 binary, not
the source, decides what the correct output and exit codes are (ADR-0002).

`snip view` is bat with standard output not a terminal (ADR-0044) and at a terminal, where bat pages, colours and
decorates by itself (ADR-0319). The builtin pager (`--pager=builtin`) is minus, ported for bat's use of it (ADR-0535). The terminal
colour-scheme detection behind `--theme=auto` is ported (ADR-0217). syntect's highlighting engine (bat's dependency, MIT) is
rebuilt by hand in `Snip.Bat.Syntax`, and the TextMate theme reader in `Snip.Bat.Themes`.

## Measurements

Measured on 2026-12-17 with the pinned bat 0.27.0 release (`bat.exe`, Windows x64, from the cache
`Get-UpstreamBinaries.ps1` fills), output to a file or a pipe, from Git Bash, no config file and no
`BAT_*` variable set. `bat --version` prints `bat 0.27.0 (a1a7917)`, exit 0. `bat --list-languages`
prints 188 lines (`Name:ext,ext,...`); `bat --list-themes` prints 27 theme names when piped
(`snip view` 26, without DarkNeon: ADR-0271).

Fixtures: `a.txt` is `a\nb\n`; `s.txt` is `a\n\n\n\nb\tc\n`; `b.bin` is `x\0y`.

### Plain output (not a terminal)

| Command line | Output | Exit |
|---|---|---|
| `bat a.txt`, `--color=never a.txt`, `-p a.txt`, `-pp a.txt`, `-P a.txt`, `-u a.txt`, `-E a.txt`, `--pager=builtin a.txt` | `a\nb\n` (the bytes as they are) | 0 |
| `-n --color=never a.txt` | `   1 a\n   2 b\n` (with `-n` the number column is shown even when piped) | 0 |
| `bat b.bin` | `x\0y` (binary content written as it is when undecorated) | 0 |
| A file or standard input that is not UTF-8: Latin-1, NUL, a lone CR, no last line feed, a UTF-8, UTF-16 or UTF-32 byte order mark; several, UTF-8 and not, in one run; with `--paging=always` and a pager that copies its input | the bytes as they are, in order (measured 2026-12-24, BL-953) | 0 |
| `-n` on the bytes `78 FF FE 0A` | `   1 x` and U+FFFD twice | 0 |
| `printf q \| bat`, `printf q \| bat - a.txt` | `q`, `qa\nb\n` | 0 |
| `-s s.txt` | `a\n\nb\tc\n` (blank runs squeezed to one) | 0 |
| `-A s.txt` | `a␊\n␊\n␊\n␊\nb├─┤c␊\n` (a tab after one character drawn to the next stop, line feeds as `␊`) | 0 |
| `-r 1:1 -r 5 s.txt` | `a\nb\tc\n` (several ranges allowed; tabs not expanded without decorations) | 0 |
| `-r 2: a.txt` | `b\n` | 0 |
| `-H 1 a.txt` | `a\nb\n` (highlighting is colour only) | 0 |


### Standard input as it arrives

Measured on 2026-12-24 on Windows with a pause after each piece written to the pipe; `src/input.rs` and `src/controller.rs` say the same.

| Case | What bat 0.27.0 does |
|---|---|
| `-pp`, no option, `--paging=never`, `-n`, `--decorations=always`, colour with and without `-l`, a pager with `--paging=always` | prints each line, and the header before the first, once its line feed is there; a last line without one at the end |
| Binary or text, and the encoding | from what the first read gave, or the first line when that is longer; at most 1,024 bytes of it. A NUL in a later piece does not make it binary |
| The syntax | from the first line |
| `-r 1:1`, `-r 2:2` | ends when the line after the last wanted one is there |
| `-r=-1:`, `-r=:-1` | keeps as many lines back as the bound counts, plus one |
| `-r 1:1 - -` on `a\nb\nc\nd\n` | `a\nc\n`: the second `-` goes on after the line that ended the first |
| `-u` | after the first line, prints what has arrived of a line without waiting for its end |
| `yes \| bat -pp \| head -1` | ends when the reader has gone, exit 0 |

### Decorations (`--decorations=always`, `--color=never`)

The default style draws a grid of `─` with `┬`/`┼`/`┴` at the column, a header
`     │ File: a.txt`, and numbered lines `   1 │ a`. The rule runs to the terminal width; with no
terminal it came out 79 columns wide here (80 on Linux), so tests pass `--terminal-width`. Tabs expand to 4
columns (`--tabs`) once decorations are on.

| Command line | Output | Exit |
|---|---|---|
| `--style=numbers,header a.txt` | `     File: a.txt\n   1 a\n   2 b\n` | 0 |
| `--style=plain a.txt` | `a\nb\n` | 0 |
| `--style=header a.txt a.txt` | `File: a.txt\na\nb\n\nFile: a.txt\na\nb\n` (a blank line between files) | 0 |
| `--style=header b.bin` | `File: b.bin   <BINARY>\n` and no content | 0 |
| `--style=plain --tabs=2 s.txt` | `b c` on the last line (tab expanded to 2) | 0 |
| `-n -r 1:1 -r 5 s.txt` | `   1 a\n   5 b   c\n` | 0 |
| `--style=snip,numbers -r 1 -r 5 s.txt` | `   1 a`, then ` ...─ ─ … 8< ─ … ─` between ranges, then `   5 b   c` | 0 |
| `BAT_STYLE=numbers a.txt` | `   1 a\n   2 b\n` | 0 |

### Colour (`-f` or `--color=always`)

`-f a.txt` colours the grid `\e[38;2;131;148;150m` and text in 24-bit colour while
`COLORTERM=truecolor`; with `COLORTERM` empty the same text comes out in 8-bit colour
(`\e[38;5;231m`). `-f -l rust --style=plain a.txt` writes `\e[38;2;248;248;242ma\e[0m` per line
(default theme Monokai Extended on a dark terminal). `NO_COLOR=1` did not stop `-f`.
`-f -H 1 a.txt` puts `48;2;51;51;51` (8-bit `48;5;236`) before the text colour and fills the line to the width with
it; the `ansi` theme underlines instead. `--color=always` turns no decoration on, and `-f --help` is not coloured
where `--color=always --help` is, always in 24-bit colour. `snip view` prints these bytes (ADR-0190, BL-292).

### The pager

Measured on 2026-12-22 on Windows with stand-in programs on the `PATH` that recorded how they were started. less gets
`LESSCHARSET=UTF-8` in its environment. The pager's own exit code is ignored.

| Case (with `--paging=always`) | Started |
|---|---|
| No pager named, `--pager less`, `PAGER="less -F"`, `PAGER="more -x"`, `PAGER=most`, `PAGER=bat` | `less --version`, then `less -R -K` |
| The same with `-S` or `--wrap=never` | `less -R -S -K` |
| The same when less is BusyBox's | `less -R` |
| `--pager "less -F"`, `BAT_PAGER="less -F"` | `less -F` |
| `PAGER="foo -q 'x y'"` | `foo -q "x y"` |
| `--pager more` with `BAT_PAGER=foo`; `BAT_PAGER=foo` with `PAGER=less` | `more`; `foo` |
| `--pager ""`, `BAT_PAGER=`, `PAGER=`; no FILE exists; `-pp` or `-P` after `--paging=always` | nothing, the text goes to standard output |
| `--pager bat` | nothing; `[bat error]: Use of bat as a pager is disallowed in order to avoid infinite recursion problems`, exit 1 |
| `--pager "'foo"` (an open quote) | nothing; `[bat error]: Could not parse pager command.`, exit 1 |
| `--pager nosuch`, or a relative path not on the `PATH` | nothing; `[bat warning]: Pager 'nosuch' not found, outputting to stdout instead`, exit 0 |
| `--pager builtin`, output not a terminal | nothing, and nothing is printed; an input that fails ends the run, exit 1 |

On Windows a backslash in the command escapes nothing. `-pp` before `--paging=always` does not stop the pager.
`--help` and `-h` are paged even when piped, unless `--paging=never` or `-P` is given: `less -R -F -K`, with `--no-init`
added when less is older than 558 (530 off Windows, by bat's source) or its version is unknown. An error there (`--pager bat`) prints nothing, exit 0.
`--list-themes` and `-L` are paged like a file. With `NO_COLOR` set, `[bat warning]` and `[bat error]` are not coloured.

### At a terminal

Measured on 2026-12-23 with bat 0.27.0 for Linux x64 in a pseudo-terminal of util-linux's `script`, 40 columns wide, with
stand-in pagers that recorded how they were started. `BatTerminalDifferentialTests` runs many of these cases again. A few were also
run in a Windows pseudo-console, with no less on the `PATH`.

| Case | What bat chooses |
|---|---|
| `a.txt`, `-p a.txt`, `--paging=auto a.txt`, `--list-themes`, `-L`, help | the pager, `less -R -F -K` (and `-S` with `-S` or `--wrap=never`) |
| `-pp`, `-p -p`, `-P`, `--paging=never`; no file exists; standard input typed at a terminal | no pager |
| Standard input from a file or pipe | the pager |
| No `NO_COLOR`, or an empty one; any `TERM`, `dumb` too | colour, 24-bit only with `COLORTERM` `truecolor` or `24bit` |
| `NO_COLOR=1` | no colour, except for `-f`, `--color=always` and the help |
| No `--style`, or `auto` | `default`; `+name` and `-name` change that |
| Long lines | wrapped by character; not cut with `-p`, unless a width is given |
| Tabs | 4 columns; kept with `-p` when nothing is paged |
| Terminal width 0 | 80 (79 on Windows) |
| Terminal narrower than 12 with the default style | the panel is dropped; the header is cut by characters, through its own escape sequences |
| Escape sequences and control characters in a file | passed through, also with `-pp`; `--sanitize=auto` writes U+FFFD, `-A` draws them |
| The same in a file's name | `^[`, `^G`, `\u{9b}` in the header and in errors |
| A binary file | the header with `<BINARY>`, or without a header a warning on standard output; no content |
| No less, or a pager that is not found | `[bat warning]: Pager 'less' not found, outputting to stdout instead`, exit 0 |
| A pager that fails or quits early | its exit code is ignored, exit 0 |

### The terminal's colour scheme (`--theme=auto`)

Measured on 2026-12-22 on Windows 11 in a pseudoconsole that passes the question on, played by a program that answered it
with a light or a dark background, answered only the device attributes, or stayed silent. bat writes
`\e]10;?\a\e]11;?\a\e[c`. `--list-themes` below also had `--decorations=always`.

| Case | Asked | Result |
|---|---|---|
| `--theme=auto:always --list-themes`, light answer, output to the terminal or a file | twice | `Monokai Extended (default dark)`, `Monokai Extended Light (default)` |
| The same with a dark answer, or only the device attributes | twice | `Monokai Extended (default)`, `Monokai Extended Light (default light)` |
| The same with no answer | twice | as dark, after 2 seconds |
| The same without `--decorations=always`, output to a file | twice | the names alone |
| `--theme=auto`, output to a file | no | as dark |
| `--theme=auto:always`, all three standard streams redirected; `TERM=dumb`; `TERM=screen.x` | no | as dark |
| `-f --style=plain a.rs` at a light terminal | once | Monokai Extended Light; with `--theme-light=GitHub`, GitHub |
| `abc` typed before bat starts | | gone afterwards |

`snip view` gives the same results, asks once and keeps typed input (ADR-0217).

### Options

From `bat --help` (263 lines). Short forms in brackets.

| Area | Options | Part library |
|---|---|---|
| Content | `--show-all` (`-A`), `--nonprintable-notation <caret\|unicode>`, `--binary <no-printing\|as-text>`, `--tabs <T>`, `--squeeze-blank` (`-s`), `--squeeze-limit <N>`, `--strip-ansi <auto\|always\|never>`, `--sanitize <when>` | Paging |
| Lines | `--line-range <N:M>` (`-r`, repeatable), `--highlight-line <N:M>` (`-H`), `--diff` (`-d`), `--diff-context <N>` | Paging; `-d` with Decorations' Git changes |
| Syntax | `--language <language>` (`-l`), `--fallback-syntax <syntax>`, `--map-syntax <glob:syntax>` (`-m`), `--ignored-suffix <suffix>`, `--list-languages` (`-L`), `--file-name <name>` | Syntax |
| Style | `--style <components>` (default, auto, full, plain, changes, header, header-filename, header-filesize, grid, rule, numbers, snip), `--number` (`-n`), `--number-nonblank` (`-b`), `--decorations <auto\|never\|always>`, `--wrap <auto\|never\|character\|word>`, `--chop-long-lines` (`-S`), `--terminal-width <width>`, `--plain` (`-p`, repeatable: `-pp` also disables paging) | Decorations |
| Colour | `--color <auto\|never\|always>`, `--force-colorization` (`-f`), `--italic-text <always\|never>`, `--theme <theme>`, `--theme-light`, `--theme-dark`, `--list-themes` | Themes |
| Paging | `--paging <auto\|never\|always>`, `-P` (`--paging=never`), `--pager <command>`, `--unbuffered` (`-u`), `--quiet-empty` (`-E`), `--set-terminal-title` | Paging; the pager in the hub (ADR-0198) |
| Info | `--completion <bash\|fish\|zsh\|ps1>`, `--diagnostic`, `--acknowledgements`, `--help` (`-h` short help), `--version` (`-V`) | hub |
| Config (hidden from `--help`) | `--config-file`, `--config-dir`, `--cache-dir` (print a path, exit 0), `--generate-config-file`, `--no-config`, `--no-custom-assets` | Options, hub |

`bat cache` is a subcommand (`-b`/`--build`, `-c`/`--clear`, `--source <dir>`, `--target <dir>`, `--blank`, `--acknowledgements`): it builds
or clears custom assets in the cache directory. `--lessopen` and `--no-lessopen` are not in this
build (exit 2, unexpected argument). Running `--generate-config-file`, `cache --build` or `cache --clear` changes
the user profile, and any run builds a cache when the config directory holds custom syntaxes or themes: point `BAT_CONFIG_DIR` and `BAT_CACHE_PATH` at a temporary
directory before measuring. Without `--build` or `--clear` the other options are refused (exit 2); with `--clear` they are
accepted and only `--target` counts. ADR-0239 says what `snip view` does for each, and ADR-0355 how it builds, keeps and clears a cache of its own.

Measured on Windows on 2026-12-23: with custom files below the config directory and one of its three cache files missing, bat builds the
cache before a file run, `-L`, `--list-themes` and `--help`, its progress on standard error; not before `--config-dir`, `--diagnostic` or
`--version`. A cache of another minor version is an error (exit 1), a damaged `themes.bin` is ignored. bat never ends on a syntax whose `main` includes itself.

Measured on Windows on 2026-12-27: where the working directory has a file or folder named `cache` (a link counts when its target exists),
bat has no `cache` subcommand. `cache` is then a FILE, as is every later `cache`; `cache --clear` and `cache --build` are unexpected
arguments (exit 2); `-h` is unchanged and `--help` loses its closing note about `bat cache`. snip view does the same
(`BatCacheEntryDifferentialTests`).

### Wildcards on Windows

Measured with bat.exe 0.27.0 on 2026-12-24 and read in `wild` and `glob` (the crates above). `BatWildcardDifferentialTests` compares both programs.

- bat expands every argument of its command line, those of options and of `cache` too, but nothing in a config file or `BAT_OPTS`. snip does so
  for the snip executable only, never for the .NET API or the MCP server (ADR-0433).
- `?`, `*`, `[abc]`, `[a-z]` and `[!abc]` match within a name, ASCII letters in either case. `**` as a whole part of the path matches any number of
  directories, and links are followed. Hidden files match. `***`, `a**` and `[a` are no patterns.
- A wildcard in double quotes stands for itself. Single quotes are no quotes: `'*.txt'` looks for names that hold them.
- Matches come in the order of their code points, part by part, joined with a backslash. `./` in front is dropped; the drive or share stays as
  typed. `*` finds directories too, which bat then cannot print. `.*` also finds `.` and `..`. `a*/` finds directories only.
- A pattern that matches nothing, or is none, is passed on as typed, and so reported as a file: `'*.zip': The filename, directory name, or volume
  label syntax is incorrect. (os error 123)`, exit 1.
- **snip differs on purpose:** bat takes a match named `-n` or `--pager=x` for an option. snip puts `.\` in front, so that a match is always a file.

### Errors and exit codes

| Case | stderr | Exit |
|---|---|---|
| Success, including an unknown `--theme` (ADR-0271 has the other ways to name one) | none; with colour on, `[bat warning]: Unknown theme 'nosuch', using default.` | 0 |
| Missing file (`missing.txt`, or among other files) | `\e[31m[bat error]\e[0m: 'missing.txt': The system cannot find the file specified. (os error 2)`; the other files are still printed, in order | 1 |
| A name that holds a NUL, which only a config file, `BAT_OPTS`, the .NET API or the MCP server can give (measured 2026-12-24 on Windows, and on Linux x64 the day before) | `[bat error]: 'x^@y': strings passed to WinAPI cannot contain NULs` on Windows, `file name contained an unexpected NUL byte` elsewhere; the other files are still printed. `--file-name` may hold one: it is shown as `^@`, and its extension still chooses the syntax. A pager with one in an argument counts as not found | 1 |
| A name of blanks only | `[bat error]: ' ': The filename, directory name, or volume label syntax is incorrect. (os error 123)` on Windows; elsewhere a name like any other | 1 |
| An empty FILE, `--file-name=`, or an empty value of an option with possible values (`--wrap=`) | `error: a value is required for '[FILE]...' but none was supplied`, then `[possible values: ...]` where there are any | 2 |
| A directory (`bat dd`) | `[bat error]: 'dd': Access is denied. (os error 5)` on Windows; the OS text differs on Linux and macOS | 1 |
| Unknown language (`-l nosuchlang`) | `[bat error]: unknown syntax: 'nosuchlang'` | 1 |
| Bad line range (`-r x`) | `[bat error]: invalid digit found in string` | 1 |
| Unknown option (`--bogus`) | clap: `error: unexpected argument '--bogus' found`, a `tip:` line, `Usage: bat.exe [OPTIONS] [FILE]...` / `bat.exe <COMMAND>` (the program name is the executable's) | 2 |
| Bad value (`--wrap bad`, `--style bad`) | `error: invalid value 'bad' for '--wrap <mode>'` and `[possible values: auto, never, character, word]`; `... for '--style <components>': Unknown style 'bad'` | 2 |

`[bat error]` is red (`\e[31m`) even with stderr redirected.

### Environment and configuration

`bat --diagnostic` lists the variables bat reads: `BAT_CACHE_PATH`, `BAT_CONFIG_DIR`,
`BAT_CONFIG_PATH`, `BAT_OPTS`, `BAT_PAGER`, `BAT_PAGING`, `BAT_STYLE`, `BAT_TABS`, `BAT_THEME`,
`BAT_WIDTH`, `BAT_THEME_DARK`, `BAT_THEME_LIGHT`, `COLORTERM`, `LANG`, `LC_ALL`, `LESS`,
`MANPAGER`, `NO_COLOR`, `PAGER`, `SHELL`, `TERM`, `XDG_CACHE_HOME`, `XDG_CONFIG_HOME`.
The user's config file is `%APPDATA%\bat\config` on Windows (measured with `--config-file`); its lines
are command-line options. The cache directory is `%LOCALAPPDATA%\bat`. Command-line options win
over `BAT_*` variables, which win over the config files (`--help` on `--style`).

Before the user's file bat reads one for every user, `/etc/bat/config`, or `C:\ProgramData\bat\config` on Windows (`config.rs` at
a1a7917). Measured on 2026-12-23 with bat 0.27.0 (Linux x64) in a container; the Windows path was not measured:

- The user's options come second, so they win. `BAT_OPTS`, even empty, or `--no-config` on the command line replaces both files;
  `--no-config` in a file does nothing.
- When both paths lead to one file, also through links or `..`, it is read once. Hard links and copies are two files.
- One byte order mark at the start of each file is dropped. A second one, one on a later line and one in `BAT_OPTS` stay in the argument.
- A file that is missing, unreadable, a directory or not UTF-8 (UTF-16 too) counts as no file, without a message.
- An error from either file reads the same and names no file: clap's message for a bad option, `Could not parse configuration file`
  (exit 1) for an open quote. A quote does not continue into the other file.
- `-n` or `-b` in either file or in `BAT_OPTS` numbers no lines in piped output (`app.rs`, `number_from_cli`): the bytes are written as they are, also with
  `--style=numbers`. Lines are numbered once the command line itself has `-n` or `-b`, or with `--decorations=always` or colour on, and at a terminal
  (measured on 2026-12-24 with the Windows x64 release, all but the terminal).
- `--paging=always` with `--pager` in either file starts that program in every run, piped too; `--pager` alone only where bat pages.
  Snip's MCP server reads neither file, `BAT_*` nor the cache of custom assets (ADR-0440).
