# Plan-check brief: <plan name>

Reply in English only. Read-only. You did not write this plan. Do not edit files.

## Read
- `<plan path>`, `<spec path>`, `CLAUDE.md`, decisions <ids>.
- The plan's `## Settled findings` are closed. Raise one again only with new evidence, and name its S-number.

## Questions
1. Does every step have a checkable "Done when"?
2. Is every search, loop and rebuild bounded?
3. Do any rules contradict each other or a recorded decision?
4. Is every rule visible to the user?
5. Are there thread, cache or save-data risks the plan does not name? Check the platform fact, not the plan's claim.
6. Apply the Batman questions (`.claude/skills/batman/SKILL.md`). Stop at real blockers.
7. If the plan fixes a bug, apply the Robin questions (`.claude/skills/robin/SKILL.md`).

## Reply block
- Verdict: READY | NOT READY.
- Findings: at most 8, each `High|Medium|Low`, with the plan line it concerns, the evidence and the fix.
