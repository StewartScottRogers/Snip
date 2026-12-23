# ADR-0271: snip view leaves out bat's DarkNeon theme

- **Status:** Accepted
- **Date:** 2026-12-23
- **Decided by:** Stewart (the removal, ADR-0270); how it behaves decided by Claude under Stewart's delegation (BL-683)

## Context

DarkNeon was the one theme embedded in `snip view` under a share-alike licence: CC BY-SA 3.0, stated in its
README. ADR-0048 allowed embedding it and ADR-0056 embedded it. Stewart decided to remove it (ADR-0270).

Measured with the pinned bat 0.27.0 on 2026-12-23, with `-f`, output to a pipe and a theme name bat does not have:

| The name comes from | Warning | Theme used |
|---|---|---|
| `--theme`, `BAT_THEME`, or `--theme` in the config file | `[bat warning]: Unknown theme 'nosuch', using default.` | Monokai Extended |
| `--theme-dark` or `BAT_THEME_DARK` with `--theme=dark`; `--theme-light` or `BAT_THEME_LIGHT` with `--theme=light`; the same options in the config file | the same | Monokai Extended, for the light theme too |
| the dark or light theme when that one is not in use, `--theme=auto` piped included | none | as if it had not been given |

The exit code is 0 each time. Without colour, and with `--list-themes`, bat does not warn about the name.

## Decision

- **The theme's data and notice are gone** from `Assets/Themes`, `Acknowledgements.txt` and
  `THIRD-PARTY-NOTICES.txt`. They stay in git's history.
- **DarkNeon is an unknown theme like any other.** It gets bat's warning and default from the table above, with
  no message of Snip's own.
- **`--list-themes` prints 26 of bat's 27 names**, an exception to ADR-0002 listed in `KnownDifferences.txt`.
- **No script builds the theme assets**: a refresh is made by hand (ADR-0056) and must leave DarkNeon out. A unit
  test fails if an embedded resource of `Snip.Bat.Themes` is or names the theme or a ShareAlike licence.

This replaces point 5 of ADR-0048, and "every theme Bat.md marks Embed yes" in ADR-0056 no longer includes it.

## Consequences

- A script or config file that asks for DarkNeon still works, in Monokai Extended's colours and with a warning.
- A theme under a share-alike licence is not embedded. `Bat.md` marks DarkNeon `no`.
