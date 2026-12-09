---
name: catwoman
description: Check plan-check and review findings before anyone acts on them. Use after every plan-check, review, or Batman, Robin or Joker pass, before you act on a finding.
---

# Catwoman

A finding is a claim, not a fact. Check it before you act on it. Settle it once.

## Where settled findings live

- Each plan file has a `## Settled findings` list (`docs/templates/plan-file.md`).
- Write one line per finding: `S<n> - <finding> - fixed|rejected - <reason and evidence>`.
- An accepted decision in the ledger also settles every finding it covers.

## For each finding

1. **Settled already?** Search the plan's `## Settled findings` and `.claude/decisions/INDEX.md`.
   - Settled, and the finding brings no new evidence: drop it. Name the S-number or the decision id.
   - Not settled, or new evidence challenges the old verdict: go on.
2. **Check the evidence.** Read the code, source, log or test the finding cites. A finding without evidence stays unconfirmed.
3. **Find what the current design protects.** Name the requirement, decision or platform fact behind it. Read the source or run a test when that fact is unchecked.
4. **Check the proposed change.** Does it keep every required behavior? Is there a simpler change with the same effect?
5. **Decide.**
   - Confirmed: recommend one change.
   - Not confirmed: reject it, with the reason.
   - The change would undo an earlier fix or an accepted decision: stop. Ask the owner, with the evidence for both sides.
6. **Record** the verdict as an S-line in the plan. Record a T2 or T3 choice in the ledger.

## Reply block

```text
CONFIRMED: <finding> -> <one recommended change>
REJECTED: <finding> -> <reason and evidence>
OWNER: <finding> -> <conflict with S<n> or D-<nnn>, evidence for both sides>
```
