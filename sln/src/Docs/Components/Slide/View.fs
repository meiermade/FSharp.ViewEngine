namespace Docs.ComponentPages.Slide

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
    let slideRegistration =
        registration "components-slide" "/components/slide" "Slide" "Slide"

    let defaultSlide =
        fveSlide {
            fveSlideHeader {
                fveSlideTitle { "One frame. Your content." }
                fveSlideSubtitle { "A consistent title, content region and footer for every slide." }
            }
            fveSlideContent {
                div {
                    _class "grid grid-cols-2 gap-[2cqw]"
                    div { h3 { _class "m-0 text-[length:2cqw] font-semibold"; "Structure" }; p { "Compose ordinary F# HTML inside the content region." } }
                    div { h3 { _class "m-0 text-[length:2cqw] font-semibold"; "Consistency" }; p { "Keep spacing and typography in the shared frame." } }
                }
            }
            fveSlideFooter { "Prepared for discussion" }
        }

    let coverSlide =
        fveSlide {
            _variant SlideVariant.Cover
            fveSlideHeader {
                fveSlideTitle { "Make the next decision clear." }
                fveSlideSubtitle { "A cover uses the same canvas, header and footer regions." }
            }
            fveSlideContent {
                p { _class "max-w-[50cqw] text-[length:2.5cqw]"; "Use the space for one idea, not a smaller font." }
            }
        }

    let examples () =
            [ sample "slide-default" "Content slide" [ "defaultSlide" ] defaultSlide
              sample "slide-cover" "Cover" [ "coverSlide" ] coverSlide
              |> note (p { "Split overflowing content across slides before printing." })
              |> note (p { "Presentations number slides automatically. Use "; Html.code { "fveSlideNumber" }; " to style the number." }) ]

    let scriptGuideLink =
        p {
            fveLink {
                _href "/guides/presentations"
                "Build a presentation and print or save it as PDF."
            }
        }


    let private galleryContent : Content =
        { description = "Build a 16:9 slide with a title, body and footer."
          usage = []
          sections = []
          apiCategory = Some "slide" }

    let slidePage =
        let page = gallery slideRegistration galleryContent (examples ())
        { page with lead = page.lead @ [scriptGuideLink] }
