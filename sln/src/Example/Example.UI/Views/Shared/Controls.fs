namespace Example.UI.Views

open System
open FSharp.ViewEngine
open Example.Components
open Example.UI.Views
open type Html
open type Svg
open type Datastar
open Model
open ViewData

module internal Controls =
    let selectOptions (options: (string * string) list) selected =
        fveSelectContent {
            if not (options |> List.exists (fst >> (=) selected)) then
                fveSelectItem { _value selected; _label "Unavailable value" }
            for value, label in options do
                fveSelectItem { _value value; _label label }
        }

    let accountOptions (accounts: Account list) selected =
        let byParent = accounts |> List.groupBy _.parentId |> Map.ofList
        let rec items parent : HtmlElement list =
            [ for account in Map.tryFind parent byParent |> Option.defaultValue [] |> List.sortBy _.name do
                  let children = items (Some account.id)
                  if children.IsEmpty then
                      fveSelectItem { _value (string account.id); _label account.name }
                  else
                      fveSelectParentItem {
                          _value (string account.id)
                          _label account.name
                          _expanded (isRoot account)
                          yield! children
                      } ]
        fveSelectContent {
            if not (accounts |> List.exists (fun row -> string row.id = selected)) then
                fveSelectItem { _value selected; _label "Unavailable value"; _disabled true }
            yield! items None
        }

    let title (query: Query) =
        function
        | ApplicationPage.Home -> "Home"
        | ApplicationPage.Accounts -> "Accounts"
        | ApplicationPage.CreateAccount -> "Create account"
        | ApplicationPage.Account id -> (findAccount query.records id).name
        | ApplicationPage.EditAccount id -> "Edit " + (findAccount query.records id).name
        | ApplicationPage.DeleteAccount id -> "Delete " + (findAccount query.records id).name
        | ApplicationPage.Transactions -> "Transactions"
        | ApplicationPage.Transaction id -> (findTransaction query.records id).description
        | ApplicationPage.EditTransaction _ -> "Edit transaction"
        | ApplicationPage.DeleteTransaction id -> "Delete " + (findTransaction query.records id).description
        | ApplicationPage.Settings -> "General"
        | ApplicationPage.SettingsSection key -> settingsSections |> List.find (fst >> (=) key) |> snd
        | ApplicationPage.EditOrganization -> "Edit organization"
        | ApplicationPage.Environment id -> (findEnvironment query.catalog id).name
        | ApplicationPage.EditEnvironment _ -> "Edit environment"
        | ApplicationPage.Profile -> "Details"
        | ApplicationPage.EditProfile -> "Edit profile"
        | ApplicationPage.ProfileOrganizations -> "Organizations"

    let pageTitle page query = title query (backgroundPage query page)

    let hidden name value =
        input {
            _type "hidden"
            _name name
            _value value
        }

    let contextFields (query: Query) =
        div {
            _class "contents"
            hidden "organization" query.workspace.organization.id
            hidden "environment" query.workspace.environment.id
            hidden "ledger" query.workspace.ledger.id

            for name, value in returnWorkspacePairs query do
                hidden name value

            if query.overlayFrom <> "" then
                hidden "from" query.overlayFrom

            if query.embedded then
                hidden "embedded" "1"

            if query.specification then
                hidden "specState" query.specState

                if query.resource <> "" then
                    hidden "resource" query.resource

            if query.fixture then
                hidden "fveFixture" "product"

            if query.appMode then
                hidden "appMode" "1"
        }

    let editorContextFields query =
        fragment {
            contextFields query

            for name, value in collectionQueryPairs query do
                hidden (if name = "accountType" then "filterAccountType" else name) value
        }

    let formSubmit (color:Color) (attributes: HtmlAttribute list) (label: string) =
        fveButton {
            _type "submit"
            _color color
            _variant ButtonVariant.Solid
            yield! attributes
            label
        }

    let submit label = formSubmit Color.Primary [] label

    let notice query id title (message: string) (color: Color) =
        fveNotice {
            _id (elementId query id)
            _label title
            _announcement (if color = Color.Error then LiveAnnouncement.Assertive else LiveAnnouncement.Polite)
            p { message }
            _color color
        }

    let statusBadge (status: TransactionStatus) =
        fveBadge {
            _color (
                if status = TransactionStatus.Verified then
                    Color.Success
                else
                    Color.Warning
            )

            if status = TransactionStatus.Verified then
                "Verified"
            else
                "Unverified"
        }

    let rowActionAttributes =
        [ _variant ButtonVariant.Ghost; _size Size.Small; _padding Padding.Uniform
          _class "aria-expanded:bg-[var(--fve-surface-active)]" ]

    let selectedKeys (query: Query) kind =
        if not query.selection.IsEmpty then query.selection
        elif query.state <> "selected" then []
        elif kind = "accounts" then [ "101"; "102" ]
        else [ "201"; "203" ]

    let collectionSort query page ascending descending (label: string) (alignment: string) =
        let next = if query.sort = ascending then descending else ascending
        let href = collectionHref { query with sort = next; state = "" } page

        fveTableHead {
            _class alignment

            if query.sort = ascending then
                _ariaSort "ascending"
            elif query.sort = descending then
                _ariaSort "descending"

            fveLink {
                _href href
                _variant LinkVariant.Plain
                _class "fve-table-sort-control"
                label

                span {
                    _ariaHidden true

                    if query.sort = ascending then "↑"
                    elif query.sort = descending then "↓"
                    else "↕"
                }
            }
        }
