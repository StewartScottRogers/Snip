# Snip.Ripgrep.UnitLibrary

`snip search`: the ripgrep port's command (https://github.com/BurntSushi/ripgrep). Wiring only: it composes the Ripgrep part libraries beside it and returns ripgrep's own exit codes. Packed as `Snippy.Ripgrep`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Licence and attribution

ripgrep is dual-licensed `Unlicense OR MIT`, confirmed from `COPYING`, `UNLICENSE`, `LICENSE-MIT` and `Cargo.toml` (`license = "Unlicense OR MIT"`) at tag 16.0.0 (ADR-0003). Snip takes it under MIT, the same licence as Snip's own code, so **ripgrep's source may be read and translated** to C#; the pinned 16.0.0 binary, not the source, decides the correct output and exit codes (ADR-0002). Evidence and the measured inventory are in `Documentation/Product/Upstreams/Ripgrep.md`.

Whatever ships code derived from ripgrep must carry this notice, followed by the full permission text of ripgrep's `LICENSE-MIT`:

> The MIT License (MIT)
>
> Copyright (c) 2015 Andrew Gallant

The ripgrep release binary also links PCRE2 (for `-P`); Snip ports none of PCRE2's code, so it carries no PCRE2 notice.
