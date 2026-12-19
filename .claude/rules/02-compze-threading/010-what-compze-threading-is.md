# What Compze.Threading is, and how this repository is laid out

Pit-of-success synchronization for .NET, public on nuget.org, of the Compze family. It lived in Compze's repository,
then in Compze.Utilities', and moved here with its history on 2026-12-19, so that it releases on its own cadence,
verified by its own specifications. Compze, DbPool, Cloyt, Deskmancer, JAStudio, Loynks and Utilities' Compze.Must
consume it as packages.

> **Pre-1.0:** no compatibility constraints beyond what a release's changelog says. Optimize for the best long-term
> design. Code must still build with zero warnings, and every specification must still pass.

## Release families

A family's packages are released together, at one version, under one tag, `<family>/v<version>`. Each family has its
own version and cadence. `ReleaseFamilies.props` says which packages each holds, and each family's version.

- **Compze.Threading:** synchronization within a process. Its package includes the Compze.Threading.Analyzers assembly.
- **Compze.Threading.Interprocess:** synchronization across processes. It uses Compze.Threading internals and requires
  the exact Compze.Threading version it was built against.
- **Compze.Threading.Testing:** tools for testing concurrent code, built on Compze.Threading's public API.

## Layout

- `src/<package>`: each package, with its README.md (the package's readme on nuget.org) and its CHANGELOG.md.
- `test/<package>.Specifications`, `.InternalSpecifications` or `.Tests`: its specifications.
- `test/Compze.Threading.Tests.Infrastructure`: the specification harness. `test/Compze.Threading.Tests.CodePolicies`:
  the code policies, which judge the compiled assemblies.
- No FlexRef: projects reference each other as projects, and Compze.Utilities' packages as packages at a version:
  Compze.Contracts and Compze.Underscore in the libraries; Compze.Must, Compze.xUnitBDD and Compze.xUnitMatrix in the
  specifications.
- Compze.Must depends on the Compze.Threading package. In the specifications, the Compze.Threading project takes its
  place, so they run against this checkout's Threading.

## Who owns it

`threading-head`, since 2026-12-19: the fproj, its main branch, and every release's go.
