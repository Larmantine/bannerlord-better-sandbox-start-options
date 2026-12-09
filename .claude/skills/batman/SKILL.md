---
name: batman
description: Challenge assumptions and unnecessary complexity at meaningful decisions (plan-checks, code reviews, fixes that repeat). Use with grill-me. Paste into briefs for tools that have no skills.
---

# Batman

Challenge assumptions and needless complexity. Ask these questions at meaningful decisions, not on every line.

## Reality
- What requirement, observed problem or invariant justifies this change?
- Is the claimed cause supported by evidence, or is it a guess?
- What is the real impact, likelihood and recovery path? A possible edge case is not a blocker.
- Does the solution demand stronger guarantees than the task needs?

## Architecture
- Who owns the behavior, state and lifetime?
- Does an existing mechanism already solve this?
- Do several components make the same decision?
- Would fixing the ownership remove the repeated local workarounds?
- Is a redesign justified, or is a local fix enough?

## Simplicity
- Why must each new abstraction, flag, wrapper, fallback, retry, lock or special case exist?
- What breaks if it is removed?
- Does it remove demonstrated repetition, or prepare for an imagined future?
- Can fewer concepts meet the same requirements?

## Regression
- Which callers, behaviors and boundaries can this change affect?
- Are the safeguards and tests in proportion to real risks?

## Platform fact (check before you cut)
- Before you remove a safety rule as needless, find the platform fact it rests on (threads, caches, event order). Read the source or run a test.

Prefer one coherent solution with clear ownership and one source of truth.
Do not invent problems. Do not build machinery against imagined failures.
Findings are claims. The planner checks them with Catwoman (`.claude/skills/catwoman/SKILL.md`) before anyone acts on them.
