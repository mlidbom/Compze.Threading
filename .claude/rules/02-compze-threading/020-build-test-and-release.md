# Building, testing and releasing

## Build and test

```powershell
dotnet build Compze.Threading.slnx       # zero warnings: read the count it ends with
dotnet test Compze.Threading.slnx --no-build
```

Performance specifications (the harness's `TimeAsserter`) read two environment variables: `COMPZE_PERFORMANCE_TESTS_STRESS_TEST_ONLY`
set to `true` runs them as stress tests, their time limits not asserted, and `COMPZE_MACHINE_SLOWNESS` multiplies the limits. A
plain local `dotnet test` sets neither, and enforces the limits as written.

## Releasing

Not set up in this repository yet: CI and publishing come next. Until then, no family is released from here, and none
from Compze.Utilities either: the three families left it on 2026-12-19.
