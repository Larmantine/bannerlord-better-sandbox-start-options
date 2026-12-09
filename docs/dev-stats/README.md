# Development statistics

Read when you finish a step, write a retro, or hand work to another model. Track, for every step:
- which model did what;
- how many tokens it used;
- how many iterations it needed to pass.

## Files

| File | One row per | Purpose |
| :--- | :--- | :--- |
| `steps.csv` | Step | What was done, by whom, how many iterations, how it ended. |
| `usage.csv` | Step x model x role | Token use per model and role within a step. |

Both files are append-only. Add rows at the end. Never rewrite old rows, except to fix a mistake. Never put names, e-mail addresses or other personal data in them.

## `steps.csv` columns

| Column | Meaning |
| :--- | :--- |
| `step_id` | `P<phase>-<short>-<nn>`. It matches the plan step. |
| `date` | Date the step finished, `YYYY-MM-DD`. |
| `phase` | Phase id, or `meta` for process work. |
| `step` | Short description. Name the decision ids it implements. |
| `lead_model` | The model that did most of the work. Use `machine` for unattended runs. |
| `lead_tool` | The tool that ran the lead model. |
| `iterations` | Attempts until the step's "Done when" passed. |
| `iteration_causes` | Why each extra attempt was needed, separated by `;`. |
| `wall_min` | Minutes from the start of the step to its finish. |
| `outcome` | `done`, `partial`, `reverted` or `abandoned`. |
| `evidence` | A commit, plan, decision, retro or run folder. |

## `usage.csv` columns

| Column | Meaning |
| :--- | :--- |
| `step_id` | Same id as in `steps.csv`. |
| `model` | Exact model id. |
| `tool` | The tool that ran the model. |
| `role` | `planner`, `implementer`, `reviewer`, `plan-checker`, `gatekeeper`, `research`, `tests` (join with `+`). |
| `messages` | Model responses counted for this role. |
| `tokens_in` | New prompt tokens: input plus cache writes. |
| `tokens_cached` | Prompt tokens read from cache. Count them anyway. |
| `tokens_out` | Output tokens, including thinking. |
| `token_source` | `transcript` (exact), `cli-json` (worker wrapper), `ui`, `estimate` or `unknown`. Leave token columns empty when `unknown`. |

## What counts as an iteration

- An iteration is one attempt that ends in a verification: build and tests, a script gate, a long run, a review pass, or the owner's check.
- Count **1** when the first attempt passes everything.
- Add **1** each time the step goes back for more work: a failed build or test, a failed run, a high or medium review finding, a plan-check revision, an owner correction.
- A minor finding fixed in seconds does not count. Name it in `iteration_causes`.
- A step whose approach is thrown away gets `outcome = reverted`. Log its replacement as a new step.

## How to get the numbers

- **Planner tool (exact):** read the session transcript token totals for the step window. Subtract subagent rows from the total for the main-session row. Command: `powershell -NoProfile -ExecutionPolicy Bypass -File scripts\dev_stats_claude_tokens.ps1 -Transcript "$env:USERPROFILE\.claude\projects\C--Projects-bannerlord-sandbox-customization\<sessionId>.jsonl" -IncludeSubagents` (add `-Since` and `-Until` for one step).
- **Workers through `scripts/run_agent.py`:** the wrapper writes the `usage.csv` row itself.
- **Other tools:** copy what the usage screen shows (`ui`). If it shows nothing, write `unknown`. Never invent numbers.

## When to log

- At the end of every step, before the post-step gatekeeper, whichever model ran it.
- Each retro ends with a `## Stats` section that sums its steps: iterations, tokens per model, wall time.
