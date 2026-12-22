# Connections/

`DatabaseConnection` is all a tool needs (ADR-0179):

```csharp
DatabaseConnection connection = DatabaseConnection.Open(url, engineOptions, clock, new DiskSqliteFileStore());
connection.UseThenClose(() => { /* connection.Execute(sql); connection.Session.Commit(); */ }, standardError);
```

`Open` throws `PythonException` with the type and text csvkit prints, or a `SqlException` when the file is no database
Snip can read, which SQLAlchemy reports at the first statement. `Close` rolls back what is not committed and saves the file
only when its contents changed; it throws `SqlException` when they cannot be saved. Nothing is in the file before `Close`.

| Type | Does |
|---|---|
| `DatabaseUrl`, `PercentEncoding`, `PythonConversions` | `make_url`; `ToString` shows `***` for the password |
| `DatabaseDialects` | which driver names there are: sqlite, not installed (`ImportError`), or unknown (`NoSuchModuleError`) |
| `SqliteUrl` | the file a sqlite URL names, and its query string |
| `EngineOptions`, `PythonLiteral` | `--engine-option` pairs, as `parse_list` and `create_engine` take them |
| `SessionContents` | whether the session differs from what the file holds |
| `DatabaseErrors` | SQLAlchemy's errors under the full class names csvkit's handler takes |
| `SqlResultCsv`, `PythonBytes` | a result as `agate.csv.writer` prints it |
| `IsolationLevels` | the `isolation_level` values, of an engine or an execution option |

- A URL's password goes in no message. Text SQLAlchemy does not take for the password is shown as SQLAlchemy shows it:
  `mysql://bob:secret` has no `@`, so `secret` is a port, and Python's `int` names it in its error.
- Refused with `NotImplementedError`, Snip's own message: `uri=true` and `detect_types` in a URL, `isolation_level
  AUTOCOMMIT`, and engine options that would change output or storage (`EngineOptions.NotSupported`, and `echo`, `echo_pool`,
  `hide_parameters` and `server_side_cursors` when on).
- Not reproduced: SQLAlchemy's warning that a query argument is ignored without `uri=true`, which names its own source file.
- A Python literal other than None, True, False, a decimal number or a plain quoted string stays text, and of the texts that
  are no expression only names side by side are a `SyntaxError`.

## Licence

This folder translates parts of SQLAlchemy 2.1.10, confirmed MIT by BL-336 (`Documentation/Product/Upstreams/Csvkit.md`).
Whatever ships it carries this notice, from `LICENSE` at tag `rel_2_1_10`:

> Copyright 2005-2026 SQLAlchemy authors and contributors <see AUTHORS file>.
>
> Permission is hereby granted, free of charge, to any person obtaining a copy of
> this software and associated documentation files (the "Software"), to deal in
> the Software without restriction, including without limitation the rights to
> use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies
> of the Software, and to permit persons to whom the Software is furnished to do
> so, subject to the following conditions:
>
> The above copyright notice and this permission notice shall be included in all
> copies or substantial portions of the Software.
>
> THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
> IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
> FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
> AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
> LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
> OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
> SOFTWARE.
