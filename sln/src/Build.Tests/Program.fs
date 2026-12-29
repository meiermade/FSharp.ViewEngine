module Build.Tests.Program

open System
open System.IO
open System.IO.Compression
open System.Diagnostics
open System.Text.RegularExpressions
open Expecto

let private writePackage path (entries:(string * string) list) =
    use archive = ZipFile.Open(path, ZipArchiveMode.Create)
    for name, content in entries do
        let entry = archive.CreateEntry name
        use writer = new StreamWriter(entry.Open())
        writer.Write content

let private workflowPath name =
    Path.GetFullPath(Path.Combine(__SOURCE_DIRECTORY__, "..", "..", "..", ".github", "workflows", name))

let private workflow name = workflowPath name |> File.ReadAllText

let private repositoryPath path =
    Path.GetFullPath(Path.Combine(__SOURCE_DIRECTORY__, "..", "..", "..", path))

let private repositoryFile path = repositoryPath path |> File.ReadAllText

let private runProcessWithEnvironment workingDirectory command arguments environment =
    let startInfo = ProcessStartInfo(command)
    startInfo.WorkingDirectory <- workingDirectory
    startInfo.UseShellExecute <- false
    for argument in arguments do startInfo.ArgumentList.Add argument
    for key, value in environment do startInfo.Environment[key] <- value
    use child = Process.Start startInfo
    child.WaitForExit()
    child.ExitCode

type private BrowserShard =
    { browser:string
      index:int
      total:int }

let private browserShards workflow =
    Regex.Matches(workflow, @"(?m)^\s+- label: (chromium|firefox|webkit) (\d+)/(\d+)\s*$")
    |> Seq.cast<Match>
    |> Seq.map (fun matched ->
        { browser = matched.Groups[1].Value
          index = int matched.Groups[2].Value
          total = int matched.Groups[3].Value })
    |> Seq.toList

