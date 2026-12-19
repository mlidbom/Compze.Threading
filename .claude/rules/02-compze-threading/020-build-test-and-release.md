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

## Releasing a family

A family's packages are released together at the version `ReleaseFamilies.props` gives it, by pushing the tag
`<family>/v<version>`. `threading-head` decides each release.

1. **Prepare on the work branch,** after its last merge of main: `C-Prepare-Release -Family <family>` raises the
   family's version, minor by default, `-Patch` for fixes alone, and gives each of its packages' CHANGELOG.md a heading
   `## <version>`. Under each, write what changed for a consumer of that package: every package of the family is
   released at that version, whatever changed. Commit.
2. **Check it as publishing will:** `C-SimulateRelease -Family <family>` packs the family and runs
   `.github/scripts/check_the_release.py` on it, and shows the release notes.
3. **Verify:** push the branch, then `C-Verify-ReleaseCommit`, which runs CI on the pushed commit and requires it to pass
   with no warnings.
4. **The go:** send `threading-head` the SHA, the family and version, and the evidence. On its go, fast-forward main to
   the SHA, push main, then push the tag on it. The tag starts `.github/workflows/publish.yml`, which requires a passed CI
   run of the commit, packs the family and checks it, publishes it to the shared feed, and makes the GitHub release once
   the shared feed serves it.
5. **Follow it:** `C-Wait-ForReleaseToFinishPublishing` returns once the shared feed serves the release; then tell
   `threading-head`. Nothing waits for the `nuget-org` job: it fails until nuget.org, which has locked Magnus's account
   since 2026-12-10, trusts this repository's publishing. A failed one can be rerun later with `gh run rerun <id> --failed`.

A family that depends on another family's package needs that version published first: the release check refuses a
dependency that no feed serves. `C-Pack` packs at a trial version, for a consumer to try a build before its release.
