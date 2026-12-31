module Example.Specification.Web.Demo.Actions.Settings

open System
open Microsoft.AspNetCore.Http
open Example.Specification.Web.Demo
open Example.UI.Views.Model
open Example.UI.Views.ViewData

let organizationError (draft: OrganizationDraft) =
    if String.IsNullOrWhiteSpace draft.name then Some OrganizationError.InvalidName
    elif draft.currency <> "USD" then Some OrganizationError.InvalidCurrency
    else None

let workspaceError (draft: WorkspaceDraft) =
    if String.IsNullOrWhiteSpace draft.name then Some WorkspaceError.InvalidName else None

let submit page (form: IFormCollection) =
    match page with
    | ApplicationPage.EditOrganization ->
        let draft: OrganizationDraft = { name = form["name"].ToString(); currency = form["currency"].ToString() }
        if (organizationError draft).IsNone then Some (Submission.result "validated")
        else Some { Submission.result "invalid" with draft = Some (EditorDraft.Organization draft) }
    | ApplicationPage.EditWorkspace id ->
        let draft: WorkspaceDraft = { workspaceId = id; name = form["name"].ToString() }
        if (workspaceError draft).IsNone then Some (Submission.result "validated")
        else Some { Submission.result "invalid" with draft = Some (EditorDraft.Workspace draft) }
    | _ -> None
