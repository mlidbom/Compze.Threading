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

A release publishes each package whose version, the `<Version>` in its project file, no release has published yet:
each whose tag, `<package>/v<version>`, GitHub doesn't have. `threading-head` decides each release.

1. **Prepare on the work branch,** after its last merge of main: `C-Prepare-Release -Package <package>` raises the
   package's version, minor by default, `-Patch` for fixes alone, and gives its CHANGELOG.md a heading `## <version>`.
   It does the same for each package that uses its internals: Compze.Threading.Interprocess with Compze.Threading.
   Under each heading, write what changed for a consumer of that package. Commit.
2. **Check it as publishing will:** `C-SimulateRelease` packs every package and runs
   `.github/scripts/check_the_release.py` on them. It shows which packages the release publishes, and their notes.
3. **Verify:** push the branch, then `C-Verify-ReleaseCommit`, which runs CI on the pushed commit and requires it to pass
   with no warnings.
4. **The go:** send `threading-head` the SHA, each package and version, and the evidence. On its go, fast-forward main
   to the SHA and push main, then run `C-Release -Commit <SHA>`. It runs `.github/workflows/publish.yml` on main, which
   requires main at the SHA and a passed CI run of it, packs and checks the release, and publishes it to the shared
   feed. Once the shared feed serves the release, it creates each package's GitHub release and tag.
5. **Follow it:** `C-Release` returns once the shared feed serves the release; then tell `threading-head`. When following
   is interrupted, `C-Wait-ForReleaseToFinishPublishing` takes it up again. Nothing waits for the `nuget-org` job: it
   fails until nuget.org, which has locked Magnus's account since 2026-12-10, trusts this repository's publishing. A
   failed one can be rerun later with `gh run rerun <id> --failed`.

`C-Pack` packs every package at a trial version, for a consumer to try a build before its release.
