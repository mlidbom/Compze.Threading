# Compze.Threading

Pit-of-success synchronization for .NET, from the [Compze](https://github.com/mlidbom/Compze) family: locks that are
impossible to forget to take, condition waits, and deadlock diagnostics that name both stack traces involved.

| Release family | Packages | What they are |
|---|---|---|
| Compze.Threading | Compze.Threading | Synchronization within a process. Includes the Compze.Threading.Analyzers assembly. |
| Compze.Threading.Interprocess | Compze.Threading.Interprocess | Synchronization across processes. Uses Compze.Threading internals and requires the exact version it was built against. |
| Compze.Threading.Testing | Compze.Threading.Testing | Tools for testing concurrent code, built on Compze.Threading's public API. |

Each package's own README.md, in `src/<package>`, says how to use it, and its CHANGELOG.md what changed in each version.

## Releases

A release family's packages are released together, at one version, under one tag, `<family>/v<version>`, such as
`Compze.Threading/v0.31.0`. `ReleaseFamilies.props` says which packages each family holds, and each family's version.
The packages are on nuget.org. Their releases up to December 2026 were made from
[Compze.Utilities](https://github.com/mlidbom/Compze.Utilities), and before that from Compze.

## Building

The development commands, the C-* commands, build and test the repository, as CI does. In PowerShell 7, at the root of a
checkout:

```powershell
. ./load-development-commands.ps1   # imports this checkout's C-* commands
C-Build                             # builds, and counts the warnings in every project
C-Test                              # builds, runs every specification, and names each that failed
C-Get-Commands                      # lists the commands; Get-Help <command> -Full says all of each
```

They are in `DevScripts/`. The .NET SDK that `global.json` names is required.

## License

Apache-2.0: see LICENSE.txt.
