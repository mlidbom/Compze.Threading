# Building, testing and releasing

## Build and test

```powershell
dotnet build Compze.Threading.slnx       # zero warnings: read the count it ends with
dotnet test Compze.Threading.slnx --no-build
```

Performance specifications (the harness's `TimeAsserter`) read two environment variables: `COMPZE_PERFORMANCE_TESTS_STRESS_TEST_ONLY`
set to `true` runs them as stress tests, their time limits not asserted, and `COMPZE_MACHINE_SLOWNESS` multiplies the limits. A
plain local `dotnet test` sets neither, and enforces the limits as written. CI sets them to `true` and `5.0`.

## CI

`.github/workflows/ci.yml` runs on pushes to main and pull requests: the build and every specification, on Linux in
Release and on Windows in Debug. A push to another branch starts none: `gh workflow run ci.yml --ref <branch>` does. A
push to main that changes only `.aigents/` starts none either.

## Releasing

Not set up in this repository yet: publishing comes next. Until then, no family is released from here, and none from
Compze.Utilities either: the three families left it on 2026-12-19.
