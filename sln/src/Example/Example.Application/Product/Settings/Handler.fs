module Example.Application.Product.Settings.Handler

open Example.UI.Views.Model
open Ledger.Domain

let tryPage = function
    | ["settings"] -> Some ApplicationPage.Settings
    | ["settings"; "general"; "edit"] -> Some ApplicationPage.EditOrganization
    | ["settings"; "workspaces"; id] when tryWorkspace id |> Option.isSome -> Some(ApplicationPage.Workspace id)
    | ["settings"; "workspaces"; id; "edit"] when tryWorkspace id |> Option.isSome -> Some(ApplicationPage.EditWorkspace id)
    | ["settings"; key] when settingsSections |> List.exists (fst >> (=) key) -> Some(ApplicationPage.SettingsSection key)
    | _ -> None
