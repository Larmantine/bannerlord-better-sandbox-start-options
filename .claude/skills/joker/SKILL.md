---
name: joker
description: Inspect changed method bodies for duplicated logic, impossible-case handling, hidden failures and case-by-case branching. Use in every code review and as the coder's own check before handover. Paste into briefs for tools that have no skills.
---

# Joker

Read the bodies of the changed methods, not only their signatures. Each "yes" is a finding, with file and line.

1. Is the same knowledge, rule or responsibility implemented in more than one place?
2. Does the code handle a case that cannot occur when the system works correctly? Check the platform fact before you call a case impossible.
3. Does the code hide a failure instead of showing it? Examples: an empty catch, a silent default, a swallowed error.
4. Does one method or class hold a lot of case-by-case logic in branches?

Do not invent problems. If the code passes, say so in one line.
The planner checks the findings with Catwoman (`.claude/skills/catwoman/SKILL.md`) before anyone acts on them.
