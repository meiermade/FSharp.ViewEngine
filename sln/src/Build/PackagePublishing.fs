module PackagePublishing

open System
open System.Diagnostics
open System.IO
open System.IO.Compression
open System.Net
open System.Net.Http
open System.Security.Cryptography
open System.Text.Json
open System.Text.RegularExpressions

[<RequireQualifiedAccess>]
type Package =
    | ViewEngine
    | Cli

    member this.Id =
        match this with
        | Package.ViewEngine -> "FSharp.ViewEngine"
        | Package.Cli -> "FSharp.ViewEngine.Cli"

    member this.TagPrefix =
        match this with
        | Package.ViewEngine -> "v"
        | Package.Cli -> "cli/v"

type PackageDependency =
    { package:Package
      minimumVersion:string }

type Inputs =
    { package:Package
      version:string
      minimumDependency:PackageDependency option
      markLatest:bool }

type SelectionInputs =
    { name:string
      coreVersion:string
      cliVersion:string
      core:Inputs option
      cli:Inputs option }

type PackageState =
    { latestVersion:string option
      changedSinceLatest:bool }

let private stableVersionPattern = Regex("^[0-9]{4}\\.[0-9]{1,2}\\.[0-9]+$")

let private requireStableVersion (description:string) (value:string) =
    if not (stableVersionPattern.IsMatch value) then
        invalidArg description $"{description} must use YYYY.M.MINOR form, found: {value}"
    value

let validateInputs packageId version minimumDependencyVersion markLatest =
    let version = requireStableVersion "Package version" version

    match packageId, minimumDependencyVersion with
    | "FSharp.ViewEngine", None when markLatest ->
        { package = Package.ViewEngine
          version = version
          minimumDependency = None
          markLatest = true }
    | "FSharp.ViewEngine", Some _ ->
        invalidArg (nameof minimumDependencyVersion) "Core releases must not specify a minimum dependency version."
    | "FSharp.ViewEngine", None ->
        invalidArg (nameof markLatest) "Core releases must be the repository-wide Latest release."
    | "FSharp.ViewEngine.Cli", None when not markLatest ->
        { package = Package.Cli
          version = version
          minimumDependency = None
          markLatest = false }
    | "FSharp.ViewEngine.Cli", Some _ ->
        invalidArg (nameof minimumDependencyVersion) "CLI releases must not specify a package dependency version."
    | "FSharp.ViewEngine.Cli", None ->
        invalidArg (nameof markLatest) "CLI releases must not become the repository-wide Latest release."
    | "FSharp.ViewEngine.Components", _ ->
        invalidArg (nameof packageId) "The Components package release train is retired. Publish FSharp.ViewEngine.Cli instead."
    | "FSharp.ViewEngine.Docs", _ ->
        invalidArg (nameof packageId) "The Docs release train is retired. Publish FSharp.ViewEngine.Cli instead."
    | package, _ -> invalidArg (nameof packageId) $"Unsupported package: {package}"

let validateSelection selection coreVersion cliVersion =
    let coreVersion = requireStableVersion "Core version" coreVersion
    let cliVersion = requireStableVersion "CLI version" cliVersion
    let create core cli =
        { name = selection
          coreVersion = coreVersion
          cliVersion = cliVersion
          core = core
          cli = cli }

    match selection with
    | "core" -> create (Some(validateInputs "FSharp.ViewEngine" coreVersion None true)) None
    | "cli" -> create None (Some(validateInputs "FSharp.ViewEngine.Cli" cliVersion None false))
    | "both" ->
        create
            (Some(validateInputs "FSharp.ViewEngine" coreVersion None true))
            (Some(validateInputs "FSharp.ViewEngine.Cli" cliVersion None false))
    | "docs" -> create None None
    | value -> invalidArg (nameof selection) $"Unsupported package selection: {value}"

let validateCoherence (selection:SelectionInputs) coreState cliState =
    let validate package version (state:PackageState) selected =
        if selected && not state.changedSinceLatest then
            invalidOp $"{package} has not changed since its latest package tag and must not be republished."
        match selected, state.latestVersion with
        | false, Some latestVersion when version <> latestVersion ->
            invalidOp $"{package} must retain its latest tagged version {latestVersion}, found {version}."
        | false, None -> invalidOp $"{package} has no published package tag."
        | true, Some latestVersion when Version(version) <= Version(latestVersion) ->
            invalidOp $"{package} selected version {version} must be newer than {latestVersion}."
        | _ -> ()
    validate "FSharp.ViewEngine" selection.coreVersion coreState selection.core.IsSome
    validate "FSharp.ViewEngine.Cli" selection.cliVersion cliState selection.cli.IsSome

