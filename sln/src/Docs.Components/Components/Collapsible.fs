namespace FSharp.ViewEngine.Components

open FSharp.ViewEngine
open type Html
open type Datastar

module internal Collapsible =
    let part kind tag attributes children =
        ComponentPart("Collapsible", kind, ComponentElement.render tag [] attributes children) :> HtmlElement

    let render attributes children =
        let parts, body = ComponentParts.split "Collapsible" children
        if parts.Count <> 2 || not body.IsEmpty then
            invalidArg "children" "Provide one fveCollapsibleTrigger and one fveCollapsibleContent."
        let controlled = ComponentElement.attribute "data-attr:open" attributes |> Option.isSome
        ComponentElement.render "details"
            [ _class "[&:not([open])>div]:hidden"
              if ComponentElement.value "expanded" attributes = Some "true" then _open true
              if not controlled then _dataPreserveAttr "open" ]
            (ComponentHtml.safeAttributes ["expanded"] attributes)
            [ parts["trigger"]; parts["content"] ]

/// <category>collapsible</category>
[<AutoOpen>]
module CollapsibleDsl =
    /// A native disclosure. Set _expanded for initial state or bind open for controlled state.
    let fveCollapsible = ComponentElementBuilder(Collapsible.render)
    /// The native summary is the control. Supply its label, not another button.
    let fveCollapsibleTrigger = ComponentElementBuilder(Collapsible.part "trigger" "summary")
    /// Supply an ID to update the body independently from the server.
    let fveCollapsibleContent = ComponentElementBuilder(Collapsible.part "content" "div")
