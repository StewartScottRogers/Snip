# Snip.Miller.Yaml.UnitLibrary

YAML text to nodes, as the YAML library inside mlr 6.24.0 does it, with its messages and limits (ADR-0233). Part of the
Miller port behind `snip data`. It knows nothing of Miller and references no other project.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Use

`YamlDocumentReader(Stream)` gives one document's top node at a time, then null. A `YamlException` message starts with `yaml: `;
mlr prints it after `mlr: `. The input is bytes because the library decodes them itself: it takes UTF-8, and UTF-16 with a
byte order mark, and reports bytes that are not text. A caller that decodes first loses those messages.

What a scalar means (number, null, date), what `<<` merges and how far aliases may expand is the caller's work. Nodes may
nest 40,000 levels and an alias may point to a collection around it: **never walk nodes by recursion**.

## Layout

- `Nodes/`: the public tree. `YamlTag` keeps prefix and suffix apart, because one `%TAG` line can give a long prefix to very
  many tags; compare with `Is`, which does not join long ones.
- `Scanning/`: bytes to characters (`YamlRawText`, `YamlCharacterInput`) to tokens (`YamlScanner` and a scanner per kind).
- `Parsing/`: tokens to events. `YamlDocumentReader` builds the nodes from them.

## Rules

- **The pinned mlr decides.** Expected texts in the tests are what it printed. The library's faults are kept where mlr shows
  them: line numbers one too low in parser errors, no line for the first line, `{?}: x` rejected, a second byte order mark
  spoiling later lines.
- **The text is untrusted.** At most 10,000 levels of brackets and 10,000 of indentation. No recursion. Time and memory grow in
  line with the length: before adding a loop, ask what 5 MB of the worst text does to it. `YamlLimitTests` holds such texts.
- Input is decoded 512 bytes at a time on purpose: it decides which of two errors is reported.

## Known differences

- Comments are read and dropped. The library attaches them to nodes, which mlr does not use.
- With a comment above a sequence entry, the library scans on past a mistake in that entry's third token and, if it meets a
  second mistake, reports that one: `# c`, then `- ? >"C:\d?`, then `ir: x"`. This port reports the first. Of 11,500 random texts
  compared with mlr on 2026-12-23, this was the only difference, once.

## Licence and attribution (ADR-0003)

Ported to C#, and changed, from `go.yaml.in/yaml/v3` v3.0.6; evidence in `Documentation/Product/Upstreams/Miller.md`. Each
ported file names its origin in its first line. `Licences/` holds the module's `LICENSE` and `NOTICE` and the text of the Apache
License 2.0, all unchanged. Whatever ships this library, source or binary, carries those three.

- MIT: `Scanning/` and `Parsing/` (from `apic.go`, `parserc.go`, `readerc.go`, `scannerc.go`, `yamlprivateh.go`).
- Apache-2.0: `YamlDocumentReader`, `YamlException` and `Nodes/YamlTag` (from `decode.go`, `resolve.go`).

The MIT notice:

> Copyright (c) 2006-2010 Kirill Simonov
> Copyright (c) 2006-2011 Kirill Simonov
> Copyright (c) 2011-2019 Canonical Ltd
>
> Permission is hereby granted, free of charge, to any person obtaining a copy of this software and associated documentation
> files (the "Software"), to deal in the Software without restriction, including without limitation the rights to use, copy,
> modify, merge, publish, distribute, sublicense, and/or sell copies of the Software, and to permit persons to whom the
> Software is furnished to do so, subject to the following conditions:
>
> The above copyright notice and this permission notice shall be included in all copies or substantial portions of the
> Software.
>
> THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE
> WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR
> COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE,
> ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.

The Apache-2.0 notice, as in `NOTICE` (`LICENSE` gives the years 2011-2019):

> Copyright 2011-2016 Canonical Ltd.
>
> Licensed under the Apache License, Version 2.0 (the "License"); you may not use this file except in compliance with the
> License. You may obtain a copy of the License at http://www.apache.org/licenses/LICENSE-2.0
>
> Unless required by applicable law or agreed to in writing, software distributed under the License is distributed on an "AS
> IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied. See the License for the specific language
> governing permissions and limitations under the License.
