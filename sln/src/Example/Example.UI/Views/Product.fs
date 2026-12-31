namespace Example.UI.Views

open System
open FSharp.ViewEngine
open Example.Components
open type Html
open type Svg
open type Datastar
open Model
open ViewData

/// Financial application pages shared with the Specification.
open Example.UI.Views

module Product =
    let navigation =
        [ "/examples/application", "Home"
          "/examples/application/accounts", "Accounts"
          "/examples/application/transactions", "Transactions"
          "/examples/application/settings", "Settings"
          "/examples/application/profile", "Details"
          "/examples/application/profile/organizations", "Organizations"
          yield!
              settingsSections
              |> List.map (fun (key, label) -> "/examples/application/settings/" + key, label) ]

    let title = Controls.title
    let pageTitle = Controls.pageTitle

    let private settings query =
        function
        | "workspaces" -> SettingsWorkspaces.render query
        | "users" -> SettingsUsers.render query
        | "api-clients" -> SettingsApiClients.render query
        | "billing" -> SettingsBilling.render query
        | _ -> SettingsGeneral.render query

    let private editLink query page label =
        fveLink {
            _href (collectionHref { query with overlayFrom = "" } page)
            _ariaLabel label
            _variant LinkVariant.Outline
            Layout.icon IconName.PencilSquare
            "Edit"
        }

    let private deleteLink query page =
        fveLink {
            _href (collectionHref { query with overlayFrom = "" } page)
            _variant LinkVariant.Outline
            _color Color.Error
            "Delete"
        }

    let render (docsUrl: string) page (query: Query) =
        let url = applicationHref query
        let background = backgroundPage query page

        let content =
            match background with
            | ApplicationPage.Home -> Home.home query
            | ApplicationPage.Accounts -> ViewAccounts.accountsPage query
            | ApplicationPage.Account id -> ViewAccount.accountDetail query id
            | ApplicationPage.Transactions -> ViewTransactions.transactionsPage query
            | ApplicationPage.Transaction id -> ViewTransaction.transactionDetail query id
            | ApplicationPage.Settings -> SettingsGeneral.render query
            | ApplicationPage.SettingsSection key -> settings query key
            | ApplicationPage.Workspace id ->
                fveSectionStack {
                    ViewWorkspace.workspaceDetail query id
                    Layout.section "Ledgers" (SettingsLedgers.render { query with workspaceSelection = { query.workspaceSelection with workspace = findWorkspace query.catalog id } })
                }
            | ApplicationPage.Profile -> ViewProfile.profile query
            | ApplicationPage.ProfileOrganizations -> ProfileOrganizations.profileOrganizations query
            | _ -> text ""

        let actions =
            match background with
            | ApplicationPage.Accounts ->
                div {
                    _class "flex max-w-full flex-wrap items-center justify-end gap-2"
                    Collection.restoreAction query background
                    Layout.primaryLink
                        (collectionHref { query with overlayFrom = "accounts" } ApplicationPage.CreateAccount)
                        "Create account"
                }
            | ApplicationPage.Transactions -> Collection.restoreAction query background
            | ApplicationPage.Account id when findAccount query.records id |> isRoot ->
                Layout.primaryLink
                    (collectionHref { query with parent = string id; overlayFrom = "" } ApplicationPage.CreateAccount)
                    "Create child"
            | ApplicationPage.Account id ->
                fragment {
                    editLink { query with account = string id } (ApplicationPage.EditAccount id) "Edit account"
                    deleteLink query (ApplicationPage.DeleteAccount id)
                }
            | ApplicationPage.Transaction id ->
                fragment {
                    if not query.specification then
                        editLink query (ApplicationPage.EditTransaction id) "Edit transaction"
                    deleteLink query (ApplicationPage.DeleteTransaction id)
                }
            | ApplicationPage.Profile ->
                fragment {
                    fveLink {
                        _href (url ApplicationPage.EditProfile)
                        _variant LinkVariant.Outline
                        _color Color.Neutral
                        Layout.icon IconName.PencilSquare
                        "Edit"
                    }
                    fveButton {
                        _type "button"
                        _variant ButtonVariant.Outline
                        _disabled true
                        let reason = "Sign out is unavailable in this demo"
                        _aria ("description", reason)
                        _tooltip reason
                        Layout.icon IconName.ArrowRightStartOnRectangle
                        "Sign out"
                    }
                }
            | ApplicationPage.SettingsSection "api-clients" ->
                fveLink {
                    _variant LinkVariant.Outline
                    _color Color.Neutral
                    _href docsUrl
                    _target "_blank"
                    _rel "noopener"
                    _aria ("description", "Opens in a new tab")
                    _tooltip "Opens in a new tab"
                    "API Docs"

                    Layout.icon IconName.ArrowTopRightOnSquare
                }
            | _ -> text ""

        let overlay =
            match page with
            | ApplicationPage.CreateAccount -> CreateAccount.render query
            | ApplicationPage.EditAccount id -> UpdateAccount.render query id
            | ApplicationPage.EditProfile -> EditProfile.render query
            | ApplicationPage.EditOrganization -> EditOrganization.render query
            | ApplicationPage.EditWorkspace id -> EditWorkspace.render query id
            | ApplicationPage.EditTransaction id -> EditTransaction.render query id
            | ApplicationPage.DeleteAccount id -> DeleteAccount.render query id
            | ApplicationPage.DeleteTransaction id -> DeleteTransaction.render query id
            | _ -> text ""

        let application =
            Layout.applicationShell
                background
                (url background)
                query
                (title query background)
                actions
                content

        fragment {
            application

            if query.previewId = "" then
                div {
                    _class (
                        (Layout.theme
                         |> ComponentsTheme.withDensity Density.Compact
                         |> ComponentsTheme.withControlSize Size.Medium
                         |> ComponentsTheme.className)
                        + " contents"
                    )

                    overlay
                    Collection.notifications query
                }
        }
