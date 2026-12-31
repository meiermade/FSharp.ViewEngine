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
open Controls

module internal ViewWorkspace =
    let workspaceDetail (query:Query) id =
        let workspace = findWorkspace query.catalog id

        Layout.sectionWithEdit "Details" (applicationHref query (ApplicationPage.EditWorkspace id)) (fveDescriptionList {
            fveDescriptionListItem {
                _label "Name"
                workspace.name
            }

            fveDescriptionListItem {
                _label "Type"
                if workspace.sandbox then "Sandbox" else "Production"
            }

            fveDescriptionListItem {
                _label "Status"

                fveBadge {
                    _color Color.Success
                    "Ready"
                }
            }

            _columns DescriptionListColumns.Three
        })
