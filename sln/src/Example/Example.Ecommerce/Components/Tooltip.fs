namespace Example.Ecommerce.Components

open System
open FSharp.ViewEngine
open type Html

/// <category>tooltip</category>
[<RequireQualifiedAccess>]
type TooltipSide = Top | Bottom | Start | End

/// <category>tooltip</category>
[<AutoOpen>]
module TooltipAttributes =
    type Html with
        /// Show supplementary text on hover or keyboard focus. Import Assets/tooltip.js once.
        static member _tooltip(value:string) =
            if String.IsNullOrWhiteSpace value then invalidArg "value" "Tooltip text is required."
            Html._data("fve-tooltip", value)

        /// Preferred placement before viewport collision handling.
        static member _tooltipSide(value:TooltipSide) =
            Html._data("fve-tooltip-side", match value with TooltipSide.Top -> "top" | TooltipSide.Bottom -> "bottom" | TooltipSide.Start -> "start" | TooltipSide.End -> "end")

        /// Initial pointer hover delay in milliseconds. Keyboard focus is immediate.
        static member _tooltipDelay(value:int) =
            if value < 0 || value > 2000 then invalidArg "value" "Tooltip delay must be between zero and 2000 milliseconds."
            Html._data("fve-tooltip-delay", string value)

module internal Tooltip =
    // Keep the description available before enhancement, even when a control is rendered twice.
    let control attributes build =
        match ComponentElement.value "data-fve-tooltip" attributes with
        | None -> build attributes
        | Some description ->
            let rest = ComponentHtml.safeAttributes ["title"; "aria-describedby"] attributes
            let existing = ComponentElement.value "aria-describedby" attributes |> Option.toList
            { new HtmlElement() with
                override _.Render writer =
                    let id =
                        match ComponentElement.value "id" attributes with
                        | Some key -> "fve-tooltip-" + ComponentHtml.signalToken key
                        | None -> "fve-tooltip-" + Guid.NewGuid().ToString("N")
                    let references = String.concat " " (existing @ [id])
                    let trigger: HtmlElement = build (_ariaDescribedby references :: rest)
                    let host = span {
                        _class "contents"
                        _data ("fve-tooltip-control", "")
                        trigger
                        span { _id id; _role "tooltip"; _attr ("popover", "manual"); description }
                    }
                    host.Render writer }
