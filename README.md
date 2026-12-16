[![Release](https://github.com/meiermade/FSharp.ViewEngine/actions/workflows/release.yml/badge.svg)](https://github.com/meiermade/FSharp.ViewEngine/actions/workflows/release.yml)
[![Deploy staging Docs](https://github.com/meiermade/FSharp.ViewEngine/actions/workflows/deploy-staging-docs.yml/badge.svg)](https://github.com/meiermade/FSharp.ViewEngine/actions/workflows/deploy-staging-docs.yml)
[![NuGet Core](https://img.shields.io/nuget/v/FSharp.ViewEngine)](https://www.nuget.org/packages/FSharp.ViewEngine)
[![NuGet CLI](https://img.shields.io/nuget/v/FSharp.ViewEngine.Cli)](https://www.nuget.org/packages/FSharp.ViewEngine.Cli)

<p align="center">
  <img src="etc/logo.svg" alt="FSharp.ViewEngine" width="128">
</p>

# FSharp.ViewEngine

A minimal, typed HTML DSL for F#. Build server-rendered HTML with computation expressions, mixing attributes, strings, and child elements in one sequence.

The [Docs site](https://fve.meiermade.com) and [source](https://github.com/meiermade/FSharp.ViewEngine/tree/main/sln/src) are the implementation references. Each [component page](https://fve.meiermade.com/components) includes focused, copyable examples. The [Examples gallery](https://fve.meiermade.com/examples) includes a motocross storefront and a financial application with its marketing site, presentation, specification and API documentation. [Run the examples locally](sln/src/Example/README.md).

Core HTML rendering needs no JavaScript. Enable JavaScript for Docs, Examples and interactive components. Import the installed runtime assets listed on each component page.

## Install

```sh
dotnet add package FSharp.ViewEngine
```

For editable components, install the CLI in your repository:

```sh
dotnet new tool-manifest
dotnet tool install FSharp.ViewEngine.Cli
```

Follow the [component installation guide](https://fve.meiermade.com/components/installation) for project setup and frontend builds. Use `dotnet fve --help` for commands.

## Repository development

Requires the .NET 11 SDK (.NET 10 also installed for compatibility tests) and Node.js/npm. FAKE restores the pinned frontend tools:

```sh
cd sln
dotnet tool restore
dotnet paket restore
dotnet restore FSharp.ViewEngine.slnx
./fake.sh WatchDocs
```

Use the single catalog watcher at `http://127.0.0.1:5054`; starting it replaces the previous Docs watcher across worktrees.

After editing canonical components in `sln/src/FSharp.ViewEngine.Components`, run `./fake.sh UpdateInstalledComponents` from `sln` to refresh the checked-in Docs and Example consumers. `./fake.sh CheckInstalledComponents` checks drift; `./fake.sh Test` runs tests. Normal builds use installed source without regenerating it.

Pull requests run [Validate PR](.github/workflows/validate-pr.yml), including Pulumi previews; merges run [Deploy staging Docs](.github/workflows/deploy-staging-docs.yml). Manually start [Release](.github/workflows/release.yml) from `main` and choose the projects to release. After staging acceptance, it automatically publishes and verifies selected packages, then promotes the exact accepted staging Docs and Example image digests when Docs is selected. Package-only selections do not deploy Docs. For a Docs-only update without publishing packages, manually run [Deploy production Docs](.github/workflows/deploy-production-docs.yml) from `main`. Both workflows retain staging and production verification, with no separate release-time preview or approval. The `release` environment remains in place for NuGet OIDC trust and `main` branch restrictions.

Deployments are forward-only: failed runs retain diagnostics; fix the code or configuration and deploy again.
