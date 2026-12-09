# Working rules (owner, 2026-12-09)

This page wins over any other process page where they differ. `CLAUDE.md` still holds the project rules.

## Roles
| Role | Who |
|---|---|
| Planner and checker | Claude Opus 5.5 (main session). Writes plans, specs and checks. Checks results. Reports to the owner |
| Brief drafter | Claude Opus 5.5 (main session), until the owner assigns a worker |
| Step paperwork | Claude Opus 5.5 (main session) |
| Coder | Claude Opus 5.5 (main session). The owner may assign worker CLIs through `scripts/run_agent.py`, as in Calradia Scorched & Bound |
| Tests, search, build | `scripts/r1.ps1` (no model) |
| Gatekeeper | A fresh Claude Sonnet 5.5 subagent that sees only the step text, the touched files and `CLAUDE.md` |
| Plan-check and code review | A fresh Claude Sonnet 5.5 subagent. A different model than the coder |
| Design and screenshot review | The owner |

- Tests come from the spec, not from the code. The writer of the code does not change a failing test.
- A model does not review its own code.
- Only one tool edits files at a time.
- If a coder fails the same step twice, switch to the strong model or another tool.
- Data fetching goes to a cheap model. The planner fetches only trivial facts and this repository's own files.
- Do not trust a worker report. Check the diff, the tests and the logs.
- A silent worker: inspect it after 15 minutes.

## Quota
- Check the weekly quota before each delegated step (`scripts/run_agent.py` warns at 50 %).
- At 50 % or more, ask the owner before you use that tool.
- Log the tokens of every run in `docs/dev-stats/usage.csv`.

## Method
- Run the pre-step gatekeeper before every step, including design and research steps. Settle every GRILL-ME question before coding.
- For an owner choice, ask one question at a time, with a recommended answer.
- When HARNESS is YES, an independent plan-check must say READY before coding.
- Run the post-step gatekeeper after every step. Log both verdicts in the progress log.
- Every code review also checks simplification: what can be removed, merged or reused. Run it in the same pass.
- Plan-checks and reviews use the Batman questions (`.claude/skills/batman/SKILL.md`). Paste the skill text into briefs for tools that have no skills.
- Code reviews also use the Joker questions on changed method bodies (`.claude/skills/joker/SKILL.md`). The coder runs them too, before handover.
- Check every plan-check and review finding with Catwoman (`.claude/skills/catwoman/SKILL.md`) before you act on it. Record the verdict in the plan's `## Settled findings`.
- A settled finding comes back only with new evidence. A fix that would undo an earlier fix or an accepted decision goes to the owner.
- Before you fix a bug, run the Robin questions (`.claude/skills/robin/SKILL.md`).
- Use the security checklist when a step touches saved data, file input, network or packages: save compatibility after mod removal, input validation of preset files (P4), no new package without a T3 decision.
- Write documents and briefs in plain short English: one instruction per sentence, 20 words or fewer, one term per concept.

## Data and charts
- Keep run data, reports, logs, charts and screenshots in `artifacts/` (git-ignored). One folder per run: `artifacts/<name>-<date>/`.
- Do not keep them in temp or user-profile folders. Copy a run into `artifacts/` when it ends.

## UI sketches
- Before coding any new UI element, draw it on real screenshots in the platform's own style. Keep the sketch in `artifacts/ui-sketches/`.
- The owner approves the sketch before implementation.

## Fresh chats
- The planner says when a fresh chat saves tokens, with one reason, at the end of a step. The owner starts it.
- Recommend one when the step is accepted, `docs/STATE.md` is current, and one of these is true:
  - the chat was already summarized;
  - this chat holds much context the next step does not need, for example other files;
  - a fresh agent would judge the next step better, because it did not see this work;
  - a phase ends.
- Stay in this chat when a step, review or job is unfinished, an owner question blocks the next step, or the next step needs facts that exist only in this chat.
- Before the recommendation, write all decisions and facts into the repository.
- First message of the new chat: "Read docs/STATE.md and docs/RULES.md. Do the next brief. Open only the files it names. Check the quotas first. Stop and ask if a decision is mine."

## Escalation and judgment
- When complexity grows, reconsider the design, the remaining steps, the agent boundaries and the verification.
- If fixes keep coming from the same design, reassess the design before the next fix.
- Do not repeat a failed investigation without new evidence or an untested hypothesis. Tell the owner what was tried instead (`.claude/skills/robin/SKILL.md`).
- When an action fails, resolve the failure before you go on. Do not repeat a side effect that already happened, such as a commit, a push, a sent message or a data change.
- A consequential deviation from the approved design, requirements or guarantees needs owner approval, also during review and testing. Ordinary implementation details stay with the agent.
- Do not reverse steps without owner approval.
- Respect informed owner decisions, including accepted technical debt. Do not reopen them without materially new evidence. Do not create unsolicited follow-up tasks.
- Skip an instruction that adds no value only with judgment. Record each omission and its reason for the retro. Never bypass owner approval, agreed requirements or authority limits. Explicit owner instructions win.
- Keep work on the task branch until the owner approves a merge. The main branch holds approved releases.
- When the owner says "consider", discuss before you add anything.

## Retrospectives
- Write a retro at the end of every session and after every HARNESS step (`.claude/retros/TEMPLATE.md`).
- Record only what happened, with evidence. Quote the line or file that misled you.
- Do not edit a skill while you write the retro. The owner approves fixes. They become later steps.
- Weekly batch with the owner: read the week's retros together. Change a rule, skill or doc only when two sessions point at the same problem, or a defect is found. Prefer clarifying or deleting a line to adding one. Turn a checkable lesson into a test.
- Before you show the owner a change to a rule, skill, template, hook or doc, check it with Alfred (`.claude/skills/alfred/SKILL.md`).

## Hooks
- Hooks in `.claude/settings.json` warn. One end-of-turn check sends the agent back once when code changed without paperwork.
- Worker CLIs start through `scripts/run_agent.py`. A hook warns when they do not.
- To pause the end-of-turn check (playtest, pause), create `.claude/hook-state/playtest-mode`. Delete it after.
- Settings: `scripts/harness_config.json`.

## Knowledge and review
- Silent invariants go in a path rule (`.claude/rules/`) plus a test.
- Area docs are present tense: Summary, How it works, Key files, Pitfalls, Not built yet (`docs/templates/area-doc.md`).
- Repeated recipes become a project skill (`docs/templates/project-skill.md`). Write a skill when a recipe comes up a second time.
- Owner review card after each coded step (`docs/templates/owner-review-card.md`): boundary, invariant, failure.
- Principles: `docs/principles/README.md`.
