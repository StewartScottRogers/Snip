# Snip.Miller.UnitLibrary

`snip data`: the Miller port's command (https://github.com/johnkerl/miller). Wiring only: it composes the Miller part libraries beside it and returns Miller's own exit codes. Packed as `Snippy.Miller`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Licence and attribution

Miller is under the BSD 2-Clause licence (SPDX `BSD-2-Clause`), confirmed from `LICENSE.txt` at tag v6.24.0 (ADR-0003); the repository has no `LICENSE` or `NOTICE` file at that tag, and GitHub's detection asserts none. Miller's source may therefore be read and translated; evidence in `Documentation/Product/Upstreams/Miller.md`.

Whatever ships code derived from Miller, source or binary, must carry this notice, followed by the licence's two conditions and its disclaimer as `LICENSE.txt` words them:

> BSD 2-Clause License
>
> Copyright (c) 2015- John Kerl
>
> All rights reserved.

## Scope

`snip data` takes `mlr`'s own command line: main flags, then a verb chain joined by `then`, then file names (standard input when there are none). Exit 0 on success and 1 on every error Miller reports, each one `mlr: ...` line on stderr (`Documentation/Product/Upstreams/Miller.md`, Exit codes). The verbs in the four `Verbs.*` libraries are the first port; Miller's other verbs are planned by their own task.
