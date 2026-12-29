namespace FSharp.ViewEngine.Components

open System
open FSharp.ViewEngine

/// <category>tooltip</category>
[<RequireQualifiedAccess>]
type TooltipSide = Top | Bottom | Start | End

/// <category>tooltip</category>
[<AutoOpen>]
module TooltipAttributes =
    type Html with
        /// Visual hint only. Supply accessible names and descriptions separately.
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