/// Package versions and Docs snapshot identity are intentionally separate.
type ReleasePlan =
    { release:string
      commit:string
      image:string
      exampleImage:string
      requested:string
      packages:string
      coreVersion:string
      cliVersion:string
      docsCoreVersion:string
      docsCliVersion:string
      promoteDocs:bool }

let planRelease requested release commit image exampleImage (now:DateTimeOffset) coreState cliState docsChanged coreVersions cliVersions =
    let core,cli,promoteDocs =
        match requested with
        | "auto" -> coreState.changedSinceLatest, cliState.changedSinceLatest, docsChanged
        | "core" -> coreState.changedSinceLatest, false, false
        | "cli" -> false, cliState.changedSinceLatest, false
        | "both" -> coreState.changedSinceLatest, cliState.changedSinceLatest, false
        | "docs" -> false, false, true
        | value -> invalidArg (nameof requested) $"Unsupported release selection: {value}"
    if not (core || cli || promoteDocs) then invalidOp "No selected projects have changed."
    let packageVersion selected (state:PackageState) published =
        if selected then Release.nextVersion now (Seq.append (Option.toList state.latestVersion) published)
        else state.latestVersion |> Option.defaultWith (fun () -> invalidOp "An unselected package has no published tag.")
    let coreVersion = packageVersion core coreState coreVersions
    let cliVersion = packageVersion cli cliState cliVersions
    let packages = match core,cli with true,true -> "both" | true,false -> "core" | false,true -> "cli" | _ -> "docs"
    validateCoherence (validateSelection packages coreVersion cliVersion) coreState cliState
    let snapshot selected state version = if selected || not state.changedSinceLatest then version else "unreleased"
    { release = release; commit = commit; image = image; exampleImage = exampleImage; requested = requested; packages = packages
      coreVersion = coreVersion; cliVersion = cliVersion
      docsCoreVersion = snapshot core coreState coreVersion
      docsCliVersion = snapshot cli cliState cliVersion
      promoteDocs = promoteDocs }

let private planJsonOptions = JsonSerializerOptions(WriteIndented = true)

let writePlan path (plan:ReleasePlan) =
    Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath path)) |> ignore
    File.WriteAllText(path, JsonSerializer.Serialize(plan, planJsonOptions) + Environment.NewLine)

let readPlan path = JsonSerializer.Deserialize<ReleasePlan>(File.ReadAllText path, planJsonOptions)

let validatePinnedPlan requested release commit (plan:ReleasePlan) =
    if plan.requested <> requested || plan.release <> release || plan.commit <> commit then
        invalidOp "Pinned release transaction does not match the requested selection/source."
    if not (Regex.IsMatch(plan.commit, @"\A[a-f0-9]{40}\z")) || not ([plan.image; plan.exampleImage] |> List.forall (fun image -> Regex.IsMatch(image, @"@sha256:[a-f0-9]{64}\z"))) then
        invalidOp "Pinned release transaction requires an exact commit and immutable image."
    validateSelection plan.packages plan.coreVersion plan.cliVersion |> ignore
    for snapshot,version in [plan.docsCoreVersion,plan.coreVersion; plan.docsCliVersion,plan.cliVersion] do
        if snapshot <> "unreleased" && snapshot <> version then invalidOp "Pinned Docs snapshot differs from its package version."
    if plan.requested = "docs" && (plan.packages <> "docs" || not plan.promoteDocs) then
        invalidOp "Docs-only transactions cannot publish packages."
    if plan.requested <> "auto" && plan.requested <> "docs" && plan.promoteDocs then
        invalidOp "Package-only transactions cannot promote Docs."

let validateLocalPackage (package:Package) version (packagePath:string) =
    let version = requireStableVersion "Minimum dependency version" version
    let expectedName = $"{package.Id}.{version}.nupkg"
    if not (File.Exists packagePath) || Path.GetFileName(packagePath) <> expectedName then
        invalidOp $"Expected selected {package.Id} package {expectedName}, found: {packagePath}"

