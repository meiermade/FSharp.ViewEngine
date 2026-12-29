module ReviewedRelease

open System.IO
open System.Text.Json
open System.Text.RegularExpressions
open PackagePublishing

let private repo = "meiermade/FSharp.ViewEngine"
let private gh = runProcess true "gh"
let private require condition message = if not condition then invalidOp message
let private field (name:string) (item:JsonElement) = item.GetProperty(name)
let private text name item = (field name item).GetString()

let checkCurrent (release:string) (commit:string) =
    require (Regex.IsMatch(release, @"\A[1-9][0-9]*:[1-9][0-9]*\z")) "Expected release run_id:attempt."
    require (Regex.IsMatch(commit, @"\A[a-f0-9]{40}\z")) "Invalid dispatch commit."
    let head = gh ["api"; $"repos/{repo}/git/ref/heads/main"; "--jq"; ".object.sha"]
    require (head = commit) "Main advanced. Review staging again."
    // GitHub orders by creation, not by the start of a rerun. Filter main after pagination.
    let history = gh ["api"; $"repos/{repo}/actions/workflows/deploy-staging.yml/runs?per_page=100"; "--paginate"; "--slurp"]
    use pages = JsonDocument.Parse history
    let runs =
        pages.RootElement.EnumerateArray()
        |> Seq.collect (fun page -> (field "workflow_runs" page).EnumerateArray())
        |> Seq.filter (fun job -> text "head_branch" job = "main")
        |> Seq.toArray
    require (runs.Length > 0 && Array.forall (fun job -> text "status" job = "completed") runs) "Missing or pending staging deployment."
    let started job = (field "run_started_at" job).GetDateTimeOffset()
    let job = Array.maxBy started runs
    require (Array.filter (fun other -> started other = started job) runs |> Array.length = 1) "Ambiguous latest staging attempt."
    let id = (field "id" job).GetRawText()
    let attempt = (field "run_attempt" job).GetRawText()
    require (release = $"{id}:{attempt}") "Staging changed. Review the latest run and attempt."
    require (text "full_name" (field "repository" job) = repo && text "full_name" (field "head_repository" job) = repo
             && text "path" job = ".github/workflows/deploy-staging.yml" && text "event" job = "push"
             && text "conclusion" job = "success" && text "head_sha" job = commit) "Expected a successful staging push at the dispatch revision."

let private receipt release commit =
    checkCurrent release commit
    let parts = release.Split(':')
    let scratch = Directory.CreateTempSubdirectory("fve-acceptance-")
    try
        gh ["run"; "download"; parts[0]; "--repo"; repo; "--name"; $"staging-accepted-{parts[1]}"; "--dir"; scratch.FullName] |> ignore
        let file = FileInfo(Path.Combine(scratch.FullName, "staging.json"))
        require (file.Exists && file.Length <= 16384L) "Missing or oversized staging receipt."
        use document = JsonDocument.Parse(File.ReadAllText file.FullName)
        let evidence = document.RootElement
        require (text "repository" evidence = repo && text "release" evidence = release && text "commit" evidence = commit) "Staging receipt identity mismatch."
        let image, example = text "image" evidence, text "exampleImage" evidence
        let valid name (value:string) = Regex.IsMatch(value, $@"\A[a-z0-9-]+-docker\.pkg\.dev/[a-z0-9-]+/[a-z0-9_-]+/{name}(:{commit})?@sha256:[a-f0-9]{{64}}\z")
        require (valid "fsharpviewengine" image && valid "fsharpviewengine-example" example
                 && image[..image.LastIndexOf('/')-1] = example[..example.LastIndexOf('/')-1]) "Expected immutable Docs and Example images from one repository."
        image, example
    finally
        scratch.Delete(true)

let private verifyDeployment name containers expected =
    let state = runProcess true "pulumi" ["env"; "run"; "meiermade/fsharpviewengine/dev"; "--"; "kubectl"; "get"; "deployment"; name; "-n"; "fsharpviewengine-dev"; "-o"; "json"]
    use document = JsonDocument.Parse state
    let root = document.RootElement
    let spec, status = field "spec" root, field "status" root
    let count key item = (field key item).GetInt64()
    let replicas = count "replicas" spec
    require (replicas > 0L && count "observedGeneration" status = count "generation" (field "metadata" root)
             && (["replicas"; "updatedReplicas"; "readyReplicas"; "availableReplicas"] |> List.forall (fun key -> count key status = replicas)))
        $"Staging rollout incomplete: {name}."
    let pod = spec |> field "template" |> field "spec"
    for container in containers do
        let actual = (field "containers" pod).EnumerateArray() |> Seq.filter (fun c -> text "name" c = container) |> Seq.exactlyOne
        require (text "image" actual = expected) $"Staging image changed: {name}/{container}."

let acceptedCandidate repository release commit =
    let image, example = receipt release commit
    let state = runProcess true "pulumi" ["-C"; Path.Combine(repository, "pulumi"); "stack"; "output"; "--json"; "--stack"; "meiermade/fsharp-view-engine/dev"]
    use document = JsonDocument.Parse state
    let root = document.RootElement
    validateCandidate commit (text "releaseCommit" root) (text "imageDigest" root) (text "origin" root) ((field "e2eReady" root).GetBoolean())
    require (text "imageDigest" root = image && text "exampleImageDigest" root = example) "Stack outputs differ from the reviewed release."
    verifyDeployment "fsharpviewengine-dev" ["fsharpviewengine-dev"] image
    verifyDeployment "fsharpviewengine-dev-example" ["example"; "spec"; "docs"; "presentation"] example
    checkCurrent release commit
    image, example
