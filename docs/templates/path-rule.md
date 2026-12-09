---
paths:
  - "<glob of files the rule covers>"
---
# <Rule name>

- <One invariant that breaks silently if ignored.> -> `docs/<area>.md#pitfalls`
- <Second invariant.>
- <Third invariant.>

<!-- Add a test in scripts/check_conventions.py (PROJECT_CHECKS) or your test project that fails when the invariant breaks. Every glob must match at least one file. -->
