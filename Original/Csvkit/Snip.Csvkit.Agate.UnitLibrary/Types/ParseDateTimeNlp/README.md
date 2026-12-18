# Types/ParseDateTimeNlp

parsedatetime **2.6**'s `Calendar.nlp` (`parsedatetime/__init__.py` lines 1939-2241), ported over
`Types/ParseDateTime`'s `Calendar.parse` as the extension `ParseDateTimeCalendar.Nlp`. agate 1.14.2's
`Date.cast` and `DateTime.cast` accept a value only when `nlp` finds exactly one match whose matched
text is the whole value.

## Licence (ADR-0092)

parsedatetime is under the Apache License 2.0 (`LICENSE.txt`), "Copyright 2004-2019 Mike Taylor",
confirmed and recorded in ADR-0092 and `Types/ParseDateTime/README.md` before its source was read
(ADR-0003). `nlp` is Mike Taylor's code, not the Universal Feedparser lines. Whatever ships this
library keeps that notice and the Apache-2.0 licence text.
