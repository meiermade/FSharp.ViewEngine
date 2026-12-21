namespace Docs.ComponentPages.Collection

open FSharp.ViewEngine
open FSharp.ViewEngine.Components
open FSharp.ViewEngine.Components.Templates
open type Html
open Docs.Common
open Docs.Common.SharedExamples
open Docs.Common.SamplesExamples
open Docs.Common.Gallery
open Docs.Common.Registration

module View =
    let collectionRegistration =
        applicationRegistration "components-collection" "/components/collection" "Collection" "Collection"

    let defaultCollection =
        Collection.create
            "Items"
            (ul {
                li { "Project notes" }
                li { "Team guide" }
            })
        |> Collection.render

    let examples () =
        [ sample "collection-default" "Default" [ "defaultCollection" ] (detailsSurface defaultCollection) ]

    let private galleryContent : Content =
        { description = "Compose collection headings, controls, results, empty states, and pagination."
          usage = []
          sections = []
          apiCategory = Some "collection" }

    let collectionPageDocumentation = gallery collectionRegistration galleryContent (examples ())
