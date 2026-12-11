# Retro: relatives' gear follows the start type (v0.9.1)

## Task
The owner's request "spouses and siblings should not get endgame gear ... current gear should only apply for vassal and above starts" became v0.9.1 (D-013, D-014). P1-gear-01.

## Skills
- grill-me: helped. The pre-step gatekeeper raised the scope question (children, late parents) and the version number before code; the post-step gatekeeper said MATCHED.
- catwoman: helped. It downgraded round 2's only Medium to Low with evidence, rejected one review finding, and corrected the fix of three others (for example, it dropped an impossible null-set guard).
- batman and joker: helped. The review found S17: R3 trusted the outfitter's own tally, and vanilla's child clothes pass every armor and weapon check.
- robin: not triggered; no defect was investigated.

## What went wrong
- The first plan's R3 checks would have passed with the child path broken: thresholds, and a tally that only counted itself. Two plan-check rounds tightened the counts, but only the code review asked whether the world matched the tally. Evidence: plan S11, S17.
- The first seed probe used the wrong seed chain and gave families that did not match the R3 log. I had missed the ASO seed XOR in facts section 3. Evidence: plan step 5, S16.
- R3 waited for the owner's BLSE launcher to close; r3.ps1 refuses any Bannerlord process. This was correct behavior, not a defect.

## Process check
- Work, reading or an investigation that was not needed or was repeated: yes. Plan-check round 2 took 37 minutes; part of it re-read facts that round 1 had already settled. Evidence: workflow `gear-plan-check-round2`, 578k subagent tokens.
- An instruction that caused wrong or unexpected behavior: no.
- A missing instruction or project fact that caused trouble: yes. Nothing told the plan author that an R3 check must read world state, not the mod's own counters. Evidence: S17.
- A repeated review or handoff that added no value: no. Round 3 was short (7 minutes) and settled a real Low.

## Where the fix belongs
- docs/templates/plan-check-brief.md (proposal for the owner, after an Alfred check): add the question "Does each R3 expectation read the game's state, or only the mod's own report or counters?" Why: S17 would have been caught at plan time.
- Planner habit, no new rule: compute seeded expectations with the full seed chain from the facts file, and check one of them against a past R3 log before trusting the rest.

## Stats
- Iterations: 4 (plan-check rounds 1 and 2 NOT READY, review Medium S17). Wall time about 708 minutes, including waits for the owner.
- Tokens (transcript): main claude-opus-5-5 planner+implementer 1.28M in, 32.7M cached, 246k out. Workflows claude-opus-5-5: research 2.84M in, 231M cached, 1.15M out; plan-check 1.89M in, 101M cached, 724k out; review 393k in, 11.7M cached, 89k out. Gatekeepers: claude-sonnet-5-5 58k in; claude-opus-5-5 59k in.
- Result: R1 green, 360 tests; R3 7 of 7 PASS with log check ok; zip DLL equals the deployed DLL.

## Developer notes
