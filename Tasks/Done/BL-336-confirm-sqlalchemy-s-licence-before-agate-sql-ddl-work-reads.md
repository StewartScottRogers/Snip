---
id: BL-336
title: Confirm SQLAlchemy's licence before agate-sql DDL work reads it
priority: Normal
assignee: Claude
pipeline: docs
depends-on: []
touches: [Documentation/Product/Upstreams/Csvkit.md]
requirement: none
created: 2026-12-18
completed: 2026-12-18
---
# BL-336 — Confirm SQLAlchemy's licence before agate-sql DDL work reads it

## Goal

Documentation/Product/Upstreams/Csvkit.md records SQLAlchemy's licence, release and evidence, so the Snip.Csvkit.Agatesql tasks may read SQLAlchemy's DDL compiler source (ADR-0003).

## Context

csvsql's CREATE TABLE output is agate-sql 0.7.3's `to_sql_create_statement` compiled by SQLAlchemy's dialect DDL compilers (ADR-0153). agate-sql is MIT (recorded). SQLAlchemy's licence is not yet recorded, so no task may read its source until this one lands. Read the licence file of the SQLAlchemy release that csvkit 2.2.0's metadata (`setup.py`, `sqlalchemy`) resolves on PyPI today, and say which release that is. Do not read any other SQLAlchemy source.

## Acceptance criteria

- [x] Csvkit.md has a section stating SQLAlchemy's release, its licence and the file and copyright line that evidences it, and states what notice a port that translates its source must carry.
- [x] Csvkit.md names the SQLAlchemy built-in dialects of that release (the `--dialect` choices of csvsql), checked from its documentation.

## Notes

Docs only; no code changes.

## Log

- 2026-12-18: Created (BL-158).
- 2026-12-18: Backlog -> Doing. Criteria at claim: ca65b08c 78ad4dce.
- 2026-12-18: SQLAlchemy 2.1.10 (PyPI latest; csvkit 2.2.0 wants `sqlalchemy`, agate-sql 0.7.3 `>=1.4`) is MIT per `LICENSE` at `rel_2_1_10` and PyPI metadata; dialects from docs.sqlalchemy.org/en/21/dialects and csvkit's csvsql.py/csvsql.rst. No SQLAlchemy source read.
- 2026-12-18: Doing -> Done. Csvkit.md records SQLAlchemy 2.1.10 as MIT with its LICENSE evidence, required notice and the five built-in dialects
