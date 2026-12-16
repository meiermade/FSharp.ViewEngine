namespace Docs.ComponentPages.ColorSwatch

open Docs.Common
open FSharp.ViewEngine
open FSharp.ViewEngine.Components
open type Html
open Docs.Common.SamplesExamples
open Docs.Common.Gallery
open Docs.Common.Registration

module View =
    let colorSwatchRegistration = registration "components-color-swatch" "/components/color-swatch" "Color Swatch" "Color Swatch"

    let accentSwatches =
        fieldset {
            legend { "Accent color" }
            for name, color in ["Ocean", "#0369a1"; "Forest", "#047857"; "Clay", "#c2410c"] do
                fveColorSwatch {
                    _name "accent"
                    _ariaLabel name
                    _swatch color
                    _value name
                    _checked (name.Equals "Ocean")
                }
        }

    let unavailableSwatches =
        fieldset {
            legend { "Finish" }
            fveColorSwatch { _name "finish"; _ariaLabel "Graphite"; _swatch "#374151"; _value "graphite"; _checked true }
            fveColorSwatch { _name "finish"; _ariaLabel "Silver (unavailable)"; _swatch "#d1d5db"; _value "silver"; _disabled true }
        }

    let examples () =
        [ sample "color-swatch-default" "Named choices" ["accentSwatches"] (centered accentSwatches)
          sample "color-swatch-disabled" "Unavailable option" ["unavailableSwatches"] (centered unavailableSwatches) ]

    let private galleryContent : Content =
        { description = "Choose one named color with native radio buttons. Use a shared name and a distinct value for each option."
          usage = []; sections = []; apiCategory = Some "color-swatch" }

    let colorSwatchPage = gallery colorSwatchRegistration galleryContent (examples ())
