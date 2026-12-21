namespace FSharp.ViewEngine.Components

open FSharp.ViewEngine
open type Html

module internal ColorSwatch =
    let render attributes children =
        ComponentContent.noChildren "fveColorSwatch" children
        let label = ComponentElement.required "aria-label" attributes
        let color = ComponentElement.required "swatch" attributes
        input {
            _type "radio"
            _data ("fve-hint", label)
            _style ("background-color:" + color)
            _class "m-1 size-[var(--fve-control-min-height,2rem)] shrink-0 cursor-pointer appearance-none rounded-full border border-black/20 outline-offset-2 checked:outline-2 checked:outline-[var(--fve-text)] focus-visible:ring-2 focus-visible:ring-[var(--fve-brand-ring)] disabled:cursor-not-allowed disabled:opacity-50 disabled:bg-[linear-gradient(135deg,transparent_46%,white_46%_50%,black_50%_54%,transparent_54%)] forced-colors:appearance-auto"
            for attribute in ComponentHtml.safeAttributes ["type"; "swatch"] attributes do attribute
        }

/// <category>color-swatch</category>
[<AutoOpen>]
module ColorSwatchDsl =
    type Html with
        /// A CSS color for the sample. Supply its readable name via aria-label.
        static member _swatch(value:string) = Html._attr("swatch", value)
    /// A native radio option. Group options with a shared name and a fieldset legend.
    let fveColorSwatch = ComponentElementBuilder(ColorSwatch.render)
