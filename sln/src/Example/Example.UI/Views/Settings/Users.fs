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

module internal SettingsUsers =
    let render (query: Query) =
        let table title headings rows =
            RecordTable.render title [ _mobileLayout MobileLayout.Records ] headings rows []

        fveSectionStack {
            _class "w-full"

            table
                "Organization users"
                [ fveTableHead { "Name" }; fveTableHead { "Email" }; fveTableHead { "Role" } ]
                [ fveTableRow {
                      fveTableHead {
                          _scope "row"
                          _mobile Mobile.Primary
                          Layout.inlineLink (applicationHref query ApplicationPage.Profile) "Andrew Meier"
                      }

                      fveTableCell {
                          _label "Email"
                          "andrew@meiermade.com"
                      }

                      fveTableCell {
                          _label "Role"
                          query.workspaceSelection.organization.role
                      }
                  } ]
        }
