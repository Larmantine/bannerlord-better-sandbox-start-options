# Plan-check READY before coding

**Principle:** when the gatekeeper says HARNESS YES, an independent model checks the plan until it says READY. Only then does anyone code.

**Why:** one plan-check found four high defects (a wrong data class, contradicting rules, a stale overlay, a timer that breaks when paused) before a line was written.

**Evidence:** <link to a plan-check result>, `docs/RULES.md` section Method.

**Applies to:** risky steps. Use the Batman questions (`.claude/skills/batman/SKILL.md`) so the check stops at real blockers.