let belongsToPackage (packageId:string) (path:string) =
    let fileName = Path.GetFileName path
    let versionStart = packageId.Length + 1
    fileName.StartsWith($"{packageId}.", StringComparison.Ordinal)
    && fileName.Length > versionStart
    && Char.IsDigit fileName[versionStart]

let expectedAssetNames packageId version =
    [ $"{packageId}.{version}.nupkg"
      if packageId <> "FSharp.ViewEngine.Cli" then $"{packageId}.{version}.snupkg"
      "SHA256SUMS" ]

let validateReleaseAssets expected actual =
    let expected = List.sort expected
    let actual = List.sort actual
    if actual <> expected then
        let expectedList = String.concat ", " expected
        let actualList = String.concat ", " actual
        invalidOp $"GitHub Release assets differ. Expected: {expectedList}. Actual: {actualList}."

let private archiveContents path =
    use archive = ZipFile.OpenRead path
    archive.Entries
    |> Seq.filter (fun entry ->
        not (String.IsNullOrEmpty entry.Name)
        && not (String.Equals(entry.FullName, ".signature.p7s", StringComparison.OrdinalIgnoreCase)))
    |> Seq.map (fun entry ->
        use stream = entry.Open()
        use content = new MemoryStream()
        stream.CopyTo content
        entry.FullName, content.ToArray())
    |> Map.ofSeq

let verifyPublishedPackage expectedPath publishedPath =
    let expected = archiveContents expectedPath
    let published = archiveContents publishedPath
    let expectedNames = expected |> Map.keys |> Set.ofSeq
    let publishedNames = published |> Map.keys |> Set.ofSeq

    if expectedNames <> publishedNames then
        let expectedList = String.concat ", " expectedNames
        let publishedList = String.concat ", " publishedNames
        invalidOp $"Published package entries differ. Expected: {expectedList}. Actual: {publishedList}."

    for KeyValue(name, expectedContent) in expected do
        if expectedContent <> published[name] then
            invalidOp $"Published package entry differs: {name}"

let private sha256 path =
    use stream = File.OpenRead path
    SHA256.HashData stream |> Convert.ToHexString |> fun value -> value.ToLowerInvariant()

let private checksums packagePaths =
    packagePaths |> List.map (fun path -> $"{sha256 path}  {Path.GetFileName path}")

let writeChecksums outputPath packagePaths =
    File.WriteAllLines(outputPath, checksums packagePaths)

let verifyChecksums checksumPath assets =
    let expected = assets |> List.except [checksumPath] |> checksums |> List.sort
    let actual = File.ReadAllLines checksumPath |> Array.toList |> List.sort
    if actual <> expected then invalidOp $"Checksum manifest does not match the selected package assets: {checksumPath}"

let runProcess captureOutput command arguments =
    let startInfo = ProcessStartInfo(command)
    startInfo.UseShellExecute <- false
    startInfo.RedirectStandardOutput <- captureOutput
    startInfo.RedirectStandardError <- captureOutput
    for argument in arguments do startInfo.ArgumentList.Add argument

    use childProcess = Process.Start startInfo
    let output = if captureOutput then childProcess.StandardOutput.ReadToEnd() else ""
    let error = if captureOutput then childProcess.StandardError.ReadToEnd() else ""
    childProcess.WaitForExit()

    if childProcess.ExitCode <> 0 then
        invalidOp $"{command} failed with exit code {childProcess.ExitCode}. {error.Trim()}"
    output.Trim()

let private processExitCode command arguments =
    let startInfo = ProcessStartInfo(command)
    startInfo.UseShellExecute <- false
    startInfo.RedirectStandardOutput <- true
    startInfo.RedirectStandardError <- true
    for argument in arguments do startInfo.ArgumentList.Add argument
    use childProcess = Process.Start startInfo
    childProcess.WaitForExit()
    childProcess.ExitCode

let private packageUrl (packageId:string) (version:string) =
    let slug = packageId.ToLowerInvariant()
    $"https://api.nuget.org/v3-flatcontainer/{slug}/{version}/{slug}.{version}.nupkg"

