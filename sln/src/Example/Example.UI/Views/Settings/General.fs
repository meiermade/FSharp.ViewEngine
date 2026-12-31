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

module internal SettingsGeneral =
    let render (query: Query) =
        let table title headings rows =
            RecordTable.render title [ _mobileLayout MobileLayout.Records ] headings rows []

        fveSectionStack {
            _class "w-full"

            Layout.sectionWithEdit
                "Details"
                (applicationHref query ApplicationPage.EditOrganization)
                (fveDescriptionList {
                    fveDescriptionListItem {
                        _label "Name"
                        query.workspaceSelection.organization.name
                    }

                    fveDescriptionListItem {
                        _label "Reporting currency"
                        "US dollar (USD)"
                    }

                    fveDescriptionListItem {
                        _label "Your role"
                        query.workspaceSelection.organization.role
                    }

                    _columns DescriptionListColumns.Three
                })
        }
