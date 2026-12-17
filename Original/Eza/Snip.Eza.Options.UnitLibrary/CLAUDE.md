# Snip.Eza.Options.UnitLibrary

eza 0.23.5's command line: every option, eza's argument-parser errors (exit 2), strict mode (exit 3)
and the environment variables eza reads. Part of the eza port behind `snip list` (ADR-0041).

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

- eza is EUPL-1.2: never read eza's or exa's source. Every message and rule here is measured from
  the pinned eza binary; measure before changing one.
- One option is one entry in `EzaOptionTable`, in `eza --help` order (suggestions depend on it).
- The environment arrives through the injected lookup only; never read `System.Environment` here.
