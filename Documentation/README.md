# Snip — Documentation

This folder is the `Documentation` shared project (`Documentation.shproj`), loaded
by `Snip.slnx`. It produces no build output; it exists so the product and planning
material is visible and editable from Solution Explorer rather than living as loose
files nobody opens.

## Layout

| Path | Holds |
| --- | --- |
| `Overview.md` | What Snip is, at more length: what each command ports and what could come next. |
| `Product/` | What Snip is and what it must do: `Project-Brief.md`, `Technical-Requirements.md` and, in `Upstreams/`, one intake file per upstream taken in so far. |
| `Planning/` | How and when it gets built: `Roadmap.md`. Work items live on the task board in `Tasks/`, not here. |
| `Planning/Decisions/` | Architecture Decision Records (ADRs), one file per decision, indexed by its `README.md`: ADR-0001 (`Snip.slnx` and the Curl-style layout), ADR-0002 (upstream-exact options), ADR-0003 (licences first), ADR-0004 (upstream isolation) and ADR-0005 (vertical slice first). |
| `Wiki/` | Cross-cutting explanations and the glossary: one term, one meaning, one name in code. Kept in the repository, not the GitHub Wiki, so it changes with the code. `Wiki/Home.md` lists its pages. |

## Adding a document

Drop a `.md` (or `.puml` / `.drawio`) file anywhere under this folder. The item
globs in `Documentation.projitems` are recursive, so it appears in Solution
Explorer on the next project reload — no project file edit needed.

A new design or behaviour decision gets the next ADR number under
`Planning/Decisions/` and a line in its `README.md` (CLAUDE.md, "Decisions").