let tests =
    testList "Package publishing" [
        test "Tailwind contracts reject missing selectors and retired styles" {
            TailwindContracts.checkOutput "Fixture" [".required"] [".retired"] ".required{display:block}"
            Expect.throws
                (fun () -> TailwindContracts.checkOutput "Fixture" [".required"] [".retired"] ".unrelated{}")
                "missing component CSS fails verification"
            Expect.throws
                (fun () -> TailwindContracts.checkOutput "Fixture" [".required"] [".retired"] ".required{}.retired{}")
                "retired CSS fails verification"
        }

        test "Tailwind contracts clean temporary CSS when compilation fails" {
            let outputs = ResizeArray<string>()
            Expect.throws
                (fun () ->
                    TailwindContracts.verify
                        (fun _ output -> outputs.Add output; failwith "Compiler failed")
                        (Path.GetTempPath()))
                "compiler failure is not swallowed"
            Expect.equal outputs.Count 1 "the compiler received a temporary output"
            Expect.isFalse (File.Exists outputs[0]) "failed compilation leaves no temporary file"
        }

        test "WatchDocs owns a stable loopback review URL" {
            Expect.equal WatchDocs.defaultUrl "http://127.0.0.1:5054" "Docs has one stable product-specific URL"
            for invalid in [ "https://localhost:5054"; "http://localhost:5054"; "http://127.0.0.1:5054/path"; "http://127.0.0.1:5054?state=ready" ] do
                Expect.throws (fun () -> WatchDocs.ensureLoopbackUrlAvailable "WatchDocs test" invalid) $"rejects {invalid}"
        }

        test "Core release inputs select Core and Latest" {
            let inputs = PackagePublishing.validateInputs "FSharp.ViewEngine" "2026.8.2" None true
            Expect.equal inputs.package PackagePublishing.Package.ViewEngine "Core package"
            Expect.equal inputs.version "2026.8.2" "Core version"
            Expect.isNone inputs.minimumDependency "Core has no package dependency"
            Expect.isTrue inputs.markLatest "Core is Latest"
        }

        test "CLI release inputs remain independent and non-Latest" {
            let cli = PackagePublishing.validateInputs "FSharp.ViewEngine.Cli" "2026.9.0" None false
            Expect.equal cli.package PackagePublishing.Package.Cli "CLI package"
            Expect.isNone cli.minimumDependency "CLI has no package dependency"
            Expect.isFalse cli.markLatest "CLI is not Latest"

            Expect.throws
                (fun () -> PackagePublishing.validateInputs "FSharp.ViewEngine.Components" "2026.9.0" None false |> ignore)
                "the retired Components package cannot be published"
            Expect.throws
                (fun () -> PackagePublishing.validateInputs "FSharp.ViewEngine.Docs" "2026.8.1" None false |> ignore)
                "the retired Docs package cannot be published"
        }

        testCase "Invalid package release inputs fail" <| fun _ ->
            let invalidCases = [
                fun () -> PackagePublishing.validateInputs "Other" "2026.8.0" None false |> ignore
                fun () -> PackagePublishing.validateInputs "FSharp.ViewEngine" "2026.8.0" (Some "2026.8.0") true |> ignore
                fun () -> PackagePublishing.validateInputs "FSharp.ViewEngine.Cli" "2026.8.0" (Some "2026.8.0") false |> ignore
                fun () -> PackagePublishing.validateInputs "FSharp.ViewEngine.Cli" "2026.8.0" None true |> ignore
                fun () -> PackagePublishing.validateInputs "FSharp.ViewEngine.Docs" "2026.8.0" None false |> ignore
                fun () -> PackagePublishing.validateInputs "FSharp.ViewEngine.Docs" "2026.8.0" (Some "2026.8.0") true |> ignore
                fun () -> PackagePublishing.validateInputs "FSharp.ViewEngine" "preview" None true |> ignore
            ]
            for invalid in invalidCases do Expect.throws invalid "invalid release input"

        test "Release selection carries one coherent public package snapshot" {
            let core = PackagePublishing.validateSelection "core" "2026.8.3" "2026.8.1"
            Expect.isSome core.core "Core selected"
            Expect.isNone core.cli "CLI package not selected"
            Expect.equal core.cliVersion "2026.8.1" "existing CLI remains traceable"

            let cli = PackagePublishing.validateSelection "cli" "2026.8.3" "2026.9.0"
            Expect.isNone cli.core "Core not selected"
            Expect.isSome cli.cli "CLI selected"

            let both = PackagePublishing.validateSelection "both" "2026.8.3" "2026.9.0"
            Expect.isSome both.core "Core package selected together"
            Expect.isSome both.cli "CLI package selected together"
            Expect.isNone both.cli.Value.minimumDependency "CLI remains independently installable"

            let docs = PackagePublishing.validateSelection "docs" "2026.8.3" "2026.9.0"
            Expect.isNone docs.core "Docs-only does not republish Core"
            Expect.isNone docs.cli "Docs-only does not republish CLI"
        }

        testCase "Invalid package selections or versions fail" <| fun _ ->
            let invalidCases = [
                fun () -> PackagePublishing.validateSelection "core" "preview" "2026.8.1" |> ignore
                fun () -> PackagePublishing.validateSelection "cli" "2026.8.3" "preview" |> ignore
                fun () -> PackagePublishing.validateSelection "other" "2026.8.3" "2026.9.0" |> ignore
            ]
            for invalid in invalidCases do Expect.throws invalid "invalid package selection"

        test "UTC calendar versions advance independent streams and reset each month" {
            let now = DateTimeOffset(2026,10,1,0,30,0,TimeSpan.Zero)
            Expect.equal (Release.nextVersion now ["2026.8.2"]) "2026.10.0" "first release of the month starts at zero"
            Expect.equal (Release.nextVersion now ["2026.10.0";"2026.10.4";"2026.9.20"]) "2026.10.5" "largest published month counter wins"
            Expect.equal (Release.nextVersion (now.ToOffset(TimeSpan.FromHours -7.)) ["2026.9.9"]) "2026.10.0" "local September clock still allocates October UTC"
            Expect.equal (Release.nextVersion (DateTimeOffset(2027,1,1,0,0,0,TimeSpan.Zero)) ["2026.12.8"]) "2027.1.0" "new year starts a new counter"
            Expect.throws (fun () -> Release.nextVersion now ["2026.11.0"] |> ignore) "a clock behind published versions cannot allocate"
        }

        test "Automatic and explicit releases keep package publication separate from Docs promotion" {
            let state version changed : PackagePublishing.PackageState = { latestVersion=Some version; changedSinceLatest=changed }
            let core = state "2026.8.2" true
            let cli = state "2026.10.4" true
            let now = DateTimeOffset(2026,10,13,0,0,0,TimeSpan.Zero)
            let plan requested docsChanged core cli =
                PackagePublishing.planRelease requested "42:2" (String.replicate 40 "a") ("registry/image@sha256:"+String.replicate 64 "b") ("registry/example@sha256:"+String.replicate 64 "e") now core cli docsChanged ["2026.10.1"] ["2026.10.5"]
            let automatic = plan "auto" true core cli
            Expect.equal (automatic.packages,automatic.coreVersion,automatic.cliVersion,automatic.promoteDocs) ("both","2026.10.2","2026.10.6",true) "changed projects use independent tag/NuGet counters"
            let coreOnly = plan "core" true core cli
            Expect.equal (coreOnly.packages,coreOnly.cliVersion,coreOnly.promoteDocs) ("core","2026.10.4",false) "pending CLI and Docs changes do not force publication/promotion"
            let cliOnly = plan "cli" true core cli
            Expect.equal (cliOnly.packages,cliOnly.coreVersion,cliOnly.promoteDocs) ("cli","2026.8.2",false) "Core is independent"
            let docs = plan "docs" true core cli
            Expect.equal (docs.packages,docs.promoteDocs,docs.docsCoreVersion,docs.docsCliVersion) ("docs",true,"unreleased","unreleased") "Docs promotion cannot claim unpublished source is released"
            let unchangedCore = { core with changedSinceLatest=false }
            let unchangedCli = { cli with changedSinceLatest=false }
            let both = plan "both" true unchangedCore cli
            Expect.equal (both.packages,both.coreVersion,both.promoteDocs) ("cli","2026.8.2",false) "Both does not republish unchanged Core"
            let automaticCli = plan "auto" false unchangedCore cli
            Expect.equal (automaticCli.packages,automaticCli.promoteDocs) ("cli",false) "CLI-only changes do not force Docs promotion"
            let docsOnly = plan "auto" true unchangedCore unchangedCli
            Expect.equal (docsOnly.packages,docsOnly.docsCoreVersion,docsOnly.docsCliVersion) ("docs","2026.8.2","2026.10.4") "unchanged public package identities remain traceable"
            Expect.throws (fun () -> plan "auto" false unchangedCore unchangedCli |> ignore) "nothing changed"
            Expect.throws (fun () -> plan "core" true unchangedCore cli |> ignore) "unchanged requested Core is not republished"
        }

        test "Pinned transaction round-trips without reallocating versions or source" {
            let directory = Path.Combine(Path.GetTempPath(), $"fve-plan.{Guid.NewGuid():N}")
            let path = Path.Combine(directory,"transaction.json")
            try
                let state : PackagePublishing.PackageState = { latestVersion=Some "2026.10.4"; changedSinceLatest=true }
                let commit = String.replicate 40 "a"
                let plan = PackagePublishing.planRelease "cli" "42:2" commit ("registry/image@sha256:"+String.replicate 64 "b") ("registry/example@sha256:"+String.replicate 64 "e") (DateTimeOffset(2026,10,13,0,0,0,TimeSpan.Zero)) state state true [] []
                PackagePublishing.writePlan path plan
                let pinned = PackagePublishing.readPlan path
                PackagePublishing.validatePinnedPlan "cli" "42:2" commit pinned
                Expect.throws (fun () -> PackagePublishing.validatePinnedPlan "cli" "42:3" commit pinned) "attempt cannot change on retry"
                Expect.equal pinned plan "retry consumes the complete original plan, including image/versions/promotion choice"
                Expect.throws (fun () -> PackagePublishing.validatePinnedPlan "docs" "42:2" commit pinned) "selection cannot change on retry"
                Expect.throws (fun () -> PackagePublishing.validatePinnedPlan "cli" "42:2" (String.replicate 40 "c") pinned) "source cannot change on retry"
                Expect.throws (fun () -> PackagePublishing.validatePinnedPlan "cli" "42:2" commit {pinned with image="registry/image:latest"}) "mutable image cannot enter the transaction"
                Expect.throws (fun () -> PackagePublishing.validatePinnedPlan "cli" "42:2" commit {pinned with promoteDocs=true}) "package-only retry cannot silently promote Docs"
            finally
                if Directory.Exists directory then Directory.Delete(directory,true)
        }

        test "Accepted candidate identity is exact, protected, ready and successfully deployed" {
            let commit = String.replicate 40 "a"
            let image = "registry/image@sha256:"+String.replicate 64 "b"
            PackagePublishing.validateCandidate commit commit image "https://fve.meiermade.net" true
            for accepted,source,digest,origin,ready in [
                String.replicate 40 "c",commit,image,"https://fve.meiermade.net",true
                commit,"main",image,"https://fve.meiermade.net",true
                commit,commit,"registry/image:latest","https://fve.meiermade.net",true
                commit,commit,image,"https://fve.meiermade.com",true
                commit,commit,image,"https://fve.meiermade.net",false ] do
                Expect.throws (fun () -> PackagePublishing.validateCandidate accepted source digest origin ready) "unaccepted or drifted identity fails closed"
        }

        test "Independent selection pins unselected public package versions" {
            let state latestVersion changedSinceLatest : PackagePublishing.PackageState =
                { latestVersion = latestVersion
                  changedSinceLatest = changedSinceLatest }
            let coreUnchanged = state (Some "2026.8.2") false
            let cliUnpublished = state None true
            let cli = PackagePublishing.validateSelection "cli" "2026.8.2" "2026.9.0"
            PackagePublishing.validateCoherence cli coreUnchanged cliUnpublished
            PackagePublishing.validateCoherence cli (state (Some "2026.8.2") true) cliUnpublished
            Expect.throws
                (fun () -> PackagePublishing.validateCoherence cli coreUnchanged (state (Some "2026.8.4") false))
                "unchanged CLI cannot be republished"

            let docs = PackagePublishing.validateSelection "docs" "2026.8.2" "2026.8.4"
            let cliUnchanged = state (Some "2026.8.4") false
            PackagePublishing.validateCoherence docs coreUnchanged cliUnchanged
            Expect.throws
                (fun () ->
                    PackagePublishing.validateSelection "docs" "2099.1.0" "2026.8.4"
                    |> fun selection -> PackagePublishing.validateCoherence selection coreUnchanged cliUnchanged)
                "Docs-only cannot advertise an arbitrary Core version"
            PackagePublishing.validateCoherence docs coreUnchanged (state (Some "2026.8.4") true)
        }

        test "Local selected package identity is exact" {
            let directory = Path.Combine(Path.GetTempPath(), $"fve-local-package.{Guid.NewGuid():N}")
            Directory.CreateDirectory directory |> ignore
            try
                let packagePath = Path.Combine(directory, "FSharp.ViewEngine.Cli.2026.9.0.nupkg")
                File.WriteAllText(packagePath, "package")
                PackagePublishing.validateLocalPackage PackagePublishing.Package.Cli "2026.9.0" packagePath
                Expect.throws
                    (fun () -> PackagePublishing.validateLocalPackage PackagePublishing.Package.Cli "2026.8.2" packagePath)
                    "wrong selected CLI version"
            finally
                Directory.Delete(directory, true)
        }

        test "One public workflow selects a coherent package and Docs release" {
            let publish = workflow "release.yml"
            Expect.stringContains publish "type: choice" "package selection is a choice"
            for selection in [ "core"; "cli"; "both"; "docs" ] do
                Expect.stringContains publish $"- {selection}" $"{selection} selection"
            Expect.stringContains publish "default: auto" "changed projects are the default"
            Expect.stringContains publish "ResolveReleaseTransaction" "FAKE owns source/selection/version policy"
            Expect.isFalse (publish.Contains("inputs.candidateCommit") || publish.Contains("inputs.candidateImage") || publish.Contains("inputs.coreVersion") || publish.Contains("inputs.cliVersion")) "operators do not supply release identity/version inputs"
            Expect.isFalse (publish.Contains("componentsVersion:")) "the retired Components version is not selected"
            Expect.isFalse (publish.Contains("docsVersion:")) "no new Docs package versions"
            Expect.isFalse (publish.Contains("Publish FSharp.ViewEngine.Docs")) "no Docs publication path"
            Expect.isFalse (publish.Contains("Publish FSharp.ViewEngine.Components")) "no Components publication path"
            Expect.stringContains publish "needs.candidate.outputs.packages == 'cli' || needs.candidate.outputs.packages == 'both'" "resolved selection controls CLI"
            Expect.stringContains publish "needs.candidate.outputs.packages == 'core' || needs.candidate.outputs.packages == 'both'" "resolved selection controls Core"
            Expect.isFalse (File.Exists(workflowPath "publish-docs.yml")) "there is no second package-publishing entry point"
            Expect.isFalse (File.Exists(workflowPath "_publish-package.yml")) "single-use reusable workflow is removed"
            Expect.isFalse (File.Exists(workflowPath "verify-nuget-auth.yml")) "publication owns its OIDC authentication"
            Expect.isFalse (publish.Contains("secrets: inherit")) "publication does not inherit unrelated secrets"
        }

        test "Package workflow verifies one release bundle before ordered publication" {
            let publish = workflow "release.yml"
            let packageStart = publish.IndexOf("\n  package:", StringComparison.Ordinal)
            let publishStart = publish.IndexOf("\n  publish:", StringComparison.Ordinal)
            let productionStart = publish.IndexOf("\n  production:", StringComparison.Ordinal)
            Expect.isTrue (packageStart > 0 && publishStart > packageStart && productionStart > publishStart) "package, publication, and promotion are ordered"
            let packageBlock = publish.Substring(packageStart, publishStart - packageStart)
            let publishBlock = publish.Substring(publishStart, productionStart - publishStart)
            Expect.equal
                (packageBlock.Split("actions/upload-artifact@", StringSplitOptions.None).Length - 1)
                1
                "selected packages share one verified release bundle"
            Expect.stringContains publishBlock "cmp \"$RUNNER_TEMP/transaction/transaction.json\" \"$RUNNER_TEMP/release/transaction.json\"" "publication verifies the complete pinned transaction"
            Expect.isFalse (publishBlock.Contains("./fake.sh Pack")) "publication reuses verified bytes rather than repacking"
            Expect.isFalse (publish.Contains("uses: ./.github/workflows/deploy-staging-docs.yml")) "release promotion remains explicit"
            Expect.isFalse (publish.Contains("secrets: inherit")) "publication does not inherit unrelated secrets"

            Expect.stringContains packageBlock "./fake.sh Test --single-target" "release source is tested once"
            Expect.stringContains packageBlock "release-plan-${{ github.run_id }}" "bundle consumes the previously pinned transaction"
            Expect.stringContains packageBlock "Verify Core package" "Core package is verified"
            Expect.stringContains packageBlock "Verify CLI package" "CLI package is verified"
            Expect.isFalse (packageBlock.Contains("Verify Components package")) "Components package publication is retired"
            Expect.isFalse (packageBlock.Contains("Verify Docs package")) "Documentation source is verified through the CLI"

            let publishCore = publishBlock.IndexOf("Publish FSharp.ViewEngine", StringComparison.Ordinal)
            let publishCli = publishBlock.IndexOf("Publish FSharp.ViewEngine.Cli", StringComparison.Ordinal)
            Expect.isTrue (publishCore > 0 && publishCli > publishCore) "Core publication precedes CLI"
            Expect.stringContains publishBlock "VerifyPublishedPackageRelease" "NuGet.org artifacts receive post-publication verification"
            Expect.stringContains packageBlock "VerifyPublicPackageSnapshot" "unselected advertised packages are verified from NuGet.org"
            Expect.isFalse (publishBlock.Contains("Publish FSharp.ViewEngine.Docs")) "retired Docs publication is absent"
            Expect.stringContains publishBlock "environment: release" "publication uses the protected environment"
            Expect.stringContains publishBlock "NuGet/login@8d196754b4036150537f80ac539e15c2f1028841" "publication uses trusted publishing"
        }

        test "Explicit releases gate publication and promote the accepted digest safely" {
            let publish = workflow "release.yml"
            let config = repositoryFile "pulumi/src/config.ts"
            let retirementCheck = repositoryFile "e2e/scripts/verify-package-retirement.mjs"
            Expect.stringContains publish "queue: max" "explicit releases retain their serialized queue position"
            Expect.stringContains publish "cancel-in-progress: false" "an active release is never preempted"
            Expect.stringContains publish "needs: [candidate, acceptance]" "new package preparation waits for deployed acceptance"
            Expect.stringContains publish "needs.candidate.outputs.promoteDocs == 'true'" "package-only releases do not implicitly promote Docs"
            Expect.stringContains publish "needs.candidate.outputs.bundle == 'true'" "retries reuse an already verified bundle"
            Expect.stringContains publish "DEPLOY_IMAGE: ${{ needs.candidate.outputs.image }}" "production receives the accepted digest"
            Expect.stringContains publish "environment: release" "publication uses its protected environment"
            Expect.stringContains config "https://fve.meiermade.com" "production has one canonical origin"
            Expect.stringContains config "ALLOW_UNRELEASED_PACKAGE_SNAPSHOT" "Docs-only snapshots can truthfully advertise unpublished package changes"
            Expect.stringContains retirementCheck "retiredPackages" "retirement evidence covers Components and Docs"
            Expect.stringContains retirementCheck "availableVersions" "retirement evidence covers every published version"
            Expect.stringContains retirementCheck "includes('Legacy')" "retirement evidence requires the Legacy reason"
            Expect.stringContains retirementCheck "FSharp.ViewEngine.Cli" "retirement evidence requires the CLI replacement"
            Expect.stringContains retirementCheck "entry.packageContent" "retirement evidence preserves pinned downloads"
        }

        test "Main deploys only a protected immutable staging candidate" {
            let deploy = workflow "deploy-staging.yml"
            Expect.stringContains deploy "push:" "main changes deploy automatically"
            Expect.stringContains deploy "- main" "only main deploys automatically"
            Expect.isFalse (deploy.Contains("workflow_dispatch:")) "staging is push-only"
            Expect.stringContains deploy "name: staging" "deployment uses the staging GitHub environment"
            Expect.stringContains deploy "url: https://fve.meiermade.net" "deployment names the protected staging origin"
            Expect.stringContains deploy "stack-name: meiermade/fsharp-view-engine/dev" "main updates only the isolated dev stack"
            Expect.isFalse (deploy.Contains("stack-name: meiermade/fsharp-view-engine/prod")) "main never updates production"
            Expect.stringContains deploy "pulumi env run meiermade/fsharpviewengine/e2e-dev" "acceptance loads scoped credentials in the consuming command"
            Expect.stringContains deploy "bash scripts/test-release-smoke.sh" "main runs the same bounded smoke as production"
            Expect.stringContains deploy "queue: max" "every successful merge retains its place in the staging queue"
            Expect.stringContains deploy "cancel-in-progress: false" "a newer merge does not interrupt an active rollout"
            Expect.isFalse (deploy.Contains("workflow_call:")) "package releases do not call staging deployment"
            Expect.isFalse (deploy.Contains("secrets: inherit")) "staging does not inherit unrelated secrets"
            Expect.isFalse (deploy.Contains("playwright install --with-deps")) "staging acceptance uses the pinned browser image"
        }

        test "Published E2E runner removes Access state and preserves the browser result" {
            let repository = repositoryPath "."
            let e2eDirectory = repositoryPath "e2e"
            let authState = Path.Combine(e2eDirectory, ".auth", "access.json")
            let fakeDirectory = Path.Combine(Path.GetTempPath(), $"fve-fake-docker.{Guid.NewGuid():N}")
            let fakeArguments = Path.Combine(fakeDirectory, "arguments.txt")
            Directory.CreateDirectory fakeDirectory |> ignore
            let fakeDocker = Path.Combine(fakeDirectory, "docker")
            File.WriteAllText(fakeDocker, "#!/usr/bin/env bash\nset -eu\nprintf cookie > \"$FAKE_AUTH_STATE\"\nprintf '%s\\n' \"$*\" > \"$FAKE_DOCKER_ARGS\"\nexit \"${FAKE_DOCKER_EXIT:-0}\"\n")
            File.SetUnixFileMode(fakeDocker, UnixFileMode.UserRead ||| UnixFileMode.UserWrite ||| UnixFileMode.UserExecute)
            let currentPath = Environment.GetEnvironmentVariable "PATH"
            let baseEnvironment exitCode =
                [ "PATH", $"{fakeDirectory}{Path.PathSeparator}{currentPath}"
                  "FAKE_AUTH_STATE", authState
                  "FAKE_DOCKER_ARGS", fakeArguments
                  "FAKE_DOCKER_EXIT", string exitCode
                  "E2E_BROWSER", "webkit"
                  "E2E_SHARD", "2/2"
                  "DOCS_E2E_BASE_URL", "https://fve.meiermade.net"
                  "DOCS_EXPECTED_COMMIT", String.replicate 40 "a" ]
            try
                let success = runProcessWithEnvironment repository "bash" [ "e2e/scripts/test-published-ci.sh" ] (baseEnvironment 0)
                Expect.equal success 0 "successful browser result is preserved"
                Expect.isFalse (File.Exists authState) "Access state is removed after success"
                let arguments = File.ReadAllText fakeArguments
                Expect.stringContains arguments "--project=webkit" "selected browser reaches Playwright"
                Expect.stringContains arguments "--shard=2/2" "selected shard reaches Playwright"
                Expect.stringContains arguments "--retries=0" "published acceptance is retry-free"
                Expect.isFalse (arguments.Contains("--project=chromium")) "unselected browsers are excluded"

                let failure = runProcessWithEnvironment repository "bash" [ "e2e/scripts/test-published-ci.sh" ] (baseEnvironment 23)
                Expect.equal failure 23 "failed browser result is preserved"
                Expect.isFalse (File.Exists authState) "Access state is removed after failure"
            finally
                if File.Exists authState then File.Delete authState
                Directory.Delete(fakeDirectory, true)
        }

        test "FAKE pins accepted staging once and refuses to reallocate a retry" {
            let root = Path.Combine(Path.GetTempPath(), $"fve-transaction.{Guid.NewGuid():N}")
            let repository = Path.Combine(root,"repository")
            let bin = Path.Combine(root,"bin")
            Directory.CreateDirectory repository |> ignore
            Directory.CreateDirectory bin |> ignore
            let git arguments = PackagePublishing.runProcess true "git" (["-C";repository] @ arguments)
            let calls = Path.Combine(root,"calls")
            let savedPlan = Path.Combine(root,"saved.json")
            let planPath = Path.Combine(root,"transaction","transaction.json")
            let output = Path.Combine(root,"output")
            let script name (content:string) =
                let path = Path.Combine(bin,name)
                File.WriteAllText(path,content)
                File.SetUnixFileMode(path,UnixFileMode.UserRead ||| UnixFileMode.UserWrite ||| UnixFileMode.UserExecute)
            try
                git ["init";"--initial-branch=main"] |> ignore
                git ["config";"user.email";"ci@meiermade.com"] |> ignore
                git ["config";"user.name";"Release test"] |> ignore
                for directory in ["sln/src/FSharp.ViewEngine";"sln/src/FSharp.ViewEngine.Cli"] do
                    Directory.CreateDirectory(Path.Combine(repository,directory)) |> ignore
                    File.WriteAllText(Path.Combine(repository,directory,"source.fs"),"published")
                git ["add";"."] |> ignore
                git ["-c";"commit.gpgSign=false";"commit";"-m";"published"] |> ignore
                git ["tag";"v2026.8.2"] |> ignore
                git ["tag";"cli/v2026.10.4"] |> ignore
                let publishedCommit = git ["rev-parse";"HEAD"]
                File.WriteAllText(Path.Combine(repository,"sln/src/FSharp.ViewEngine.Cli/source.fs"),"pending")
                git ["add";"."] |> ignore
                git ["-c";"commit.gpgSign=false";"commit";"-m";"accepted"] |> ignore
                let commit = git ["rev-parse";"HEAD"]
                git ["remote";"add";"origin";repository] |> ignore
                script "gh" """#!/usr/bin/env bash
set -euo pipefail
printf 'gh %s %s\n' "$1" "${2:-}" >> "$FAKE_CALLS"
if [[ "$1" == api && "$2" == *'/actions/workflows/'* ]]; then
  [[ " $* " == *' --paginate '* && " $* " == *' --slurp '* ]]
  if [[ "$FAKE_DRIFT" == rerun ]] && grep -q pulumi "$FAKE_CALLS"; then
    jq '.[1].workflow_runs[0] |= (.run_attempt=3 | .status="queued")' <<< "$FAKE_ACCEPTED"
  else printf '%s' "$FAKE_ACCEPTED"; fi
elif [[ "$1" == api && "$2" == */git/ref/heads/main ]]; then
  if [[ "$FAKE_DRIFT" == head ]]; then echo moved; else echo "$GITHUB_SHA"; fi
elif [[ "$1" == api ]]; then printf '%s' "$FAKE_ARTIFACTS"
elif [[ "$1 $2 $3" == 'run download 42' ]]; then
  [[ "$*" == *'--name staging-accepted-2 '* ]] || exit 92
  if [[ "$FAKE_DRIFT" == missing ]]; then exit 0; fi
  jq -n '{repository:env.GITHUB_REPOSITORY,release:"42:2",commit:env.GITHUB_SHA,image:env.FAKE_IMAGE,exampleImage:env.FAKE_EXAMPLE}' > "${@: -1}/staging.json"
elif [[ "$1 $2" == 'run download' ]]; then mkdir -p "${@: -1}"; cp "$FAKE_SAVED_PLAN" "${@: -1}/transaction.json"
else exit 91; fi
"""
                script "pulumi" """#!/usr/bin/env bash
set -euo pipefail
printf 'pulumi\n' >> "$FAKE_CALLS"
if [[ "$1 $2" == 'env run' ]]; then
  if [[ "$*" == *'deployment fsharpviewengine-dev-example '* ]]; then
    names='["example","spec","docs","presentation"]'; image=$FAKE_EXAMPLE
  else names='["fsharpviewengine-dev"]'; image=$FAKE_IMAGE; fi
  jq -n --argjson names "$names" --arg image "$image" '{metadata:{generation:1},spec:{replicas:1,template:{spec:{containers:[$names[] | {name:.,image:(if . == env.FAKE_DRIFT then "changed" else $image end)}]}}},status:{observedGeneration:1,replicas:1,readyReplicas:1,updatedReplicas:1,availableReplicas:1}}'
elif [[ " $* " == *' --json '* ]]; then
  printf '{"releaseCommit":"%s","imageDigest":"%s","exampleImageDigest":"%s","origin":"https://fve.meiermade.net","e2eReady":true}' "$FAKE_STAGED" "$FAKE_IMAGE" "$FAKE_EXAMPLE"
else printf '%s' "$FAKE_PUBLISHED"; fi
"""
                let image = $"us-east1-docker.pkg.dev/project/platform/fsharpviewengine:{commit}@sha256:" + String.replicate 64 "b"
                let example = image.Replace("fsharpviewengine:","fsharpviewengine-example:")
                let mutable drift = ""
                let mutable latestAttempt = 2
                let mutable latestStatus = "completed"
                let mutable latestConclusion = "success"
                let mutable newerCreatedConclusion = "success"
                let mutable newerStarted = "2026-11-07T11:00:00Z"
                let run attempt artifacts staged =
                    let source = {| full_name="meiermade/FSharp.ViewEngine" |}
                    let rerun = {| id=42; run_attempt=latestAttempt; repository=source; head_repository=source; path=".github/workflows/deploy-staging.yml"; event="push"; head_sha=commit; head_branch="main"; created_at="2026-11-07T10:00:00Z"; run_started_at="2026-11-07T12:00:00Z"; status=latestStatus; conclusion=latestConclusion |}
                    let newerCreated = {| rerun with id=43; created_at="2026-11-07T11:00:00Z"; run_started_at=newerStarted; status="completed"; conclusion=newerCreatedConclusion |}
                    let otherBranch = {| rerun with head_branch="feature"; run_started_at="2026-11-07T13:00:00Z"; status="completed"; conclusion="failure" |}
                    let history = System.Text.Json.JsonSerializer.Serialize [| {| workflow_runs=[|newerCreated|] |}; {| workflow_runs=[|rerun|] |}; {| workflow_runs=[|otherBranch|] |} |]
                    File.WriteAllText(calls,"")
                    if File.Exists planPath then File.Delete planPath
                    let info = ProcessStartInfo("dotnet")
                    info.WorkingDirectory <- root
                    info.UseShellExecute <- false
                    info.RedirectStandardOutput <- true
                    info.RedirectStandardError <- true
                    for argument in [typeof<Release.Metadata>.Assembly.Location;"--target";"ResolveReleaseTransaction";"--single-target"] do info.ArgumentList.Add argument
                    for key,value in [
                        "PATH",bin+string Path.PathSeparator+Environment.GetEnvironmentVariable("PATH")
                        "RELEASE_REPOSITORY",repository; "RELEASE_PLAN_PATH",planPath
                        "GITHUB_REPOSITORY","meiermade/FSharp.ViewEngine"; "GITHUB_RUN_ID","4242"
                        "GITHUB_RUN_ATTEMPT",string attempt; "GITHUB_REF","refs/heads/main"; "GITHUB_SHA",commit
                        "GITHUB_OUTPUT",output; "PACKAGE_SELECTION","docs"; "FAKE_CALLS",calls
                        "FAKE_ARTIFACTS",artifacts; "FAKE_ACCEPTED",history; "FAKE_STAGED",staged
                        "FAKE_EXAMPLE",example; "STAGING_RELEASE","42:2"; "FAKE_DRIFT",drift
                        "FAKE_IMAGE",image; "FAKE_PUBLISHED",publishedCommit; "FAKE_SAVED_PLAN",savedPlan ] do info.Environment[key] <- value
                    use child = Process.Start info
                    let stdout = child.StandardOutput.ReadToEndAsync()
                    let stderr = child.StandardError.ReadToEndAsync()
                    if not (child.WaitForExit 30000) then child.Kill(true); failwith "Release target did not terminate."
                    child.ExitCode, stdout.Result+stderr.Result
                let rejected,_ = run 1 "" (String.replicate 40 "c")
                Expect.notEqual rejected 0 "a drifted staging candidate cannot create a plan"
                Expect.isFalse (File.Exists planPath) "no allocation before candidate acceptance"
                let initial,diagnostics = run 1 "" commit
                Expect.equal initial 0 diagnostics
                let plan = PackagePublishing.readPlan planPath
                Expect.equal (plan.commit,plan.image,plan.packages,plan.docsCliVersion) (commit,image,"docs","unreleased") "Docs is independent and truthful"
                File.Copy(planPath,savedPlan)
                // Keep the reviewed input, receipt, main SHA and images fixed. Only the latest successful identity changes.
                for attempt,started in [3,"2026-11-07T11:00:00Z"; 2,"2026-11-07T13:00:00Z"] do
                    latestAttempt <- attempt
                    newerStarted <- started
                    let exitCode,diagnostics = run 1 "" commit
                    Expect.notEqual exitCode 0 "successful supersession must invalidate 42:2"
                    Expect.stringContains diagnostics "Staging changed. Review the latest run and attempt." "the run or attempt changed"
                    Expect.isFalse (File.Exists planPath) "no release plan may be created for a superseded selection"
                latestAttempt <- 2
                newerStarted <- "2026-11-07T11:00:00Z"
                for status,conclusion in ["completed","failure";"completed","cancelled";"in_progress",""] do
                    latestStatus <- status
                    latestConclusion <- conclusion
                    let failed,_ = run 1 "" commit
                    Expect.notEqual failed 0 "an older-created run retried last must not fall back to the newer-created success for the same commit, even across API pages"
                    Expect.isFalse (File.Exists planPath) "unaccepted staging never creates a release transaction"
                latestStatus <- "completed"
                latestConclusion <- "success"
                newerCreatedConclusion <- "failure"
                let fixedAttempt,diagnostics = run 1 "" commit
                Expect.equal fixedAttempt 0 $"The latest actual attempt succeeds even when a newer-created run previously failed: {diagnostics}"
                newerStarted <- "2026-11-07T12:00:00Z"
                let ambiguous,_ = run 1 "" commit
                Expect.notEqual ambiguous 0 "a failed attempt tied for latest start time must fail closed"
                newerStarted <- "2026-11-07T11:00:00Z"
                for failure in ["rerun"; "head"; "missing"; "fsharpviewengine-dev"; "presentation"] do
                    drift <- failure
                    let rejected,_ = run 2 "release-plan-4242\npackage-release-4242\n" commit
                    Expect.notEqual rejected 0 $"a pinned bundle must not bypass {failure}"
                drift <- ""
                let resumed,diagnostics = run 2 "release-plan-4242\npackage-release-4242\n" commit
                Expect.equal resumed 0 diagnostics
                Expect.equal (PackagePublishing.readPlan planPath) plan "newer staging cannot change the pinned transaction"
                Expect.isTrue ((File.ReadAllText calls).Contains("pulumi")) "retries must revalidate live staging"
                Expect.stringContains (File.ReadAllText output) "bundle=true" "verified package bytes are reused"
                let missing,_ = run 2 "" commit
                Expect.notEqual missing 0 "missing retry artifacts cannot mint another release"
                Expect.isFalse (File.Exists planPath) "retry fails before creating another transaction"
                Expect.isFalse ((File.ReadAllText calls).Contains("pulumi")) "retry failure happens before candidate resolution"
            finally
                Directory.Delete(root,true)
        }

        test "PR browser matrix retains all regression shards" {
            let previewShards = workflow "preview.yml" |> browserShards
            Expect.isNonEmpty previewShards "PR acceptance selects browser shards"

            for browser, total in [ "chromium", 8; "firefox", 5; "webkit", 5 ] do
                let shards = previewShards |> List.filter (fun shard -> shard.browser = browser)
                let totals = shards |> List.map _.total |> List.distinct
                Expect.equal totals [ total ] $"{browser} retains its full shard total"
                let indexes = shards |> List.map _.index |> List.sort
                Expect.equal indexes [ 1 .. total ] $"{browser} shards are complete and unique"
        }

        test "Privileged Pulumi preview excludes fork pull requests" {
            let preview = workflow "preview.yml"
            let privilegedStart = preview.IndexOf("\n  preview:", StringComparison.Ordinal)
            let terminalStart = preview.IndexOf("\n  test:", StringComparison.Ordinal)
            Expect.isTrue (privilegedStart > 0 && terminalStart > privilegedStart) "terminal test follows privileged preview"
            let privileged = preview.Substring(privilegedStart, terminalStart - privilegedStart)
            Expect.stringContains
                privileged
                "github.event.pull_request.head.repo.full_name == github.repository"
                "OIDC preview only runs for repository branches"
            Expect.stringContains privileged "id-token: write" "trusted previews authenticate with OIDC"
            let terminal = preview.Substring(terminalStart)
            Expect.stringContains terminal "name: Test" "protected branch check keeps its name"
            Expect.stringContains terminal "needs.preview.result == 'skipped'" "forks may skip privileged preview"
        }

        test "Docs Cloudflare configuration retains production-only RUM protection" {
            let cloudflareIndex = repositoryFile "pulumi/src/cloudflare/index.ts"
            let rum = repositoryFile "pulumi/src/cloudflare/rum.ts"
            Expect.stringContains cloudflareIndex "import './rum'" "Cloudflare composition owns the RUM rule"
            Expect.stringContains rum "config.isStaging" "staging does not contend for the shared zone configuration phase"
            Expect.stringContains rum "phase: 'http_config_settings'" "production configuration rule uses the Cloudflare settings phase"
            Expect.stringContains rum "action: 'set_config'" "configuration rule changes only matched request settings"
            Expect.stringContains rum "disableRum: true" "automatic browser RUM is deliberately disabled"
            Expect.stringContains rum "http.host eq" "rule is hostname scoped"
            Expect.stringContains rum "config.appConfig.hostname" "the production rule uses the validated application hostname"
        }

        test "Pulumi workflows install the GKE credential plugin" {
            let expectedAction = "google-github-actions/setup-gcloud@aa5489c8933f4cc7a4f7d45035b3b1440c9c10db # v3.0.1"
            for name in [ "deploy-staging.yml"; "preview.yml"; "release.yml" ] do
                let workflow = workflow name
                Expect.stringContains workflow expectedAction $"{name} pins setup-gcloud"
                Expect.stringContains workflow "install_components: gke-gcloud-auth-plugin" $"{name} installs GKE authentication"
        }

        test "Staging delivery uses current provider state and safe rollout boundaries" {
            let deploy = workflow "deploy-staging.yml"
            let preview = workflow "preview.yml"
            let appConfig = repositoryFile "pulumi/src/config.ts"
            let pulumiDev = repositoryFile "pulumi/Pulumi.dev.yaml"
            let access = repositoryFile "pulumi/src/cloudflare/access.ts"
            let zone = repositoryFile "pulumi/src/cloudflare/zone.ts"
            let deployment = repositoryFile "pulumi/src/k8s/deployment.ts"
            let stack = repositoryFile "pulumi/index.ts"
            let playwright = repositoryFile "e2e/playwright.config.ts"
            let accessSetup = repositoryFile "e2e/access-setup.ts"
            Expect.stringContains deploy "pulumi refresh --run-program" "refresh uses the current provider configuration"
            Expect.isFalse (deploy.Contains("refresh: true")) "the update does not refresh against stale provider state"
            Expect.stringContains preview "stack-name: meiermade/fsharp-view-engine/dev" "pull requests preview the isolated staging stack"
            Expect.isFalse (preview.Contains("stack-name: meiermade/fsharp-view-engine/prod")) "production previews belong to the pinned release, not pull requests"
            Expect.stringContains pulumiDev "fsharpviewengine/dev" "the dev stack composes only the development ESC environment"
            Expect.stringContains appConfig "https://fve.meiermade.net" "the staging origin is exact"
            Expect.stringContains appConfig "zoneId: rawCloudflareConfig.require('zoneId')" "both stacks require their ESC-projected zone ID"
            Expect.isFalse (zone.Contains("getZoneOutput")) "application stacks do not rediscover configured Cloudflare zones"
            Expect.stringContains appConfig "DEPLOY_IMAGE must be an immutable sha256 image reference" "promotion rejects mutable images"
            Expect.stringContains access "allowAdminsAccessPolicyId" "administrators retain normal Access authentication"
            Expect.stringContains access "ZeroTrustAccessServiceToken" "CI receives a staging-only service token"
            Expect.stringContains access "additionalSecretOutputs: ['clientSecret']" "the Access client secret remains secret"
            Expect.stringContains deployment "maxUnavailable: 0" "rollout retains the previous healthy replica"
            Expect.stringContains deployment "maxSurge: 1" "rollout creates the candidate before retirement"
            Expect.stringContains deployment "protect: config.isStaging" "staging workload resources resist accidental deletion"
            Expect.stringContains deployment "name: 'RELEASE_IMAGE'" "the workload exposes its exact image identity"
            Expect.stringContains stack "export const imageDigest" "the stack publishes the immutable image"
            Expect.stringContains stack "export const e2eReady" "the downstream E2E environment has an explicit bootstrap guard"
            Expect.stringContains playwright "hasAccessClientSecret ? 'off'" "credential-bearing runs do not retain network traces"
            Expect.stringContains accessSetup "new URL(baseURL).origin !== stagingOrigin" "Access credentials are limited to the staging origin"
            Expect.stringContains accessSetup "storageState" "a domain-scoped Access cookie replaces credential-bearing browser requests"
        }

        test "Package discovery matches exact package identities" {
            Expect.isTrue
                (PackagePublishing.belongsToPackage "FSharp.ViewEngine" "/packages/FSharp.ViewEngine.2026.8.3.nupkg")
                "Core package matches Core"
            Expect.isFalse
                (PackagePublishing.belongsToPackage "FSharp.ViewEngine" "/packages/FSharp.ViewEngine.Cli.2026.9.0.nupkg")
                "CLI package does not match Core"
            Expect.isFalse
                (PackagePublishing.belongsToPackage "FSharp.ViewEngine" "/packages/FSharp.ViewEngine.Docs.2026.8.1.nupkg")
                "Docs package does not match Core"
            Expect.isTrue
                (PackagePublishing.belongsToPackage "FSharp.ViewEngine.Cli" "/packages/FSharp.ViewEngine.Cli.2026.9.0.nupkg")
                "CLI package matches CLI"
        }

        test "Expected release assets are exact" {
            Expect.sequenceEqual
                (PackagePublishing.expectedAssetNames "FSharp.ViewEngine.Cli" "2026.9.0")
                [ "FSharp.ViewEngine.Cli.2026.9.0.nupkg"
                  "SHA256SUMS" ]
                "release assets"
        }

        test "Release metadata preserves same-package previous tag" {
            let directory = Path.Combine(Path.GetTempPath(), $"fve-release-tests.{Guid.NewGuid():N}")
            Directory.CreateDirectory directory |> ignore
            try
                let run arguments = PackagePublishing.runProcess true "git" ([ "-C"; directory ] @ arguments) |> ignore
                run [ "init"; "--initial-branch=main" ]
                run [ "config"; "user.email"; "ci@meiermade.com" ]
                run [ "config"; "user.name"; "Test" ]
                File.WriteAllText(Path.Combine(directory, "file"), "content")
                run [ "add"; "file" ]
                run [ "commit"; "-m"; "initial" ]
                run [ "tag"; "v2026.8.0" ]
                run [ "tag"; "cli/v2026.8.0" ]
                run [ "tag"; "docs/v2026.8.0" ]

                let metadata = Release.prepare directory (Path.Combine(directory, "release.json")) "cli/v" "2026.8.1"
                Expect.equal metadata.previousTag (Some "cli/v2026.8.0") "previous CLI tag excludes Core and Docs"
            finally
                Directory.Delete(directory, true)
        }

        test "GitHub Release assets must match exactly" {
            let expected = PackagePublishing.expectedAssetNames "FSharp.ViewEngine" "2026.8.2"
            PackagePublishing.validateReleaseAssets expected (List.rev expected)
            Expect.throws
                (fun () -> PackagePublishing.validateReleaseAssets expected ("extra" :: expected))
                "extra release asset"
            Expect.throws
                (fun () -> PackagePublishing.validateReleaseAssets expected (List.tail expected))
                "missing release asset"
        }

        test "A delayed CLI appears after 17 minutes without any symbol requests" {
            let mutable elapsed = TimeSpan.Zero
            let download _ extension _ =
                Expect.equal extension ".nupkg" "CLI has no symbol package"
                elapsed >= TimeSpan.FromMinutes 17.
            PackagePublishing.awaitArtifacts "FSharp.ViewEngine.Cli" "2026.12.10" download (fun delay -> elapsed <- elapsed + delay)
            Expect.equal elapsed (TimeSpan.FromMinutes 17.) "the observed indexing delay fits the budget"
        }

        test "Core keeps the package while waiting for symbols under one bounded deadline" {
            let mutable elapsed = TimeSpan.Zero
            let mutable downloads = 0
            let download _ extension _ =
                if extension = ".nupkg" && elapsed >= TimeSpan.FromMinutes 15. then
                    downloads <- downloads + 1
                    true
                else false
            Expect.throwsT<InvalidOperationException>
                (fun () -> PackagePublishing.awaitArtifacts "FSharp.ViewEngine" "2026.12.0" download (fun delay -> elapsed <- elapsed + delay))
                "missing symbols stop the release"
            Expect.equal downloads 1 "the indexed package is not downloaded twice"
            Expect.equal elapsed (TimeSpan.FromMinutes 30.) "symbols do not restart the wait"
        }

        test "Checksums cover exactly the selected package and symbols" {
            let dir = Directory.CreateTempSubdirectory()
            try
                let assets = PackagePublishing.expectedAssetNames "FSharp.ViewEngine" "2026.12.0" |> List.map (fun name -> Path.Combine(dir.FullName, name))
                let package, symbols, manifest = assets[0], assets[1], assets[2]
                File.WriteAllText(package, "package")
                File.WriteAllText(symbols, "symbols")
                let verify () = PackagePublishing.verifyChecksums manifest assets
                PackagePublishing.writeChecksums manifest [package; symbols]
                verify ()
                for incomplete in [ []; [package]; [symbols]; [package; package; symbols] ] do
                    PackagePublishing.writeChecksums manifest incomplete
                    Expect.throwsT<InvalidOperationException> verify "missing or duplicate checksum"
            finally
                dir.Delete true
        }

        test "An interrupted Core publication recovers only pinned symbols and rejects changed PDBs" {
            let dir = Directory.CreateTempSubdirectory()
            try
                let package = Path.Combine(dir.FullName, "FSharp.ViewEngine.2026.12.0.nupkg")
                let symbols = Path.ChangeExtension(package, ".snupkg")
                writePackage package [ "lib/core.dll", "core" ]
                writePackage symbols [ "lib/core.pdb", "symbols" ]
                let mutable pushes = []
                let mutable polls = 0
                let download _ destination =
                    if Path.GetExtension(destination:string) = ".nupkg" then
                        File.Copy(package, destination, true)
                        true
                    else
                        polls <- polls + 1
                        if polls < 3 then false
                        else
                            if polls = 3 then File.Copy(symbols, destination, true)
                            else
                                File.Delete destination
                                writePackage destination [ "lib/core.pdb", "changed" ]
                            true
                let resume () =
                    PackagePublishing.reconcilePackages package "FSharp.ViewEngine" "2026.12.0" (Path.Combine(dir.FullName, "published"))
                        download (fun path -> pushes <- path :: pushes) ignore
                resume ()
                Expect.equal polls 3 "wait for indexing even when the symbol push returns immediately"
                Expect.throwsT<InvalidOperationException> resume "changed symbols must stop release"
                Expect.equal pushes [symbols] "never repush Core or overwrite mismatched symbols"
            finally
                dir.Delete true
        }

        test "Repository-signed NuGet package matches verified package" {
            let directory = Path.Combine(Path.GetTempPath(), $"fve-build-tests.{Guid.NewGuid():N}")
            Directory.CreateDirectory directory |> ignore
            try
                let expected = Path.Combine(directory, "expected.nupkg")
                let signed = Path.Combine(directory, "signed.nupkg")
                writePackage expected [ "lib/net8.0/a.dll", "same"; "README.md", "same" ]
                writePackage signed [ "lib/net8.0/a.dll", "same"; "README.md", "same"; ".signature.p7s", "signature" ]
                PackagePublishing.verifyPublishedPackage expected signed
            finally
                Directory.Delete(directory, true)
        }

        test "Changed NuGet package is rejected" {
            let directory = Path.Combine(Path.GetTempPath(), $"fve-build-tests.{Guid.NewGuid():N}")
            Directory.CreateDirectory directory |> ignore
            try
                let expected = Path.Combine(directory, "expected.nupkg")
                let changed = Path.Combine(directory, "changed.nupkg")
                writePackage expected [ "README.md", "expected" ]
                writePackage changed [ "README.md", "changed"; ".signature.p7s", "signature" ]
                Expect.throws
                    (fun () -> PackagePublishing.verifyPublishedPackage expected changed)
                    "changed package"
            finally
                Directory.Delete(directory, true)
        }
    ]

[<EntryPoint>]
let main args = runTestsWithCLIArgs [] args tests
