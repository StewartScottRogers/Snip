---
id: BL-928
title: Sort the open tasks by the rule of what becomes a task
priority: High
assignee: Claude
pipeline: docs
depends-on: []
touches: [Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-24
completed: 2026-12-24
---
# BL-928 — Sort the open tasks by the rule of what becomes a task

## Goal

Every task in `Backlog` and `Deferred` passes the rule of ADR-0395, and what does not is a line in `KnownDifferences.txt`.

## Context

Stewart adopted the rule on 2026-12-24 and asked for the board to be sorted by it. On that day 91 tasks were in Backlog and 209 in Deferred; about 1.5 new ones came for each one finished. Read the rule in `.claude/skills/task-board/SKILL.md`, "What becomes a task".

Read each task file, not only its title. A task that fails the rule is not deleted: its difference goes into the list, and the file moves with the board script and a reason that names ADR-0395. Say in Notes where such tasks end up, so that they do not count as open work. Tasks about our own tools and tests stay when they protect a result, such as a test that fails now and then. Tasks of one cause become one. In doubt, keep the task. BL-919 and BL-915 are High and stay.

## Acceptance criteria

- [x] Notes give the counts before and after: kept, merged into another, and turned into a line in the list, by state and priority.
- [x] Each task that was not kept has its line in `KnownDifferences.txt`, or a reason why it needs none.
- [x] No task about security, lost data, a crash or a hang was dropped: a second reader checked the dropped ones against the rule.
- [x] `/task-check` finds no problem that this task caused; any other finding is named in Notes with its cause.

## Notes

**Where the closed tasks are.** In `Done`, and in its archive later: the board has no other place that does not count as open. Each went there with the board script, its criteria replaced by one that says why nothing is left to do, the old criteria kept under its Notes, and a last Log line that begins "Not built" or "No open work" and names ADR-0395. So `Done` holds work that was not built: that Log line tells it apart. If somebody meets such a difference, file a new task and name the old one.

**Counts**, for the board at 2fbd83b4, without the tasks then in `Doing` (BL-758, BL-915, BL-919 and this one):

| | Backlog, Normal | Backlog, Low | Deferred, High | Deferred, Normal | Deferred, Low | All |
|---|---|---|---|---|---|---|
| Before | 94 | 1 | 1 | 13 | 198 | 307 |
| Closed, a line in the list | 18 | 0 | 0 | 0 | 124 | 142 |
| Closed, no line needed | 0 | 0 | 0 | 0 | 6 | 6 |
| Closed, the work was already done | 0 | 0 | 1 | 13 | 1 | 15 |
| Merged into another | 6 | 0 | 0 | 0 | 11 | 17 |
| Kept | 70 | 1 | 0 | 0 | 56 | 127 |
| After, by state | 79 | 0 | 0 | 0 | 48 | 127 |

- BL-937 was filed beside these (see BL-791 below), so 128 are open, with 80 in Backlog.
- BL-251 is Low and was in Backlog only because BL-690 needed it, so it went to Deferred.
- Nine Low tasks meet the rule and were raised to Normal and put in Backlog, each with the reason in its Notes: BL-302, BL-640, BL-665, BL-720, BL-726, BL-741, BL-752, BL-755 and BL-927. No priority was lowered.
- The list grew by 121 lines, two of them from BL-572. 16 closed tasks had a line already, and some tasks of one cause share a line.
- Closed without a line: BL-551, BL-566, BL-582 and BL-829 are clean-ups with the same output, BL-806 is about memory that is bounded, and BL-034 is about our board script, whose cause is gone. The 15 already done were split into, or doubled by, tasks that are all in Done.
- Merged: BL-735, BL-797 and BL-895 into BL-732; BL-788 into BL-744; BL-926 into BL-745; BL-770 into BL-783; BL-917 into BL-916; BL-874 into BL-872; BL-850 into BL-694; BL-628 into BL-627; BL-769 into BL-920; BL-346, BL-437, BL-444, BL-507, BL-530 and BL-599 into BL-870. The tasks they went into hold their measurements and criteria.
- BL-711 was narrowed to directories on another device under `snip disk -x`; its missing log lines are in the list.

**How the rule was read.** Kept, beside security, lost data, a crash, a hang and a wrong result in ordinary use: an option, key or format that the upstream documents and people use, when snip lacks it, because that is the port itself and not a difference found beside it; and work on our own tools and tests that protects a result. Closed: the words, order or colour of an error, the order of things that compare as equal, last digits, damaged or absurd input, rare combinations of options, and refusals with a message of what hardly anybody asks for.

**Second reader**, 2026-12-24: checked all 186 closed tasks from their text before the sorting. 174 agreed, 6 were reopened and 6 lines were corrected.
- Reopened, in doubt or because the reason did not hold: BL-665, BL-720, BL-726, BL-752, BL-755 and BL-927. Their files were restored as they were, then raised as above. BL-726 was narrowed to which of two rows is replaced; its other half is a line in the list.
- Lines corrected: BL-609, BL-611, BL-759, BL-791, BL-802 and BL-901.
- `includeIf`, part of BL-791, had never been measured. It gives a wrong git status in ordinary use, and so does a plain `include`, so BL-937 was filed for both.
- BL-870 also took the outdated comments that BL-488, BL-551, BL-566 and BL-611 leave.
- The line about the terminal UI of `snip disk` no longer says that `style:` and `sorting:` are not read: BL-547 did that.

**Board check** on 2026-12-24, after the corrections: two findings, neither caused by this task.
- More than one task in `Doing`: parallel lanes run, each with its own task.
- Gaps in the IDs, BL-834 to BL-840: no task file had them on `work/dark-factory` before this task either. BL-841 to BL-844 were filed in one commit early on 2026-12-24, while the board there still ended below BL-834. Why the numbers between were passed over was not found: no commit message since 2026-12-22 names them. IDs are never reused, so the gap stays.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 8bf8da08 980d9417 c5f909fa cd0b6e9a.
- 2026-12-24: Doing -> Backlog. Criterion 4 cannot hold as written: parallel lanes always put several tasks in Doing, which the check reports. The coordinator decided under Stewart's delegation to ask for no problem that this task caused.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 8bf8da08 980d9417 c5f909fa cf0f8d2e.
- 2026-12-24: Doing -> Done. The open tasks are sorted by the rule of ADR-0395: of 307, 127 stay open, 163 are closed and 17 merged; a second reader checked the closed ones.
