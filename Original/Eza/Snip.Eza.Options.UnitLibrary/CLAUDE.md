# Snip.Eza.Options.UnitLibrary

eza 0.23.5's command line: every option, eza's argument-parser errors (exit 2), strict mode (exit 3)
and the environment variables eza reads. Part of the eza port behind `snip list` (ADR-0047).

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

- eza is EUPL-1.2: never read eza's or exa's source. Every rule here, and every message clap words, is
  measured from the pinned eza binary; measure before changing one. The messages of `EzaStrictMode` and the advice for a bad
  `--time-style` are Snip's own words (ADR-0275).
- One option is one entry in `EzaOptionTable`, in eza's order (suggestions depend on it), and one line in `SnipListHelpText`,
  the text of `snip list --help`. Describe there what `snip list` does, in Snip's own words, never eza's (ADR-0275); change the line
  when the option's behaviour changes. A unit test compares the text's options with the table's.
- The environment arrives through the injected lookup only; never read `System.Environment` here.
