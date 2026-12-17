# Types/IsoDate

isodate 0.7.2's `parse_datetime` (`isodatetime.py`) and the `parse_date` (`isodates.py`),
`parse_time` (`isotime.py`) and `build_tzinfo` (`isotzinfo.py`) it calls, which agate 1.14.2's
`DateTime.cast` falls back to. Each method cites the isodate function and line it ports.

## Licences

- isodate 0.7.2: BSD-3-Clause, confirmed from PyPI and pinned in ADR-0094 before its source was read.
  Copyright (c) 2021, Hugo van Kemenade and contributors; Copyright (c) 2009-2018, Gerhard Weis and
  contributors; Copyright (c) 2009, Gerhard Weis. All rights reserved. Whatever ships this library
  carries that notice, the three BSD conditions and the disclaimer.
- CPython 3.14 (`datetime`'s constructor checks): PSF License Version 2 (ADR-0079).
