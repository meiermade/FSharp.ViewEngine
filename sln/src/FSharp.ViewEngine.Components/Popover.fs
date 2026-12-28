namespace FSharp.ViewEngine.Components

open System
open FSharp.ViewEngine
open type Html
open type Datastar

/// <category>popover</category>
[<RequireQualifiedAccess>]
type PopoverSide =
    | Top
    | Bottom
    | Start
    | End

/// <category>popover</category>
[<RequireQualifiedAccess>]
type PopoverAlignment =
    | Start
    | Center
    | End

/// <category>popover</category>
[<AutoOpen>]
module PopoverAttributes =
    type Html with
        static member _side(value: PopoverSide) =
            Html._attr (
                "side",
                match value with
                | PopoverSide.Top -> "top"
                | PopoverSide.Bottom -> "bottom"
                | PopoverSide.Start -> "start"
                | PopoverSide.End -> "end"
            )

        static member _alignment(value: PopoverAlignment) =
            Html._attr (
                "alignment",
                match value with
                | PopoverAlignment.Start -> "start"
                | PopoverAlignment.Center -> "center"
                | PopoverAlignment.End -> "end"
            )

        static member _focusOnOpen(value: bool) =
            Html._attr ("focus-on-open", if value then "true" else "false")

type internal PopoverPartElement(kind: string, attributes: HtmlAttribute list, children: HtmlElement list) =
    inherit HtmlElement()
    member _.Kind = kind
    member _.Attributes = attributes
    member _.Children = children

    override _.Render writer =
        if kind <> "content" then invalidOp "Use fvePopoverTrigger inside fvePopover."
        let id = ComponentElement.required "id" attributes |> TextField.stableId
        // A standalone response targets the existing native panel. Only the owner knows
        // its trigger, accessible name, anchor placement and layout.
        let panel =
            ComponentElement.render "div"
                [ _id id
                  _dataPreserveAttr "popover role aria-label aria-labelledby class style tabindex autofocus data-fve-popover-content data-fve-popover-trigger" ]
                (ComponentHtml.safeAttributes [ "id"; "data-preserve-attr" ] attributes) children
        panel.Render writer