let private symbolsUrl (packageId:string) (version:string) =
    let fileName = $"{packageId.ToLowerInvariant()}.{version}.snupkg"
    $"https://globalcdn.nuget.org/symbol-packages/{fileName}"

let packageStateAt repository commit tagPattern (tagPrefix:string) paths =
    let tags =
        runProcess true "git" [ "-C"; repository; "tag"; "--list"; tagPattern; "--sort=-version:refname" ]
        |> fun value -> value.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)

    match tags |> Array.tryHead with
    | None ->
        { latestVersion = None
          changedSinceLatest = true }
    | Some tag ->
        if not (tag.StartsWith(tagPrefix, StringComparison.Ordinal)) then
            invalidOp $"Latest tag {tag} does not start with {tagPrefix}."
        let version = tag.Substring(tagPrefix.Length) |> requireStableVersion "Tagged package version"
        let changed =
            match processExitCode "git" ([ "-C"; repository; "diff"; "--quiet"; tag; commit; "--" ] @ paths) with
            | 0 -> false
            | 1 -> true
            | code -> invalidOp $"git diff for {tagPattern} failed with exit code {code}."
        { latestVersion = Some version
          changedSinceLatest = changed }

let packageStateSinceLatestTag repository = packageStateAt repository "HEAD"

let publishedVersions (package:Package) =
    use client = new HttpClient(Timeout = TimeSpan.FromSeconds 30.)
    let slug = package.Id.ToLowerInvariant()
    use response = client.GetAsync($"https://api.nuget.org/v3-flatcontainer/{slug}/index.json").GetAwaiter().GetResult()
    if response.StatusCode = HttpStatusCode.NotFound then []
    else
        response.EnsureSuccessStatusCode() |> ignore
        use document = JsonDocument.Parse(response.Content.ReadAsStringAsync().GetAwaiter().GetResult())
        document.RootElement.GetProperty("versions").EnumerateArray()
        |> Seq.map _.GetString()
        |> Seq.filter stableVersionPattern.IsMatch
        |> Seq.toList

let validateCandidate (commit:string) image example origin ready =
    if origin <> "https://fve.meiermade.net" || not ready || not (Regex.IsMatch(commit, @"\A(?!0+\z)[a-f0-9]{40}\z")) then
        invalidOp "Expected a ready staging deployment with an exact commit."
    let repositoryFor suffix (value:string) =
        let matched = Regex.Match(value, $@"\A([a-z0-9-]+-docker\.pkg\.dev/[a-z0-9-]+/[a-z0-9_-]+)/fsharpviewengine{suffix}:{commit}@sha256:(?!0+\z)[a-f0-9]{{64}}\z")
        if not matched.Success then invalidOp "Expected a staging digest tagged with the release commit."
        matched.Groups[1].Value
    if repositoryFor "" image <> repositoryFor "-example" example then invalidOp "Staging image repositories differ."

let runArtifactNames githubRepository runId =
    runProcess true "gh" ["api"; $"repos/{githubRepository}/actions/runs/{runId}/artifacts"; "--paginate"; "--jq"; ".artifacts[] | select(.expired == false) | .name"]
    |> fun value -> value.Split('\n', StringSplitOptions.RemoveEmptyEntries) |> Set.ofArray

let private tryDownload (client:HttpClient) (url:string) (outputPath:string) =
    use response = client.GetAsync(url).GetAwaiter().GetResult()
    if response.StatusCode = HttpStatusCode.NotFound then false
    else
        response.EnsureSuccessStatusCode() |> ignore
        use source = response.Content.ReadAsStream()
        use destination = File.Create outputPath
        source.CopyTo destination
        true

let confirmPublished packageId version =
    use client = new HttpClient()
    use response = client.GetAsync(packageUrl packageId version, HttpCompletionOption.ResponseHeadersRead).GetAwaiter().GetResult()
    if response.StatusCode = HttpStatusCode.NotFound then false
    else
        response.EnsureSuccessStatusCode() |> ignore
        true

