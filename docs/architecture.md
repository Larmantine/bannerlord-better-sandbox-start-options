# Architecture lessons

Four lessons that cost real time in practice. They apply to engines, servers and apps.

## Summary

- Put decisions in pure code. Keep the outer layer thin.
- Where the platform calls your code in parallel, read-only paths read and one thread writes.
- Every cache has an explicit invalidation.
- Check the platform fact before a simplification removes a safety rule.

## 1. Functional core, imperative shell

- **Core:** pure functions and plain data. No engine, framework, network or clock. Tests link the core directly.
- **Shell:** a thin layer that reads platform state, calls the core, and writes the result back.
- Example: `PriceMath.Discount(price, tier)` is pure and has unit tests. `CheckoutHandler` reads the cart, calls `PriceMath`, saves the order.
- Test: the core compiles in the test project with no platform reference.

## 2. Parallel callers: read-only queries, single-thread writes

- If the platform calls a hook from several threads (a model, a request handler, a render pass), that hook only reads.
- Build, rebuild and mark-dirty work happens on one known thread (a tick, a queue worker, startup).
- A query that needs missing data returns the last built result, or a safe default, and records a request.
- Hidden writes hide inside platform calls (a lookup that fills a cache). List such calls in a path rule and test for them.
- Test: a source test fails when the read-only folder contains a forbidden call (`scripts/check_conventions.py`, `PROJECT_CHECKS`).

## 3. Caches need invalidation

- Name every cache. Name what clears it.
- When state changes, call the invalidation in the same place. Example: after a position class changes, call the platform's "refresh cached value" call. Without it the old value stays.
- A cache the platform owns is still your problem. Find it before you debug the symptom.

## 4. Check the fact before you simplify

- A rule that looks needless may rest on a platform fact (threads, caching, order of events).
- Before you cut a safety rule, find the fact it rests on. Read the source or run a test.
- Lesson: a review asked whether a rule guarded against concurrency that "does not exist". The rule was cut without checking. A later review found the platform did run the code in parallel.
- The Batman questions apply, with this addition: what does the platform do?
