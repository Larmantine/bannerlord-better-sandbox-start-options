# Retrospective template

Write one file per session or per HARNESS step: `.claude/retros/<date>-<short-task>.md`.
Record only what happened in that session. Quote the skill line or file that misled you.
If a skill worked as written, say so in one line. Do not invent problems.
Do not edit any skill while you write the retro. Fixes wait for owner approval.

## Task
<one line>
## Skills
<name>: helped / misled / missing a step / not triggered although needed
## What went wrong
- <what happened>. Evidence: <file:line, review comment, failing command>
## Process check
Answer yes or no. Give evidence for every yes.
- Work, reading or an investigation that was not needed or was repeated: <yes|no>. <evidence>
- An instruction that caused wrong or unexpected behavior: <yes|no>. <evidence>
- A missing instruction or project fact that caused trouble: <yes|no>. <evidence>
- A repeated review or handoff that added no value: <yes|no>. <evidence>
## Where the fix belongs
- skill <name>, section <...> | docs/<file> | rule <file> | test | code: <one line why>
## Stats
<models, roles, tokens and iterations, as in docs/dev-stats>
## Developer notes
<left empty for the owner>
