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

module internal SettingsWorkspaces =
    let render (query: Query) =
        let table title headings rows =
            RecordTable.render title [ _mobileLayout MobileLayout.Records ] headings rows []

        fveSectionStack {
            _class "w-full"

            table
                "Organization workspaces"
                [ fveTableHead { "Name" }; fveTableHead { "Type" }; fveTableHead { "Status" } ]
                [ for workspace in query.catalog.workspaces do
                      fveTableRow {
                          fveTableHead {
                              _scope "row"
                              _mobile Mobile.Primary

                              Layout.inlineLink
                                  (applicationHref query (ApplicationPage.Workspace workspace.id))
                                  workspace.name
                          }

                          fveTableCell {
                              _label "Type"
                              if workspace.sandbox then "Sandbox" else "Production"
                          }

                          fveTableCell {
                              _label "Status"

                              fveBadge {
                                  _color Color.Success
                                  "Ready"
                              }
                          }
                      } ]
        }
