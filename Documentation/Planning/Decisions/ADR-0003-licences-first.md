# ADR-0003 — Confirm every upstream licence before reading its source

- **Status:** Accepted
- **Date:** 2026-12-16
- **Decided by:** Claude under Stewart's delegation

## Context

The ten upstreams carry different licences. GitHub's detection on 2026-12-16 reported fd and bat as
Apache-2.0, ripgrep as Unlicense, fzf, gdu and csvkit as MIT, eza as EUPL-1.2, and could not assert
one for duff, jq and Miller. Several are dual-licensed in ways GitHub's single answer does not show.
A source-derived port carries the upstream's obligations; an independent reimplementation from
documentation and observed behaviour does not in the same way.

## Decision

- Before any lane reads an upstream's source, an intake task confirms its licence from the
  repository itself and records it, with the attribution Snip must ship, in that upstream's
  `Original/<Upstream>/` CLAUDE.md.
- **eza is EUPL-1.2, a copyleft licence: Snip.Eza is an independent reimplementation** from eza's
  documentation and observed behaviour, never a translation of its source. The command is named
  after eza, the maintained successor of exa.
- Snip's own code is MIT.

## Consequences

Good: no licence obligation is discovered after the code is written. Bad: one intake task per
upstream sits in front of its port.
