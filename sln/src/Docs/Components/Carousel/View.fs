namespace Docs.ComponentPages.Carousel

open Docs.Common
open FSharp.ViewEngine
open FSharp.ViewEngine.Components
open type Html
open Docs.Common.SamplesExamples
open Docs.Common.Gallery
open Docs.Common.Registration

module View =
    let carouselRegistration = registration "components-carousel" "/components/carousel" "Carousel" "Carousel"

    let textCarousel =
        fveCarousel {
            _ariaLabel "Steps"
            for title in ["1. Choose a plan"; "2. Invite your team"; "3. Create a project"] do
                div { _class "grid h-36 place-items-center rounded-lg bg-[var(--fve-surface-subtle)] text-lg font-semibold"; title }
        }

    let thumbnailCarousel =
        let images = ["Amber", "/images/page-examples/amber.png"; "Blue", "/images/page-examples/blue.png"; "Coral", "/images/page-examples/coral.png"]
        fveCarousel {
            _ariaLabel "Color studies"
            for label, src in images do
                _thumbnail src
                img { _class "h-60 w-full rounded-lg object-cover"; _src src; _alt label }
        }

    let examples () =
        [ sample "carousel-default" "Content slides" ["textCarousel"] (centered textCarousel)
          sample "carousel-thumbnails" "Thumbnails" ["thumbnailCarousel"] (centered thumbnailCarousel) ]

    let private galleryContent : Content =
        { description = "Browse slides by swiping, using the arrow keys or selecting a preview."
          usage = []; sections = []; apiCategory = Some "carousel" }

    let carouselPage = gallery carouselRegistration galleryContent (examples ())
