module ReviewedRelease

open System.IO
open System.Text.Json
open PackagePublishing

let private require condition message = if not condition then invalidOp message
let private field (name:string) (item:JsonElement) = item.GetProperty(name)
let private text name item = (field name item).GetString()

// Only package publication is bound to the current main checkout.
let checkPackageSource commit =
    let head = runProcess true "gh" ["api"; "repos/meiermade/FSharp.ViewEngine/git/ref/heads/main"; "--jq"; ".object.sha"]
    require (head = commit) "Main advanced. Verify the package source again."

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

let acceptedCandidate repository =
    let state = runProcess true "pulumi" ["-C"; Path.Combine(repository, "pulumi"); "stack"; "output"; "--json"; "--stack"; "meiermade/fsharp-view-engine/dev"]
    use document = JsonDocument.Parse state
    let root = document.RootElement
    let commit = text "releaseCommit" root
    let image, example = text "imageDigest" root, text "exampleImageDigest" root
    validateCandidate commit image example (text "origin" root) ((field "e2eReady" root).GetBoolean())
    verifyDeployment "fsharpviewengine-dev" ["fsharpviewengine-dev"] image
    verifyDeployment "fsharpviewengine-dev-example" ["example"; "spec"; "docs"; "presentation"] example
    commit, image, example
