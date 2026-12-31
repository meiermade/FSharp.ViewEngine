[![Release](https://github.com/meiermade/FSharp.ViewEngine/actions/workflows/release.yml/badge.svg)](https://github.com/meiermade/FSharp.ViewEngine/actions/workflows/release.yml)
[![Deploy staging Docs](https://github.com/meiermade/FSharp.ViewEngine/actions/workflows/deploy-staging.yml/badge.svg)](https://github.com/meiermade/FSharp.ViewEngine/actions/workflows/deploy-staging.yml)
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

[Preview](.github/workflows/preview.yml) checks staging for PRs. From `main`, select staging or production to preview configuration changes. The production preview retains the currently advertised package versions and does not reserve a release. Pushes to `main` and manual [staging deployments](.github/workflows/deploy-staging.yml) build and verify both hosted images.

Review [Docs and Example](https://fve.meiermade.net) before dispatching [Release](.github/workflows/release.yml) from `main`. Choose `auto` for changed projects, `core`, `cli` or `both` for packages only, or `docs` to promote the hosted images without publishing packages. Package selection requires staging to match the dispatch source. Hosted promotion uses the current staging commit and both immutable images resolved through production ESC. The shared queue holds through public verification. If either ready deployment or the checked release changes, promotion stops.

Release pins independent package versions, verifies the final bundle, publishes through the `release` environment with NuGet OIDC, and verifies registry contents before any selected Docs promotion. Production reuses both image digests without rebuilding. The workflow allows 30 minutes of indexing waits per package. Core and its symbols share that budget. It verifies Core before uploading any missing symbols and compares both downloads to the original bundle before tagging.

### Resume a partial publication

On the original run, re-run **Recheck reviewed staging after packaging** and its dependent jobs. This preserves the upstream plan and verified bundle, repeats the live checks and verifies any already-published packages before continuing. Do not re-run all jobs (GitHub removes the original artifacts), retry publication alone (the live check would be stale), or start a new dispatch.

```bash
# Use the original Release workflow run ID.
gh run view RELEASE_RUN_ID --json jobs --jq '.jobs[] | select(.name == "Recheck reviewed staging after packaging") | .databaseId'
gh run rerun --job JOB_ID
```

If staging has changed or either artifact is missing, stop and reconcile the published versions and tags before planning another release.

Deployments are forward-only: failed runs retain diagnostics; fix the code or configuration and deploy again.
