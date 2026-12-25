# Snip.Eza.Metadata.UnitLibrary

File metadata: permissions, owners, sizes, timestamps, links, file types. Part of the eza port behind `snip list`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

A path no file can have ends in an `IOException`, never an `ArgumentException`: `NulInPathException` for NUL, and on Windows the error
number eza shows, which `WindowsPathRefusal` asks Windows for when .NET fails (ADR-0388).
