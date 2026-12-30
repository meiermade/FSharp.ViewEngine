module internal Example.Application.Web.Demo.Workflow

open Microsoft.AspNetCore.Http
open Giraffe
open Example.Application.Web.Common
open Example.UI.Views.Model
open Example.UI.Views.ViewData
open Example.Application.Web
open Ledger.Operations

let available (records: Records) = function
    | ApplicationPage.Account id -> records.accounts |> List.exists (fun row -> row.id = id)
    | ApplicationPage.EditAccount id | ApplicationPage.DeleteAccount id ->
        records.accounts |> List.exists (fun row -> row.id = id && not (isRoot row))
    | ApplicationPage.Transaction id | ApplicationPage.EditTransaction id | ApplicationPage.DeleteTransaction id ->
        records.transactions |> List.exists (fun row -> row.id = id)
    | _ -> true

let collectionNotification services context page query =
    match page with
    | ApplicationPage.Accounts -> Session.takeNotification services context query SelectionResource.Accounts
    | ApplicationPage.Transactions -> Session.takeNotification services context query SelectionResource.Transactions
    | _ -> query

/// The HTTP edge runs use cases; the shared UI renderer receives their typed outcomes.
let render (services: ServerServices) context page (query: Query) =
    let records = Session.records services context query.workspaceSelection
    let background = backgroundPage query page
    let query =
        match background with
        | ApplicationPage.Account id -> { query with account = string id }
        | _ -> query
    let home =
        match background with
        | ApplicationPage.Home | ApplicationPage.Account _ ->
            Ledger.Home.readHome
                { records = records; account = query.account; period = query.range
                  comparison = query.comparison; startDate = query.startDate; endDate = query.endDate }
            |> Projection.home records |> Some
        | _ -> None
    let query =
        { query with
            submitAction = fun pending ->
                $"if (!${pending}) {{ @post(el.getAttribute('action'), {{ contentType: 'form', retry: 'never' }}) }}"
            home = home
            profileValidation =
                if page = ApplicationPage.EditProfile && query.state = "invalid" then
                    Projection.profileError (profileRequest query) else None
            organizationValidation =
                if page = ApplicationPage.EditOrganization && query.state = "invalid" then
                    Projection.organizationError (organizationRequest query) else None
            workspaceValidation =
                match page with
                | ApplicationPage.EditWorkspace id when query.state = "invalid" ->
                    Projection.workspaceError (workspaceRequest query id)
                | _ -> None }
    Example.UI.Views.Product.render services.config.docsUrl page query

let private isEditor = function
    | ApplicationPage.CreateAccount | ApplicationPage.EditAccount _ | ApplicationPage.EditProfile
    | ApplicationPage.EditOrganization | ApplicationPage.EditWorkspace _ | ApplicationPage.EditTransaction _ -> true
    | _ -> false

let private withUpdate query = function
    | Some (records, notification) -> { query with records = records; notification = notification }
    | None -> query

let private selectionResource = function
    | ApplicationPage.Accounts | ApplicationPage.DeleteAccount _ -> SelectionResource.Accounts
    | _ -> SelectionResource.Transactions

/// Run the use case before choosing an in-place response or a destination.
let submit services renderPage finish page (requested: Query) (form: IFormCollection) : HttpHandler =
    fun next context ->
        task {
            // Example-only latency keeps the actual request indicator observable.
            if isEditor page then do! System.Threading.Tasks.Task.Delay(1000, context.RequestAborted)
            let submitted = Request.submitted context form |> Session.apply services context
            let submitted = { submitted with specification = requested.specification }
            let topBarActions = View.actions services.config (context.Request.Query["embedded"].ToString() = "1")
            let outcome =
                if not (available submitted.records page) then None
                else
                    match page with
                    | ApplicationPage.Accounts | ApplicationPage.Account _ | ApplicationPage.CreateAccount
                    | ApplicationPage.EditAccount _ | ApplicationPage.DeleteAccount _ ->
                        Actions.Accounts.submit services context submitted page form
                    | ApplicationPage.Transactions | ApplicationPage.Transaction _
                    | ApplicationPage.EditTransaction _ | ApplicationPage.DeleteTransaction _ ->
                        Actions.Transactions.submit services context submitted page form
                    | ApplicationPage.EditOrganization | ApplicationPage.EditWorkspace _ -> Actions.Settings.submit page form
                    | ApplicationPage.EditProfile -> Actions.Profile.submit page form
                    | _ -> None
            match outcome with
            | Some result when result.draft.IsNone
                               && List.contains result.state ["delete-confirm"; "delete-blocked"; "selected"]
                               && (page = ApplicationPage.Accounts || page = ApplicationPage.Transactions) ->
                let response = { submitted with state = result.state; selection = result.selection; topBarActions = topBarActions }
                return! renderPage context page response next context
            | Some ({ draft = Some draft } as result) ->
                context.Response.Headers.CacheControl <- "private, no-store"
                // SSE initializes no-cache headers; keep private drafts no-store at flush too.
                context.Response.OnStarting(fun () ->
                    context.Response.Headers.CacheControl <- "private, no-store"
                    System.Threading.Tasks.Task.CompletedTask)
                let _, variant, resource = specificationDestination page result.state
                let response =
                    { submitted with state = result.state; specState = variant; resource = resource
                                     editorDraft = Some draft; topBarActions = topBarActions }
                return! renderPage context page response next context
            | Some result when result.state = "validated" && isEditor page ->
                let response = withUpdate submitted result.updated
                let destination =
                    collectionHref
                        { response with state = ""; editorDraft = None; overlayFrom = "" }
                        (backgroundPage response page)
                if result.updated.IsSome then
                    context.Response.Headers.CacheControl <- "private, no-store"
                return! finish destination response next context
            | Some result ->
                let updated =
                    if result.state = "selection-invalid" then Some (Session.notify services context submitted (selectionResource page) result.state)
                    else result.updated
                let response = withUpdate submitted updated
                context.Response.Headers.CacheControl <- "private, no-store"
                let collectionContext =
                    match page with
                    | ApplicationPage.Accounts | ApplicationPage.Transactions | ApplicationPage.CreateAccount
                    | ApplicationPage.EditAccount _ | ApplicationPage.DeleteAccount _ | ApplicationPage.DeleteTransaction _ ->
                        querySuffix (
                            collectionQueryPairs submitted
                            @ [ if not submitted.specification && submitted.overlayFrom <> "" && result.state <> "selection-deleted" then
                                    "from", submitted.overlayFrom ])
                    | _ -> ""
                let destination =
                    if submitted.specification then
                        let destinationPage = result.destination |> Option.defaultValue page
                        let workflow, variant, resource = specificationDestination destinationPage result.state
                        specificationHref workflow variant
                            { submitted with resource = resource
                                             overlayFrom = (if result.state = "selection-deleted" then "" else submitted.overlayFrom) }
                        + querySuffix [ "state", result.state ] + collectionContext
                    else
                        let path = result.destination |> Option.map applicationUrl |> Option.defaultValue (string context.Request.Path)
                        workspaceUrl path submitted.workspaceSelection
                        + querySuffix
                            [ yield "state", result.state
                              if submitted.embedded then yield "embedded", "1"
                              yield! returnWorkspacePairs submitted ]
                        + collectionContext
                return! finish destination response next context
            | None -> return! (setStatusCode 404 >=> text "Example action not found.") next context
        }
