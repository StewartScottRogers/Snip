# ADR-0162 — Babel's number symbols for csvkit's -L locales come from CLDR 49

- **Status:** Accepted
- **Date:** 2026-12-18
- **Decided by:** Claude under Stewart's delegation (BL-208)

## Context

csvkit 2.2.0 passes `-L`/`--locale` (default `en_US`) to agate 1.14.2's `Number`, whose `__init__`
reads `Locale.parse(locale).number_symbols` from Babel (`Babel>=2.0`, pinned at 2.19.0 by ADR-0086)
and takes the `latn` system's `group` and `decimal` symbols. Babel's symbols come from the CLDR
release its `scripts/download_import_cldr.py` imports into its pickled `locale-data`. .NET's
`CultureInfo` is no oracle: its ICU and NLS data differ by OS and by version.

## Decision

- **Licences, recorded before any source or data was read (ADR-0003).** Babel 2.19.0 is BSD 3-Clause
  (`LICENSE` at tag `v2.19.0`, "Copyright (c) 2013-2026 by the Babel Team"). CLDR 49's data is under
  the Unicode License v3 (`LICENSE` at tag `release-49`, "Copyright © 2001–2026 Unicode, Inc.").
  Both notices go with whatever ships `Snip.Csvkit.Agate.UnitLibrary`
  (`Types/Locales/README.md`).
- **Pinned release.** Babel 2.19.0 imports CLDR 49 (`COMMON_URL` in `download_import_cldr.py`).
- **The data comes from CLDR 49 directly, read as Babel reads it.** Babel's pickled `locale-data` is
  a build product of `scripts/import_cldr.py`; reading its `.dat` files would mean unpickling them,
  and no Python runs here. `Types/Locales/Update-BabelCldrData.ps1` downloads the two archives
  `download_import_cldr.py` names (`cldr-common-49.zip`, and from `cldr-exemplars-delta-49.zip` only
  its `BELOW_BASIC_LOCALES`), checks their SHA-512 sums against that script's, and writes
  `BabelCldrData.cs`: the 1,148 locale files (`root` included) with the `latn` group and decimal each
  file itself gives (`parse_number_symbols`: no `draft`, no `alt` element, `str(text)`), and
  `parse_global`'s language, territory, script and variant aliases, likely subtags and parent
  exceptions. It computes nothing else, so what Babel does with that data is ported code, not data.
- **`Locale.parse`, `parse_locale`, `get_locale_identifier`, `exists`, `normalize_locale` and `load`
  are translated literally** (`BabelLocale`, `BabelLocaleIdentifier`, `BabelLocaleParts`,
  `BabelLocaleData`): `C`/`POSIX` read as `en_US_POSIX`, aliases, `ZZ`/`Zzzz`, both likely-subtag
  passes, the modifier fallback, the basename `resolve_locale_filename` takes, `parent_exceptions`,
  the `nonlikelyScript` rule and inheritance down from `root`. Errors keep Babel's types and texts:
  `UnknownLocaleError` (`unknown locale 'en_XX'`), `ValueError` (`expected only letters, got ...`,
  `'...' is not a valid locale identifier`, the empty-identifier message).
- **The platform is a seam** (`BabelLocaleDataDirectory`): on Windows a reserved name (`con`, `nul`,
  ...) is a `ValueError` and `ntpath` splits `\` and a drive; Windows' and macOS's file systems
  find a data file whatever its case, Linux's do not. Tests pin each platform with an explicit value.
- agate's `Number.__init__` now parses the locale even when both symbols are given, as agate does.

## Consequences

- `snip csv` tools take any `-L` locale Babel 2.19.0 knows, with CLDR 49's symbols: `de_DE` reads
  `1.234,5`, `fr_FR` groups with U+202F, `de_CH` with `'`; an unknown one ends with
  `UnknownLocaleError: unknown locale 'en_XX'` and exit 1, as csvkit's exception handler prints it.
- Kept on purpose: `str.upper()` and `str.title()` use simple case mappings (`ß` stays `ß`, where
  Python gives `SS`), which can change only the spelling of an identifier no CLDR locale has; and a
  `FileNotFoundError` names `babel/locale-data/<name>.dat`, not the install path, which differs per
  machine. Babel's in-process `_cache` is not modelled: it only ever holds names whose file exists.
- Whatever ships `Snip.Csvkit.Agate.UnitLibrary` carries Babel's BSD 3-Clause notice and CLDR's
  Unicode License v3 notice. A new Babel release is taken by changing the archive names, sums and
  Babel tag in `Update-BabelCldrData.ps1`, running it, and re-pinning the tests.