module internal Popover =
    let slot name (classes:string) attributes children =
        let defaults = [ _class classes; if name = "body" then _data ("fve-popover-body", "") ]
        ComponentPart("PopoverContent", name, ComponentElement.render "div" defaults attributes children) :> HtmlElement

    let part kind attributes children =
        let content =
            if kind <> "content" then children
            else
                let slots, other = ComponentParts.split "PopoverContent" children
                if slots.IsEmpty then children
                elif not other.IsEmpty || not (slots.ContainsKey "body") then
                    invalidArg "children" "Use plain content or one fvePopoverBody with optional fvePopoverHeader and fvePopoverFooter."
                else ["header"; "body"; "footer"] |> List.choose (fun name -> Map.tryFind name slots)
        PopoverPartElement(kind, ComponentElement.attributes attributes, content) :> HtmlElement

    let render attributes (children: HtmlElement list) =
        let id = ComponentElement.required "id" attributes |> TextField.stableId

        let parts =
            children
            |> List.choose (function
                | :? PopoverPartElement as part -> Some part
                | :? NoopElement -> None
                | _ -> invalidArg "children" "Use fvePopoverTrigger and fvePopoverContent.")

        let owningPart kind =
            match parts |> List.filter (fun part -> part.Kind = kind) with
            | [ part ] -> part
            | _ -> invalidArg "children" $"Popover requires exactly one {kind} part."

        let trigger = owningPart "trigger"

        let control, controlAttributes =
            ComponentTrigger.control "fvePopoverTrigger" trigger.Attributes trigger.Children

        let content = owningPart "content"

        let panelId =
            ComponentElement.value "id" content.Attributes
            |> Option.defaultValue (id + "-content")
            |> TextField.stableId

        let triggerId =
            ComponentElement.value "id" controlAttributes
            |> Option.defaultValue (id + "-trigger")
            |> TextField.stableId

        let anchor = "--fve-internal-popover-" + ComponentHtml.optionToken id

        let side =
            ComponentElement.choice "side" "bottom" [ "top"; "bottom"; "start"; "end" ] attributes

        let alignment =
            ComponentElement.choice "alignment" "start" [ "start"; "center"; "end" ] attributes

        let focusContent =
            ComponentElement.choice "focus-on-open" "false" [ "true"; "false" ] attributes = "true"

        let readOnly = ComponentTrigger.unavailable controlAttributes

        let position =
            match side, alignment with
            | "top", "start" -> "block-start span-inline-end"
            | "top", "center" -> "block-start"
            | "top", _ -> "block-start span-inline-start"
            | "bottom", "start" -> PopoverPanel.start
            | "bottom", "center" -> "block-end"
            | "bottom", _ -> PopoverPanel.finish
            | "start", "start" -> "inline-start span-block-end"
            | "start", "center" -> "inline-start"
            | "start", _ -> "inline-start span-block-start"
            | _, "start" -> "inline-end span-block-end"
            | _, "center" -> "inline-end"
            | _ -> "inline-end span-block-start"

        let triggerDefaults =
            [ yield _id triggerId
              yield _type "button"
              yield _ariaHaspopup "dialog"
              yield _ariaControls panelId
              yield _attr ("popovertarget", panelId)
              yield _ariaExpanded false
              if readOnly then
                  yield _ariaDisabled true
              ]

        let triggerAttributes =
            controlAttributes
            |> ComponentHtml.safeAttributes
                [ "id"
                  "type"
                  "role"
                  "aria-controls"
                  "aria-haspopup"
                  "popovertarget"
                  "readonly"
                  "data-attr:aria-expanded" ]

        let contentAttributes =
            [ for name in [ "aria-label"; "aria-labelledby" ] do
                  match ComponentElement.attribute name attributes with
                  | Some attribute -> yield attribute
                  | None -> () ]
            @ content.Attributes
            |> ComponentElement.attributes

        let named =
            [ "aria-label"; "aria-labelledby" ]
            |> List.exists (fun name ->
                ComponentElement.value name contentAttributes
                |> Option.exists (String.IsNullOrWhiteSpace >> not))

        let contentDefaults =
            [ yield _id panelId
              yield _role "dialog"
              if not named then
                  yield _ariaLabelledby triggerId
              yield _attr ("data-fve-popover-content", "")
              yield _attr ("data-fve-popover-trigger", triggerId)
              // Closed visibility must beat caller display utilities without replacing the open layout.
              yield! PopoverPanel.attributes (Some anchor) position ""
                         (ComponentHtml.classes [
                             Panel.body
                             "max-h-[min(32rem,calc(100dvh-2rem))] w-[min(24rem,calc(100vw-2rem))] p-4 [&:not(:popover-open)]:hidden"
                             // The server can replace the slots independently of the preserved outer panel.
                             "[&:popover-open:has(>[data-fve-popover-body])]:flex has-[>[data-fve-popover-body]]:flex-col has-[>[data-fve-popover-body]]:p-0" ]) ]

        ComponentElement.render
            "fve-popover"
            [ _id id
              _class "inline-flex"
              _style $"anchor-name:{anchor}"
              _attr ("focus-on-open", if focusContent then "true" else "false") ]
            (ComponentHtml.safeAttributes
                [ "side"; "alignment"; "focus-on-open"; "aria-label"; "aria-labelledby" ]
                attributes)
            [ ComponentTrigger.render control (triggerAttributes @ triggerDefaults)
              ComponentElement.render
                  "div"
                  contentDefaults
                  (ComponentHtml.safeAttributes
                      [ "id"; "role"; "popover" ]
                      contentAttributes)
                  content.Children ]

/// <category>popover</category>
[<AutoOpen>]
module PopoverDsl =
    let fvePopover = ComponentElementBuilder(Popover.render)
    let fvePopoverTrigger = ComponentTriggerBuilder(Popover.part "trigger")
    /// Supply the same explicit _id when rendering this part alone as a Datastar response.
    let fvePopoverContent = ComponentElementBuilder(Popover.part "content")
    /// Optional heading or controls above the scrollable body.
    let fvePopoverHeader = ComponentElementBuilder(Popover.slot "header" (Panel.header + " p-4"))
    /// Use one body when supplying a header or footer. Plain content needs no wrapper.
    let fvePopoverBody = ComponentElementBuilder(Popover.slot "body" (Panel.body + " p-4"))
    /// Optional actions below the scrollable body.
    let fvePopoverFooter = ComponentElementBuilder(Popover.slot "footer" (Panel.footer + " flex flex-wrap items-center justify-end gap-2 p-4"))
