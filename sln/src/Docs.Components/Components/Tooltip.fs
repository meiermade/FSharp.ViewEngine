namespace FSharp.ViewEngine.Components

open System
open FSharp.ViewEngine
open type Html
open type Datastar

/// <category>tooltip</category>
[<RequireQualifiedAccess>]
type TooltipSide =
    | Top
    | Bottom
    | Start
    | End

/// <category>tooltip</category>
[<AutoOpen>]
module TooltipAttributes =
    type Html with
        static member _side(value:TooltipSide) = Html._attr("side", match value with TooltipSide.Top -> "top" | TooltipSide.Bottom -> "bottom" | TooltipSide.Start -> "start" | TooltipSide.End -> "end")
        /// Add a supplementary description to a button or toggle group item.
        static member _tooltip(value:string) = Html._attr("tooltip", value)
        static member _delay(value:int) = Html._attr("delay", string value)

/// <summary>
/// Supplementary, non-interactive description shown on pointer hover and keyboard focus.
/// </summary>
/// <remarks>
/// Apply the tooltip's ID plus "-content" to the focusable child's aria-describedby.
/// Append existing description IDs and retain the control's accessible name.
/// Tooltip content must not contain interactive controls or information unavailable elsewhere.
/// </remarks>
/// <category>tooltip</category>
module internal Tooltip =
    let internal render attributes children =
        let id = ComponentElement.required "id" attributes
        if Seq.exists Char.IsWhiteSpace id then invalidArg "id" "Tooltip IDs cannot contain whitespace."
        let description = ComponentElement.required "description" attributes
        if List.isEmpty children then invalidArg (nameof children) "A tooltip requires a focusable child."
        let delay =
            match ComponentElement.value "delay" attributes with
            | None -> 400
            | Some value -> match Int32.TryParse value with true, delay when delay >= 0 && delay <= 2000 -> delay | _ -> invalidArg "delay" "Tooltip delay must be between zero and 2000 milliseconds."
        let contentId = id + "-content"
        let anchor = "--fve-internal-tooltip-" + ComponentHtml.signalToken id
        let position =
            match ComponentElement.choice "side" "top" ["top"; "bottom"; "start"; "end"] attributes with
            | "start" -> "left"
            | "end" -> "right"
            | side -> side
        ComponentElement.render "fve-tooltip"
            [_id id; _class "inline-flex"; _style $"anchor-name:{anchor}"; _attr("delay", string delay)]
            (ComponentHtml.safeAttributes ["description"; "side"; "delay"] attributes)
            (children @ [span {
                _id contentId
                _role "tooltip"
                _attr ("popover", "manual")
                _style $"position-anchor:{anchor};position-area:{position};position-try-fallbacks:flip-block,flip-inline"
                description
            }])

    let control attributes build =
        match ComponentElement.value "tooltip" attributes with
        | None -> build attributes
        | Some description ->
            let existing = ComponentElement.value "aria-describedby" attributes |> Option.toList
            let rest = ComponentHtml.safeAttributes ["tooltip"; "title"; "aria-describedby"] attributes
            // A single HtmlElement may be rendered more than once in the same document.
            { new HtmlElement() with
                override _.Render writer =
                    let id = "fve-tooltip-" + Guid.NewGuid().ToString("N")
                    let references = String.concat " " (existing @ [id + "-content"])
                    let trigger = build (_ariaDescribedby references :: rest)
                    let host = render [_id id; _description description; _data ("fve-tooltip-control", "")] [trigger]
                    host.Render writer }

/// <category>tooltip</category>
[<AutoOpen>]
module TooltipDsl =
    let fveTooltip = ComponentElementBuilder(Tooltip.render)