// Core and its symbols are indexed independently. Keep each successful download
// and give the whole set one polling budget, not a separate wait per file.
let awaitArtifacts packageId version download pause =
    let mutable remaining = 60
    let wait url extension =
        let mutable first = true
        while not (download url extension first) do
            if remaining = 0 then
                invalidOp $"{packageId} {version}{extension} was not available from NuGet after 30 minutes. Retry from the staging gate, not all jobs."
            if first || remaining % 10 = 0 then
                printfn "Waiting for NuGet indexing: %s %s%s." packageId version extension
            first <- false
            pause (TimeSpan.FromSeconds 30.)
            remaining <- remaining - 1
    wait (packageUrl packageId version) ".nupkg"
    if packageId <> "FSharp.ViewEngine.Cli" then wait (symbolsUrl packageId version) ".snupkg"

let downloadPublishedArtifacts packageId version outputDirectory =
    Directory.CreateDirectory outputDirectory |> ignore
    use client = new HttpClient()
    let path extension = Path.Combine(outputDirectory, $"{packageId}.{version}{extension}")
    awaitArtifacts packageId version (fun url extension _ -> tryDownload client url (path extension)) Threading.Thread.Sleep
    path ".nupkg"

let reconcilePackages packagePath packageId version outputDirectory download push pause =
    Directory.CreateDirectory outputDirectory |> ignore
    let resolve url extension first =
        let expected = Path.ChangeExtension(packagePath, extension)
        let published = Path.Combine(outputDirectory, Path.GetFileName expected)
        if download url published then
            verifyPublishedPackage expected published
            true
        else
            if first then push expected
            false
    awaitArtifacts packageId version resolve pause

let publishOrVerify packagePath packageId version apiKey outputDirectory checkCurrent =
    use client = new HttpClient()
    let push path =
        checkCurrent ()
        // A duplicate may still be indexing. Only matching downloads count as success.
        let flags = if path = packagePath then [ "--no-symbols" ] else []
        let args = [ "nuget"; "push"; path; "--source"; "https://api.nuget.org/v3/index.json"; "--api-key"; apiKey; "--skip-duplicate" ]
        runProcess false "dotnet" (args @ flags) |> ignore
    reconcilePackages packagePath packageId version outputDirectory (tryDownload client) push Threading.Thread.Sleep

let ensureTag repository tag commit =
    let head = runProcess true "git" [ "-C"; repository; "rev-parse"; "HEAD" ]
    if head <> commit then invalidOp $"Release commit is {commit}, but HEAD is {head}."

    if processExitCode "git" [ "-C"; repository; "rev-parse"; "--verify"; $"refs/tags/{tag}" ] = 0 then
        let existingCommit = runProcess true "git" [ "-C"; repository; "rev-list"; "-n"; "1"; tag ]
        if existingCommit <> commit then invalidOp $"Release tag {tag} points to {existingCommit}, not {commit}."
    else
        // Authenticate only the tag creation request, not the checkout.
        runProcess true "gh" [ "api"; "repos/{owner}/{repo}/git/refs"; "-f"; $"ref=refs/tags/{tag}"; "-f"; $"sha={commit}" ] |> ignore

let reconcileGitHubRelease repository packageId version tag previousTag markLatest (assetPaths:string list) =
    let expectedAssets = assetPaths |> List.map Path.GetFileName |> List.sort
    let latestArgument = if markLatest then "--latest" else "--latest=false"
    let common = [ "--repo"; repository ]

    if processExitCode "gh" ([ "release"; "view"; tag ] @ common) = 0 then
        let existingAssets =
            runProcess true "gh" ([ "release"; "view"; tag ] @ common @ [ "--json"; "assets"; "--jq"; ".assets[].name" ])
            |> fun output -> output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries) |> Array.sort |> Array.toList

        try validateReleaseAssets expectedAssets existingAssets
        with :? InvalidOperationException as error -> invalidOp $"GitHub Release {tag}: {error.Message}"

        runProcess false "gh" ([ "release"; "edit"; tag ] @ common @ [ latestArgument ]) |> ignore
    else
        let notes =
            match previousTag with
            | Some previous -> [ "--generate-notes"; "--notes-start-tag"; previous ]
            | None -> [ "--notes"; $"Initial {packageId} package release." ]

        runProcess false "gh" (
            [ "release"; "create"; tag ]
            @ common
            @ [ "--verify-tag"; "--title"; $"{packageId} {version}"; latestArgument ]
            @ notes
            @ assetPaths)
        |> ignore
