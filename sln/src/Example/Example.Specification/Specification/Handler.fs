module Example.Specification.Specification.Handler

open System
open Microsoft.AspNetCore.Http
open Microsoft.AspNetCore.WebUtilities
open Giraffe
open Example.Specification.Web
open Example.Specification.Web.Demo
open Example.UI.Views.Model

let private tryPage (path: string) =
    let path = path.TrimEnd('/')
    let prefix = "/examples/specification"
    if path = prefix then Some ""
    elif path.StartsWith(prefix + "/", StringComparison.Ordinal) then
        let page = path.Substring(prefix.Length + 1)
        if List.contains page View.pages then Some page else None
    else None

let private query services context page =
    let requested = Common.Request.query context
    let workspace =
        if List.contains page View.workflowPages then (View.productContext page requested).workspaceSelection
        else requested.workspaceSelection
    { requested with workspaceSelection = workspace
                     topBarActions = Common.View.actions services.config (requested.embedded || requested.fixture) }
    |> Session.apply services context

let private product services workflow requested =
    let productQuery =
        { View.productContext workflow requested with
            appMode = false; fixture = true; previewId = ""; topBarActions = [] }
    Workflow.render services.config.docsUrl (View.productPage workflow requested) productQuery

let private renderProduct services context workflow location response =
    let content = product services workflow response |> View.renderProduct workflow location
    Common.View.render context (View.title workflow) content

let get services catalogDemo : HttpHandler =
    fun next context ->
        let path = context.Request.Path.Value
        let review = path.EndsWith("/review", StringComparison.Ordinal)
        let page =
            if not review then tryPage path
            elif context.Request.Headers["Datastar-Request"].ToString() = "true" then tryPage (path.Substring(0, path.Length - "/review".Length))
            else None
        match page with
        | Some page ->
            let requested = query services context page
            if requested.fixture then
                if List.contains page View.workflowPages then
                    let productPage = View.productPage page requested
                    if not (Workflow.available requested.records productPage) then System.Threading.Tasks.Task.FromResult None
                    else
                        let requested = Workflow.collectionNotification services context productPage requested
                        renderProduct services context page requested requested next context
                else (setStatusCode 404 >=> text "Choose a product workflow fixture.") next context
            else Common.View.render context (View.title page) (View.render catalogDemo page requested) next context
        | None -> System.Threading.Tasks.Task.FromResult None

let private finish services catalogDemo (destination: string) (submitted: Query) : HttpHandler =
    fun next context ->
        if not (Common.View.isDatastar context) then
            (setStatusCode 303 >=> setHttpHeader "Location" destination >=> text "") next context
        else
            let parts = destination.Split('?', 2)
            let values = QueryHelpers.ParseQuery(parts |> Array.tryItem 1 |> Option.defaultValue "")
            match tryPage parts[0] with
            | Some workflow ->
                let requested = Common.Request.queryFromValues (fun name -> match values.TryGetValue name with true, value -> string value | _ -> "")
                let requested =
                    { requested with records = submitted.records; notification = submitted.notification
                                     topBarActions = Common.View.actions services.config (requested.embedded || requested.fixture) }
                let content =
                    if requested.fixture then product services workflow requested |> View.renderProduct workflow requested
                    else View.render catalogDemo workflow requested
                Common.View.renderDestination context destination (View.title workflow) content next context
            | None -> skipPipeline

let post services catalogDemo form : HttpHandler =
    fun next context ->
        match tryPage (string context.Request.Path) with
        | Some workflow when List.contains workflow View.workflowPages ->
            let requested = { query services context workflow with specification = true }
            // Keep the public fixture address separate from in-place form outcomes.
            Workflow.submit services (fun context -> renderProduct services context workflow requested) (finish services catalogDemo)
                (View.productPage workflow requested) requested form next context
        | _ -> System.Threading.Tasks.Task.FromResult None
