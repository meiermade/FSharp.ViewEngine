namespace Docs.ComponentPages.DescriptionList

open System
open Docs.Common
open Giraffe
open Microsoft.Extensions.DependencyInjection
open StarFederation.Datastar
open StarFederation.Datastar.DependencyInjection
open FSharp.ViewEngine
open FSharp.ViewEngine.Components
open FSharp.ViewEngine.Components.Templates
open type Html
open type Svg
open type Datastar
open Docs.Common.SamplesExamples
open Docs.Common.Gallery

open Docs.Common.Registration

module View =
    let descriptionListRegistration =
        registration "components-description-list" "/components/description-list" "Description list" "Description list"

    let defaultDescriptionList =
        fveDescriptionList {
            fveDescriptionListItem {
                _label "Name"
                "Project notes"
            }

            fveDescriptionListItem {
                _label "Format"
                "Document"
            }
        }

    let itemDetails =
        fveDescriptionList {
            _columns DescriptionListColumns.Three

            fveDescriptionListItem {
                _label "Name"
                "Project notes"
            }

            fveDescriptionListItem {
                _label "Format"
                "Document"
            }

            fveDescriptionListItem {
                _label "Folder"
                "Shared files"
            }

            fveDescriptionListItem {
                _label "Owner"

                a {
                    _href "/examples/application/profile"

                    _class
                        "font-medium text-[var(--fve-brand-text)] hover:underline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-[var(--fve-brand-ring)]"

                    "Andrew Meier"
                }
            }

            fveDescriptionListItem {
                _label "Status"

                fveBadge {
                    _color Color.Success
                    "Active"
                }
            }

            fveDescriptionListItem {
                _label "Size"
                "2.4 MB"
            }
        }

    let itemOverview =
        fveDescriptionList {
            _columns DescriptionListColumns.Four

            fveDescriptionListItem {
                _label "Status"

                fveBadge {
                    _color Color.Success
                    "Active"
                }
            }

            fveDescriptionListItem {
                _label "Review"

                fveBadge {
                    _color Color.Success
                    "Up to date"
                }
            }

            fveDescriptionListItem {
                _label "Reference"
                "1040"
            }

            fveDescriptionListItem {
                _label "Format"
                "Document"
            }

            fveDescriptionListItem {
                _label "Name"
                "Project notes"
            }

            fveDescriptionListItem {
                _label "Folder"
                "Shared files"
            }

            fveDescriptionListItem {
                _label "Updated"
                "August 31, 2026"
            }

            fveDescriptionListItem {
                _label "Size"
                "2.4 MB"
            }
        }

    let itemDetailsWithDescriptions =
        fveDescriptionList {
            _columns DescriptionListColumns.Two

            fveDescriptionListItem {
                _label "Files"
                "24"
                fveDescriptionListDescription { "Includes files added today." }
            }

            fveDescriptionListItem {
                _label "Reference"
                "project-notes-2026-08-31-team-review-1040"
                fveDescriptionListDescription { "Shared during the August project review." }
            }
        }

    let maskedDetails =
        fveDescriptionList {
            fveDescriptionListItem { _label "Bank"; "Example bank" }
            fveDescriptionListItem {
                _label "Routing number"
                _masked true
                _value "001234567"
                fveDescriptionListDescription { "Illustrative payment details." }
            }
        }

    let examples () =
            [ sample
                  "description-list-default"
                  "Default"
                  [ "defaultDescriptionList" ]
                  (detailsSurface defaultDescriptionList)
              sample "description-list" "Multiple columns" [ "itemDetails" ] (detailsSurface itemDetails)
              |> note (p { "Use "; Html.code { "_columns" }; " to show two, three or four columns when space allows." })
              sample
                  "description-list-supporting-text"
                  "With supporting text"
                  [ "itemDetailsWithDescriptions" ]
                  (detailsSurface itemDetailsWithDescriptions)
              sample "description-list-masked" "Masked values" [ "maskedDetails" ] (detailsSurface maskedDetails)
              |> note (p { "With "; Html.code { "_masked true" }; ", Copy still copies the full value. Only send values the viewer may access." }) ]


    let private galleryContent : Content =
        { description = "Display record details as label and value pairs."
          usage = [ p { "Use "; Html.code { "fveDescriptionListItem" }; " for each label and value." } ]
          sections = []
          apiCategory = Some "description-list" }

    let descriptionListPage =
        gallery descriptionListRegistration galleryContent (examples ())

    let descriptionListFixturePage =
        gallery descriptionListRegistration galleryContent
            (examples () @
                [ sample "description-list-four-columns" "Four columns" [ "itemOverview" ] (detailsSurface itemOverview) ])
