# Building, testing and releasing

## Build and test through the C-* commands

Every build and test run goes through the development commands in `DevScripts/`, which CI runs too. Load your checkout's
own, in PowerShell 7 at its root, and run them in the same session:

```powershell
. ./load-development-commands.ps1
C-Build                     # zero warnings: read the count in its last line, which covers every project
C-Test -NoBuild             # every specification; -Filter, -Iterations and the rest: Get-Help C-Test -Full
```

`C-Get-Commands` lists them. In Bash: `pwsh -NoProfile -Command '. ./load-development-commands.ps1; C-Test'`, whose exit
code is 1 when the command failed.

Performance specifications (the harness's `TimeAsserter`) read two environment variables: `COMPZE_PERFORMANCE_TESTS_STRESS_TEST_ONLY`
set to `true` runs them as stress tests, their time limits not asserted, and `COMPZE_MACHINE_SLOWNESS` multiplies the limits.
C-Test runs them as stress tests unless the first is set; CI sets them to `true` and `5.0`. To assert the limits, set
`COMPZE_PERFORMANCE_TESTS_STRESS_TEST_ONLY` to `false`.

## CI

`.github/workflows/ci.yml` runs C-Build and C-Test on pushes to main and pull requests: on Linux in Release and on Windows
in Debug. A push to another branch starts none: `gh workflow run ci.yml --ref <branch>` does. A push to main that changes
only `.aigents/` starts none either.

## Releasing

Not set up in this repository yet: publishing comes next. Until then, no family is released from here, and none from
Compze.Utilities either: the three families left it on 2026-12-19.
