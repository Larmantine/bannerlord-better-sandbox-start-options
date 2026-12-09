# Review brief: <step id>

Reply in English only. Read-only. You did not write this code. Do not edit files.

## Read
- `git diff -- <paths>`, `<spec path>`, `<rule files>`.
- The plan's `## Settled findings` (`<plan path>`) are closed. Raise one again only with new evidence, and name its S-number.

## Questions
1. Does the code do what the spec says, rule by rule?
2. Correctness: wrong results, missed edge cases, errors.
3. Threads, caches and ordering: does any read-only path write? Is every cache invalidated?
4. Security: saved data, file input, network, packages (<your checklist>).
5. Simplify: what can be removed, merged or reused?
6. Batman questions (`.claude/skills/batman/SKILL.md`). Check the platform fact before you suggest cutting a rule.
7. Do the tests prove the rules, or only the code?
8. Joker questions on the changed method bodies (`.claude/skills/joker/SKILL.md`).

## Reply block
- Verdict: PASS | FAIL.
- Findings: at most 5, each `High|Medium|Low`, with file and line, the evidence and the fix.
