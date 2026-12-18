namespace Example.Ecommerce.Components

open System
open FSharp.ViewEngine
open type Html
open type Datastar

/// <category>select</category>
[<AutoOpen>]
module SuggestionAttributes =
    type Html with
        /// Set false to display caller-provided results without further filtering.
        static member _filter(value:bool) = Html._attr("filter", if value then "true" else "false")
        /// Identify the text used to produce a result set. Omit for unfiltered content.
        static member _query(value:string) = Html._attr("query", value)
        static member _loading(value:bool) = Html._attr("loading", if value then "true" else "false")
        static member _error(value:string) = Html._attr("error", value)
        static member _error(value:string option) = Html._attr("error", value |> Option.defaultValue "")
        static member _emptyMessage(value:string) = Html._attr("empty-message", value)
        static member _loadingMessage(value:string) = Html._attr("loading-message", value)

[<NoEquality; NoComparison>]
type internal SelectChoice = { value:string; label:string; disabled:bool }

type internal SelectPart(kind:string, choices:SelectChoice list, render:string option -> HtmlElement) =
    inherit HtmlElement()
    member _.Kind = kind
    member _.Choices = choices
    member _.RenderOwned(owner:string option) = render owner
    override _.Render(writer) = (render None).Render writer

module internal Suggestions =
    let flag name attributes =
        match ComponentElement.attribute name attributes with
        | Some {Value = ValueNone} -> true
        | Some {Value = ValueSome value} -> value <> "false"
        | None -> false

    let partAttributes protectedNames attributes = ComponentHtml.safeAttributes ("class" :: protectedNames) attributes
    let actionClasses = ComponentHtml.classes [ComponentHtml.popupControlClasses; "fve-popup-control inline-flex min-h-8 items-center rounded-[var(--fve-radius-control)] px-[calc(var(--fve-control-padding-inline)-1px)] text-xs leading-4 font-medium text-[var(--fve-muted-text)] hover:text-[var(--fve-text)] disabled:cursor-not-allowed disabled:opacity-50"]

    let internal renderItem (choice:SelectChoice) attributes (children:HtmlElement list) =
        button {
            _type "button"; _role "option"; _tabindex -1
            _disabled choice.disabled; _ariaDisabled choice.disabled; _ariaSelected false
            _dataPreserveAttr "id aria-selected aria-disabled disabled data-active"
            if choice.disabled then _attr("data-fve-option-disabled", "")
            _attr("data-fve-option-label", choice.label.ToLowerInvariant())
            _attr("data-fve-option-value", choice.value)
            _attr("data-fve-option-text", choice.label)
            _class (ComponentHtml.classes [ComponentHtml.popupItemClasses; "data-[active=true]:[--fve-muted-text:currentColor] focus:[--fve-muted-text:currentColor] fve-popup-item flex w-full items-center justify-between gap-3 px-[calc(var(--fve-control-padding-inline)-1px)] py-[var(--fve-control-padding-block)] text-left text-[length:var(--fve-control-font-size)] leading-[var(--fve-control-line-height)] font-normal text-[var(--fve-text)] disabled:cursor-not-allowed disabled:opacity-50"; ComponentContent.classes attributes])
            for attribute in partAttributes ["data-preserve-attr"; "type"; "role"; "tabindex"; "disabled"; "aria-disabled"; "aria-selected"; "data-fve-option-disabled"; "data-fve-option-label"; "data-fve-option-value"; "data-fve-option-text"] attributes do attribute
            span {
                _class "min-w-0 [overflow-wrap:anywhere]"
                if List.isEmpty children then choice.label else for child in children do child
            }
            span { _ariaHidden true; _hidden true; _attr("data-fve-select-check", ""); _class "shrink-0 font-semibold"; "✓" }
        }

    // Parts remain server-rendered light DOM. The owning Select initializes their IDs and behavior.
    let internal renderContent ownerId attributes (children:HtmlElement list) (footer:HtmlElement list) isLoading (failure:string option) emptyMessage loadingMessage =
        let ownerId =
            ownerId |> Option.orElseWith (fun () ->
                ComponentElement.value "id" attributes |> Option.map (fun id ->
                    let stem = if id.EndsWith("-popup", StringComparison.Ordinal) then id[..id.Length - 7] elif id.EndsWith("-content", StringComparison.Ordinal) then id[..id.Length - 9] else id
                    if stem.StartsWith("fve-select-", StringComparison.Ordinal) || stem.StartsWith("fve-input-", StringComparison.Ordinal) then stem else "fve-select-" + ComponentHtml.signalToken stem))
        div {
            _attr("data-fve-select-content", "")
            for query in ComponentElement.value "query" attributes |> Option.toList do _attr("data-fve-select-query", query)
            if isLoading then _attr("data-fve-select-loading", "")
            _popover "auto"; _role "group"; _tabindex -1
            _style "inset:auto; margin:0.25rem 0; position-area:block-end span-inline-end; position-try-fallbacks:flip-block, flip-inline, flip-block flip-inline; width:anchor-size(width)"
            _class (ComponentHtml.classes [ComponentHtml.popupClasses; "fve-popup fixed z-30 open:flex max-h-60 flex-col overflow-hidden rounded-[var(--fve-radius-control)] py-1"; ComponentContent.classes attributes])
            for attribute in partAttributes ["query"; "popover"; "role"; "tabindex"; "aria-label"; "style"; "data-fve-select-content"; "data-fve-select-query"; "data-fve-select-loading"] attributes do attribute
            div {
                _hidden true; _attr("data-fve-select-multiple-actions", ""); _class "flex shrink-0 items-center justify-between gap-2 py-1"
                button { _type "button"; _tabindex 0; _attr("data-fve-select-action", "all"); _class actionClasses; "Select all" }
                button { _type "button"; _tabindex 0; _attr("data-fve-select-action", "clear"); _class (actionClasses + " ml-auto"); "Clear selection" }
            }
            div {
                _attr("data-fve-select-options", ""); _role "listbox"; _tabindex 0
                match ownerId with Some id -> _id(id + "-options") | None -> ()
                _dataPreserveAttr "id aria-label aria-multiselectable aria-required aria-busy aria-activedescendant"
                _class "min-h-0 overflow-auto outline-none"
                if failure.IsNone then for child in children do child
            }
            p {
                _role "status"; _hidden (not isLoading); _attr("data-fve-select-busy", "")
                _class "flex shrink-0 items-center justify-center gap-2 px-3 py-4 text-center text-sm text-[var(--fve-muted-text)]"
                ComponentHtml.loadingGlyph (Some Size.Small)
                Html.text loadingMessage
            }
            match failure with
            | Some message ->
                div {
                    _attr("data-fve-select-error", ""); _class "grid shrink-0 justify-items-center gap-2 px-3 py-4 text-center"
                    p { _role "alert"; _class "text-sm text-[var(--fve-critical-text)]"; message }
                }
            | None -> p { _role "status"; _hidden true; _attr("data-fve-select-empty", ""); _class "shrink-0 px-3 py-4 text-center text-sm text-[var(--fve-muted-text)]"; Html.text emptyMessage }
            yield! footer
        }

    let choices (children:HtmlElement list) = children |> List.collect (function :? SelectPart as part -> part.Choices | _ -> [])
    let itemChoice attributes (children:HtmlElement list) =
        let value = match ComponentElement.value "value" attributes with Some value when not(isNull value) -> value | _ -> invalidArg "attributes" "A Select item requires a string value."
        let label =
            match ComponentElement.value "label" attributes with
            | Some label when not(String.IsNullOrWhiteSpace label) -> label
            | _ ->
                if children |> List.exists (function :? TextElement | :? NoopElement -> false | _ -> true) then invalidArg "attributes" "Rich Select items require a plain label attribute for search and selected text."
                let text = System.Net.WebUtility.HtmlDecode(Render.toString(ComponentContent.fragment children))
                if String.IsNullOrWhiteSpace text then invalidArg "children" "A Select item needs text or an explicit label."
                text
        { value = value; label = label; disabled = flag "disabled" attributes }

    let ownedChildren owner (children:HtmlElement list) = children |> List.map (function :? SelectPart as part -> part.RenderOwned owner | child -> child)
    let item attributes children =
        let choice = itemChoice attributes children
        SelectPart("item", [choice], fun owner ->
            let attributes = match owner, ComponentElement.attribute "id" attributes with Some owner, None -> _id(owner + "-option-" + ComponentHtml.optionToken choice.value) :: attributes | _ -> attributes
            renderItem choice (ComponentHtml.safeAttributes ["value"; "label"] attributes) children) :> HtmlElement
    let selectedItem attributes children = SelectPart("selected", [itemChoice attributes children], fun _ -> empty) :> HtmlElement
    let footer attributes children =
        SelectPart("footer", [], fun _ ->
            ComponentElement.render "div"
                [ _attr("data-fve-select-footer", "")
                  _class "mt-1 -mb-1 shrink-0 border-t border-[var(--fve-border)] bg-[var(--fve-surface-subtle)] px-[calc(var(--fve-control-padding-inline)-1px)] py-1.5 text-xs text-[var(--fve-muted-text)]" ]
                attributes children) :> HtmlElement
    let content attributes (children:HtmlElement list) =
        let footer, children = children |> List.partition (function :? SelectPart as part -> part.Kind = "footer" | _ -> false)
        if footer.Length > 1 then invalidArg "children" "Select content accepts one footer."
        let items = choices children
        ChoiceSelection.validateKeys _.value items
        let optional name = ComponentElement.value name attributes |> Option.filter(String.IsNullOrWhiteSpace >> not)
        SelectPart("content", items, fun owner ->
            let attributes = match owner, ComponentElement.attribute "id" attributes with Some owner, None -> _id(owner + "-popup") :: attributes | _ -> attributes
            renderContent owner (ComponentHtml.safeAttributes ["loading"; "error"; "empty-message"; "loading-message"] attributes) (ownedChildren owner children)
                (ownedChildren owner footer) (flag "loading" attributes) (optional "error")
                (optional "empty-message" |> Option.defaultValue "No matching options") (optional "loading-message" |> Option.defaultValue "Loading options")) :> HtmlElement
