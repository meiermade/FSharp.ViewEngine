namespace Docs.ComponentPages.Presentation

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
open Docs.ComponentPages.Slide.View
open Docs.Common.SamplesExamples
open Docs.Common.Gallery

open Docs.Common.Registration

module View =
    let presentationRegistration =
        registration "components-presentation" "/components/presentation" "Presentation" "Presentation"

    let presentationExample =
        fvePresentation {
            _label "A two-slide presentation"
            coverSlide
            defaultSlide
        }

    let examples () =
            [ sample "presentation-default" "Separated slides and presentation mode" [ "defaultSlide"; "coverSlide"; "presentationExample" ] presentationExample
              |> note (p { "Use the arrow keys to change slides in expanded view and Escape to exit." })
              |> note (p { "Print or save as PDF for one 16:9 page per slide." }) ]


    let private galleryContent : Content =
        { description = "Present a sequence of numbered slides."
          usage = []
          sections = []
          apiCategory = Some "presentation" }

    let presentationPage =
        let page = gallery presentationRegistration galleryContent (examples ())
        { page with lead = page.lead @ [scriptGuideLink] }
