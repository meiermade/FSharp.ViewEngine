namespace Example.UI.Views

open System
open System.Globalization
open ViewData
open FSharp.ViewEngine

/// Product-owned destinations, display formatting and typed inputs shared by the app and Spec.
module Model =
    let money (value: decimal) =
        value.ToString("C2", CultureInfo.GetCultureInfo "en-US")

    let date (value: DateOnly) =
        value.ToString("MMM d, yyyy", CultureInfo.GetCultureInfo "en-US")

    let workspaceQuery (selected: WorkspaceSelection) =
        $"organization={Uri.EscapeDataString selected.organization.id}&workspace={Uri.EscapeDataString selected.workspace.id}&ledger={Uri.EscapeDataString selected.ledger.id}"

    let workspaceUrl path workspace = path + "?" + workspaceQuery workspace

    let settingsSections =
        [ "general", "General"
          "workspaces", "Workspaces"
          "users", "Users"
          "api-clients", "API clients"
          "billing", "Billing" ]

    [<RequireQualifiedAccess>]
    type ApplicationPage =
        | Home
        | Accounts
        | Account of int
        | CreateAccount
        | EditAccount of int
        | DeleteAccount of int
        | Transactions
        | Transaction of int
        | EditTransaction of int
        | DeleteTransaction of int
        | Settings
        | SettingsSection of string
        | EditOrganization
        | Workspace of string
        | EditWorkspace of string
        | Profile
        | EditProfile
        | ProfileOrganizations

    let applicationUrl =
        function
        | ApplicationPage.Home -> "/examples/application"
        | ApplicationPage.Accounts -> "/examples/application/accounts"
        | ApplicationPage.Account id -> $"/examples/application/accounts/{id}"
        | ApplicationPage.CreateAccount -> "/examples/application/accounts/new"
        | ApplicationPage.EditAccount id -> $"/examples/application/accounts/{id}/edit"
        | ApplicationPage.DeleteAccount id -> $"/examples/application/accounts/{id}/delete"
        | ApplicationPage.Transactions -> "/examples/application/transactions"
        | ApplicationPage.Transaction id -> $"/examples/application/transactions/{id}"
        | ApplicationPage.EditTransaction id -> $"/examples/application/transactions/{id}/edit"
        | ApplicationPage.DeleteTransaction id -> $"/examples/application/transactions/{id}/delete"
        | ApplicationPage.Settings -> "/examples/application/settings"
        | ApplicationPage.SettingsSection key -> "/examples/application/settings/" + key
        | ApplicationPage.EditOrganization -> "/examples/application/settings/general/edit"
        | ApplicationPage.Workspace id -> "/examples/application/settings/workspaces/" + id
        | ApplicationPage.EditWorkspace id -> "/examples/application/settings/workspaces/" + id + "/edit"
        | ApplicationPage.Profile -> "/examples/application/profile"
        | ApplicationPage.EditProfile -> "/examples/application/profile/edit"
        | ApplicationPage.ProfileOrganizations -> "/examples/application/profile/organizations"

    [<RequireQualifiedAccess>]
    type EditorDraft =
        | Account of AccountDraft
        | Transaction of TransactionDraft
        | Profile of ProfileDraft
        | Organization of OrganizationDraft
        | Workspace of WorkspaceDraft
    // Collection choice values use comma-separated keys; an empty list (or legacy "all") is unrestricted.
    let filterValues (value: string) =
        value.Split(',', StringSplitOptions.RemoveEmptyEntries)
        |> Array.toList
        |> List.filter ((<>) "all")
        |> List.distinct

    let filterMatches selected value =
        let values = filterValues selected
        values.IsEmpty || List.contains value values

    type CollectionNotification =
        { id: string; resource: string; state: string; count: int }

    type Query =
        { search: string
          accountType: string
          sort: string
          state: string
          embedded: bool
          catalog: Catalog
          workspaceSelection: WorkspaceSelection
          account: string
          parent: string
          range: string
          comparison: string
          startDate: string
          endDate: string
          status: string
          transactionPage: int
          appMode: bool
          specState: string
          resource: string
          specification: bool
          fixture: bool
          previewId: string
          topBarActions: HtmlElement list
          overlayFrom: string
          editorDraft: EditorDraft option
          returnWorkspace: WorkspaceSelection option
          records: Records
          selection: string list
          notification: CollectionNotification option
          submitAction: string -> string
          home: Home option
          profileValidation: ProfileError option
          organizationValidation: OrganizationError option
          workspaceValidation: WorkspaceError option }

    let defaultQuery (catalog: Catalog) =
        { search = ""
          accountType = "all"
          sort = "name"
          state = ""
          embedded = false
          catalog = catalog
          workspaceSelection = catalog.defaultWorkspace
          account = "all"
          parent = ""
          range = "90"
          comparison = "expected"
          startDate = ""
          endDate = ""
          status = "all"
          transactionPage = 1
          appMode = false
          specState = ""
          resource = ""
          specification = false
          fixture = false
          previewId = ""
          topBarActions = []
          overlayFrom = ""
          editorDraft = None
          returnWorkspace = None
          records = { accounts = []; transactions = []; unchanged = true }
          selection = []
          notification = None
          submitAction = fun _ -> ""
          home = None
          profileValidation = None
          organizationValidation = None
          workspaceValidation = None }

    let homeData (query: Query) =
        query.home |> Option.defaultWith (fun () -> invalidArg "query" "The host must supply the Home read model.")

    let profileRequest (query: Query) : ProfileDraft =
        match query.editorDraft with
        | Some(EditorDraft.Profile draft) -> draft
        | _ ->
            { name = "Andrew Meier"
              email = if query.state = "invalid" then "not-an-email" else "andrew@meiermade.com"
              timeZone = "America/Chicago"
              dailySummaryTime = "09:00" }

    let organizationRequest (query: Query) : OrganizationDraft =
        match query.editorDraft with
        | Some(EditorDraft.Organization draft) -> draft
        | _ ->
            { name = (if query.state = "invalid" then "" else query.workspaceSelection.organization.name)
              currency = "USD" }

    let workspaceRequest (query: Query) id : WorkspaceDraft =
        match query.editorDraft with
        | Some(EditorDraft.Workspace draft) -> draft
        | _ ->
            let workspace = findWorkspace query.catalog id
            { workspaceId = workspace.id; name = if query.state = "invalid" then "" else workspace.name }

    let backgroundPage (query: Query) =
        function
        | ApplicationPage.EditProfile -> ApplicationPage.Profile
        | ApplicationPage.EditOrganization -> ApplicationPage.SettingsSection "general"
        | ApplicationPage.EditWorkspace id -> ApplicationPage.Workspace id
        | ApplicationPage.CreateAccount when query.overlayFrom <> "accounts" ->
            query.records.accounts |> List.tryFind (fun row -> string row.id = query.parent)
            |> Option.map (fun row -> ApplicationPage.Account row.id) |> Option.defaultValue ApplicationPage.Accounts
        | ApplicationPage.CreateAccount -> ApplicationPage.Accounts
        | ApplicationPage.EditAccount _
        | ApplicationPage.DeleteAccount _ when query.overlayFrom = "accounts" -> ApplicationPage.Accounts
        | ApplicationPage.EditAccount id
        | ApplicationPage.DeleteAccount id -> ApplicationPage.Account id
        | ApplicationPage.DeleteTransaction _ when query.overlayFrom = "transactions" -> ApplicationPage.Transactions
        | ApplicationPage.EditTransaction id
        | ApplicationPage.DeleteTransaction id -> ApplicationPage.Transaction id
        | page -> page

    let elementId (query: Query) id =
        if query.previewId = "" then
            id
        else
            query.previewId + "-" + id

    let querySuffix pairs =
        pairs
        |> List.map (fun (key, value: string) -> "&" + key + "=" + Uri.EscapeDataString value)
        |> String.concat ""

    let specificationDestination page outcome =
        match page with
        | ApplicationPage.Home -> "home", "default", ""
        | ApplicationPage.Accounts ->
            "accounts/view-accounts",
            (if List.contains outcome ["selected"; "selection-invalid"] then outcome else "default"),
            ""
        | ApplicationPage.Account id -> "accounts/view-account", "default", string id
        | ApplicationPage.EditAccount id ->
            "accounts/update-account",
            (if List.contains outcome [ "invalid"; "duplicate-name"; "invalid-parent" ] then
                 outcome
             else
                 "default"),
            string id
        | ApplicationPage.DeleteAccount id ->
            "accounts/delete-account",
            (if outcome = "delete-blocked" then "blocked" else "default"),
            string id
        | ApplicationPage.CreateAccount ->
            "accounts/create-account",
            (if List.contains outcome [ "invalid"; "duplicate-name"; "invalid-parent" ] then
                 outcome
             else
                 "default"),
            ""
        | ApplicationPage.Transactions ->
            "transactions/view-transactions",
            (if List.contains outcome [ "selected"; "selection-invalid" ] then
                 outcome
             else
                 "default"),
            ""
        | ApplicationPage.Transaction id
        | ApplicationPage.EditTransaction id -> "transactions/view-transaction", "default", string id
        | ApplicationPage.DeleteTransaction id ->
            "transactions/delete-transaction", "default", string id
        | ApplicationPage.Settings -> "settings", "general", ""
        | ApplicationPage.SettingsSection key -> "settings", key, ""
        | ApplicationPage.EditOrganization ->
            "settings",
            (if List.contains outcome [ "invalid" ] then
                 outcome
             else
                 "edit"),
            ""
        | ApplicationPage.Workspace id -> "settings", "workspace", id
        | ApplicationPage.EditWorkspace id ->
            "settings",
            (if outcome = "invalid" then
                 "workspace-invalid"
             else
                 "workspace-edit"),
            id
        | ApplicationPage.Profile -> "profile", "default", ""
        | ApplicationPage.EditProfile ->
            "profile",
            (if List.contains outcome [ "invalid" ] then
                 outcome
             else
                 "edit"),
            ""
        | ApplicationPage.ProfileOrganizations -> "profile", "organizations", ""

    let returnWorkspacePairs (query: Query) =
        match query.returnWorkspace with
        | Some selected ->
            [ "returnOrganization", selected.organization.id
              "returnWorkspace", selected.workspace.id
              "returnLedger", selected.ledger.id ]
        | None -> []

    let ledgerReturnQuery (query: Query) =
        { query with
            workspaceSelection = Option.defaultValue query.workspaceSelection query.returnWorkspace
            returnWorkspace = None }

    let organizationQuery (query: Query) organizationId =
        { query with
            workspaceSelection = workspaceFromStrings query.catalog organizationId query.workspaceSelection.workspace.id query.workspaceSelection.ledger.id
            returnWorkspace = Some(Option.defaultValue query.workspaceSelection query.returnWorkspace) }

    let specificationHref workflow state (query: Query) =
        let pairs =
            [ yield "specState", state
              if query.resource <> "" then
                  yield "resource", query.resource
              if query.overlayFrom <> "" then
                  yield "from", query.overlayFrom
              if query.appMode then
                  yield "appMode", "1"
              if query.fixture then
                  yield "fveFixture", "product"
              yield! returnWorkspacePairs query ]

        workspaceUrl ("/examples/specification" + (if workflow = "" then "" else "/" + workflow)) query.workspaceSelection
        + querySuffix pairs

    let applicationHref (query: Query) page =
        if query.specification then
            let workflow, state, resource = specificationDestination page ""
            specificationHref workflow state { query with resource = resource }
        else
            workspaceUrl (applicationUrl page) query.workspaceSelection
            + querySuffix (returnWorkspacePairs query)
            + (if query.embedded then "&embedded=1" else "")

    // GET form fields carry the query string for both native submits and Datastar.
    let getFormPath query page = (applicationHref query page).Split('?')[0]

    /// Public collection/detail context, not submitted editor values or selected record keys.
    let collectionQueryPairs (query: Query) =
        [ if query.search <> "" then "search", query.search
          if query.accountType <> "all" then "accountType", query.accountType
          if query.status <> "all" then "status", query.status
          if query.account <> "all" then "account", query.account
          if query.sort <> "name" then "sort", query.sort
          if query.range <> "90" || query.startDate <> "" || query.endDate <> "" then "range", query.range
          if query.comparison <> "expected" then "comparison", query.comparison
          if query.startDate <> "" then "startDate", query.startDate
          if query.endDate <> "" then "endDate", query.endDate
          if query.transactionPage <> 1 then "transactionPage", string query.transactionPage
          if query.parent <> "" then "parent", query.parent ]

    let collectionHref (query: Query) page =
        applicationHref query page
        + querySuffix (
            collectionQueryPairs query
            @ [ if not query.specification && query.overlayFrom <> "" then
                    "from", query.overlayFrom ]
        )
