---
name: robin
description: Check a bug fix before you write it, and stop investigations that go in circles. Use when a step fixes a defect, a failing test or wrong behavior, and before you investigate a problem again.
---

# Robin

Fix the cause, not the symptom. Do not repeat a failed investigation without something new.

## Before you investigate

1. **Did an earlier investigation fail to find the cause?** Search the progress log, the retros and the plan with `grep`.
   - Yes, and you have no new evidence and no untested hypothesis: stop. Tell the owner what was tried and what is still unknown.
2. **Did this step's change cause the failure?**
   - No: record the failure, its evidence and your verdict in the progress log. Do not investigate it again without new evidence. If it blocks a required check, ask the owner.
3. **Investigate.** Name the expected and the observed behavior. Reproduce the problem. Trace the data and control flow to the cause.
   - The cause stays unknown: stop and ask the owner. Do not guess a fix.
   - The cause is known: search for other places with the same cause.

## Before you fix

Answer each question with evidence. Each "yes" is a finding.

1. Is the first invalid state still unknown, or the reason the system allowed it?
2. Does the fix rest on an assumption instead of a shown cause?
3. Does the fix treat a symptom instead of the root cause?
4. Does the fix patch single cases, when a change of design or ownership would remove the whole class of problem?

Check the findings with Catwoman (`.claude/skills/catwoman/SKILL.md`). Write the fix only after every confirmed finding is answered.
