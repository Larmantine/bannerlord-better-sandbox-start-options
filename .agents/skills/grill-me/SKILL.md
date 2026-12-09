---
name: grill-me
description: >-
  Run an independent pre-step and post-step gatekeeper check (HARNESS and GRILL-ME triage).
  When triggered, or when invoked on a plan or design, question every assumption and open branch one by one before coding.
---

# Gatekeeper and Grill-Me

Default to `NO` for both `HARNESS` and `GRILL-ME`. Ceremony needs a reason. Skipping it does not.

## Pre-step gatekeeper

Before every step, start one fresh, independent subagent (the gatekeeper).

- Give it only the step text, the files the step touches, and `CLAUDE.md`. Never give it this conversation.
- Wait for its verdict.
- It answers two questions in at most 8 lines:
  1. **HARNESS:** does this step need the six-step cycle (plan file, plan-check, ledger, review)?
     - `YES` only for a one-way door or a costly mistake: a saved-data or file schema, a metric definition used by baselines, a public contract, a new dependency, platform patching, deployment, overwriting work. Also `YES` for more than about 3 files with unclear boundaries.
     - Otherwise `NO`: implement directly, run R1, move on.
  2. **GRILL-ME:** should the owner be questioned hard before coding?
     - `YES` only if the step rests on an unchecked fact (a platform API, real behavior, a gate number, the cause of a bug) or on an owner choice not yet in the ledger.
     - If `YES`, list at most 3 questions. Each is a concrete fact to check or a choice for the owner, with the cheapest way to settle it.
     - Otherwise `NO`.

## Output format

```text
HARNESS: YES|NO, then one-line reason
GRILL-ME: YES|NO, then one-line reason
QUESTIONS: (only if GRILL-ME is YES)
AFTER: (only after the step) MATCHED|ESCALATE|OVERKILL, then one-line reason
```

## Acting on the verdict

- **NO and NO:** implement directly, run R1, move on.
- **HARNESS YES:** follow the six-step cycle in `README.md`: plan file in `docs/plans/`, fresh plan-check until READY, T2 and T3 choices in `.claude/decisions/ledger.md`, independent review.
- **GRILL-ME YES, or invoked on a plan:**
  1. Settle every code, platform or behavior question yourself first, with the cheapest check (read the source, grep, run a test). For a bug, use the Robin questions (`.claude/skills/robin/SKILL.md`).
  2. For owner choices and open branches, ask the owner one question at a time. Give your recommended answer. Settle dependent decisions first.
  3. Record accepted T2 and T3 choices in the ledger.

## Post-step gatekeeper

After the step, start one fresh subagent with only the step text, the diff and `CLAUDE.md`.

- Check: did the work match the chosen mode, did anything become a one-way door, was any ceremony wasted?
- Report one line: `AFTER: MATCHED|ESCALATE|OVERKILL, then one-line reason`. Recommend the mode for the next step.
