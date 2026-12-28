namespace Example.Ecommerce.Components

open System
open FSharp.ViewEngine
open type Html
open type Datastar

/// <category>select</category>
[<RequireQualifiedAccess>]
type SelectPosition = SelectedItem | TriggerStart | TriggerEnd

/// <category>select</category>
[<AutoOpen>]
module SelectAttributes =
    type Html with
        static member _position(value:SelectPosition) = Html._attr("position", match value with SelectPosition.SelectedItem -> "selected-item" | SelectPosition.TriggerStart -> "trigger-start" | SelectPosition.TriggerEnd -> "trigger-end")

[<NoEquality; NoComparison>]
type internal SelectConfig =
    { isMultiple:bool; selectedMany:SelectChoice list; searchable:bool; filter:bool; query:string option
      name:string; id:string option; options:SelectChoice list; selected:string option; label:string
      placeholder:string option; invalid:bool; isRequired:bool; isDisabled:bool
      isPending:bool; isReadOnly:bool; size:Size option; position:SelectPosition
      controlClass:string; attributes:HtmlAttribute list }

module internal ChoiceList =
    open Suggestions
    type Trigger(attrs, children) =
        inherit HtmlElement()
        let control, attributes = ComponentTrigger.control "fveSelectTrigger" attrs children
        member _.Attributes = attributes
        member _.RenderControl defaults =
            let authored = ComponentHtml.safeAttributes ["id";"type";"role";"popovertarget";"aria-controls";"aria-expanded";"aria-haspopup";"disabled";"aria-disabled"] attributes
            ComponentTrigger.render control (authored @ defaults)
        override _.Render _ = invalidOp "Use fveSelectTrigger inside fveSelect."

    let chevron = raw """<svg viewBox="0 0 20 20" fill="currentColor" class="size-[var(--fve-control-icon-size,1rem)] shrink-0 text-[var(--fve-muted-text)]" aria-hidden="true"><path fill-rule="evenodd" d="M5.22 7.22a.75.75 0 0 1 1.06 0L10 10.94l3.72-3.72a.75.75 0 1 1 1.06 1.06l-4.25 4.25a.75.75 0 0 1-1.06 0L5.22 8.28a.75.75 0 0 1 0-1.06Z" clip-rule="evenodd"/></svg>"""

    let internal renderRoot inlineList (custom:Trigger option) (children:HtmlElement list) (config:SelectConfig) =
        let triggerId = config.id |> Option.defaultValue config.name
        let instanceId = ComponentHtml.signalToken triggerId
        let fieldId = "fve-select-" + instanceId
        let panelId = fieldId + (if config.searchable then "-panel" else "-popup")
        let unavailable = config.isDisabled || config.isReadOnly
        let initial = config.selectedMany |> List.map (fun choice -> {| value = choice.value; label = choice.label |})
        let placeholder = config.placeholder |> Option.defaultValue (if config.isMultiple then "Select options" else "Select an option")
        let selectedLabel =
            let names = initial |> List.truncate 2 |> List.map _.label |> String.concat ", "
            if initial.Length > 2 then $"{names} + {initial.Length - 2} more" else names
        let position = if config.position = SelectPosition.TriggerEnd then PopoverPanel.finish else PopoverPanel.start
        let settings =
            System.Text.Json.JsonSerializer.Serialize
                {| multiple = config.isMultiple
                   searchable = config.searchable
                   filter = config.filter
                   unavailable = unavailable
                   disabled = config.isDisabled
                   required = config.isRequired
                   pending = config.isPending
                   label = config.label
                   position = position
                   aligned = config.position = SelectPosition.SelectedItem && not config.isMultiple && not config.searchable
                   blocked = config.options |> List.filter _.disabled |> List.map _.value
                   name = config.name
                   placeholder = placeholder
                   initial = initial
                   query = config.query |> Option.defaultValue "" |}
        let describedBy = ComponentElement.value "aria-describedby" config.attributes |> Option.defaultValue ""
        let triggerClasses = ComponentHtml.classes [ComponentHtml.popupFieldClasses; ComponentHtml.sizeClasses None; "fve-popup-field fve-popup-control group flex [--fve-internal-control-border-width:1px] w-full items-center justify-between gap-3 rounded-[var(--fve-radius-control)] border bg-[var(--fve-surface)] text-left font-normal text-[var(--fve-text)] outline-none [&:not([readonly])]:not-disabled:not-aria-disabled:not-aria-busy:hover:bg-[linear-gradient(var(--fve-hover-wash),var(--fve-hover-wash))] [&:not([readonly])]:not-disabled:not-aria-disabled:not-aria-busy:active:bg-[linear-gradient(var(--fve-pressed-wash),var(--fve-pressed-wash))] disabled:cursor-not-allowed disabled:opacity-50"; if config.invalid then "border-[var(--fve-critical-ring)]" else "border-[var(--fve-border)]"]
        // The editable field owns input events. Committed changes bubble from the successful control.
        let isInputEvent (attribute:HtmlAttribute) =
            config.searchable && (attribute.Name = "data-on:input" || attribute.Name.StartsWith("data-on:input__", StringComparison.OrdinalIgnoreCase))
        (Html.el (if inlineList then "fve-choice-list" else "fve-select")) {
            _id(fieldId + "-field"); _attr("settings", settings)
            _attr("data-fve-select", instanceId); _attr("data-fve-select-field", fieldId); _attr("data-fve-select-trigger", triggerId)
            _class (ComponentHtml.classes [ComponentHtml.controlSizeClass config.size; "relative gap-1.5"; if inlineList then Panel.stack else "grid min-w-0 grid-cols-1 content-start"])
            for attribute in config.attributes do
                if not (isInputEvent attribute) && attribute.Name.StartsWith("data-", StringComparison.OrdinalIgnoreCase) && not (attribute.Name.StartsWith("data-bind", StringComparison.OrdinalIgnoreCase)) then attribute
            div {
                _attr("data-fve-select-values", ""); _class "hidden"; _dataIgnoreMorph
                if not config.isMultiple then
                    input { _id(fieldId + "-value"); _type "hidden"; _name config.name; _value(config.selected |> Option.defaultValue ""); _disabled config.isDisabled }
                else for item in initial do input { _type "hidden"; _name config.name; _value item.value; _disabled config.isDisabled }
            }
            let controlAttributes =
                [ _attr("data-fve-select-trigger-control", "")
                  if custom.IsNone then _data("fve-group-control", "outline")
                  if config.searchable && not inlineList then
                      _ariaHaspopup "dialog"; _ariaControls panelId
                  else
                      _ariaHaspopup "listbox"; _ariaControls(fieldId + "-options")
                  _ariaExpanded false
                  _ariaDisabled unavailable; _ariaInvalid config.invalid
                  if config.isPending then _ariaBusy true
                  if config.isMultiple then _ariaDescribedby(String.concat " " ([triggerId + "-selection"] @ if describedBy <> "" then [describedBy] else []))
                  elif describedBy <> "" then _ariaDescribedby describedBy
                  for attribute in partAttributes ["id"; "type"; "name"; "value"; "disabled"; "required"; "role"; "autocomplete"; "aria-autocomplete"; "aria-haspopup"; "aria-controls"; "aria-describedby"; "aria-invalid"; "aria-expanded"; "aria-activedescendant"; "aria-required"; "aria-disabled"; "aria-busy"; "data-bind:"] config.attributes do
                      if not (attribute.Name.StartsWith("data-", StringComparison.OrdinalIgnoreCase)) || (inlineList && isInputEvent attribute) then attribute ]
            if inlineList then
                if config.searchable then
                    input {
                        _id triggerId; _type "search"; _role "combobox"; _autocomplete "off"
                        _value (config.query |> Option.defaultValue ""); _disabled unavailable
                        _placeholder (config.placeholder |> Option.defaultValue "Search choices")
                        _class (ComponentHtml.classes [triggerClasses; config.controlClass])
                        for attribute in controlAttributes do attribute
                    }
                yield! children
            else
                let defaults = [
                    _id triggerId; _type "button"; _tabindex 0; _disabled unavailable; _popovertarget panelId
                    if not config.isMultiple && custom.IsNone then
                        _role "combobox"; _ariaRequired config.isRequired
                    yield! controlAttributes ]
                let summary = span {
                    if config.isMultiple then _id(triggerId + "-selection")
                    // Clip long paths at the ancestor end, keeping the chosen leaf visible.
                    _class (ComponentHtml.classes [
                        if custom.IsSome then "sr-only" else "min-w-0 truncate text-left"
                        if not config.isMultiple && (config.options |> List.exists (fun choice -> choice.label.Contains " / ")) then "[direction:rtl]" ])
                    span {
                        _attr ("dir", "auto"); _attr("data-fve-select-label", "")
                        if initial.IsEmpty then placeholder else selectedLabel
                    }
                }
                match custom with
                | Some trigger ->
                    trigger.RenderControl defaults
                    if config.isMultiple then summary
                | None ->
                    button {
                        _class (ComponentHtml.classes [triggerClasses; config.controlClass])
                        for attribute in defaults do attribute
                        summary
                        if config.isPending then ComponentHtml.loadingGlyph None else chevron
                    }
                // A results-only morph must not replace the focused search or the open popover.
                div {
                    _id panelId; _role (if config.searchable then "dialog" else "group")
                    for attribute in popupAttributes "" do attribute
                    if config.searchable then
                        div {
                            _class "relative mx-2 mb-1 shrink-0"
                            input {
                                _id (fieldId + "-search"); _type "text"; _role "combobox"; _autocomplete "off"
                                _data ("fve-select-search", ""); _data ("1p-ignore", "true"); _attr ("aria-autocomplete", "list")
                                _ariaLabel "Search choices"; _ariaHaspopup "listbox"; _ariaControls (fieldId + "-options"); _ariaExpanded true
                                _placeholder "Search…"; _value (config.query |> Option.defaultValue ""); _disabled unavailable
                                _class (ComponentHtml.classes [triggerClasses; "min-w-0 pr-[calc(var(--fve-control-icon-size)+2*var(--fve-control-padding-inline))] placeholder:text-[var(--fve-muted-text)]"])
                                for attribute in config.attributes do if isInputEvent attribute then attribute
                            }
                            button {
                                _type "button"; _tabindex -1; _hidden true; _attr("data-fve-select-action", "clear-search")
                                _class (actionClasses + " absolute inset-y-0 right-px justify-center")
                                _ariaLabel "Clear search"
                                raw """<svg viewBox="0 0 20 20" fill="none" stroke="currentColor" stroke-width="1.5" class="size-[var(--fve-control-icon-size,1rem)]" aria-hidden="true"><path d="M5 5l10 10M5 15L15 5"/></svg>"""
                            }
                        }
                    yield! children
                }
            if config.isMultiple then
                output {
                    if inlineList then _id(triggerId + "-selection")
                    _role "status"; _attr("data-fve-select-announcement", ""); _class "sr-only"; $"{initial.Length} selected"
                }
        }

    let group attributes children =
        let label = ComponentElement.required "label" attributes
        if (ComponentElement.attribute "value" attributes).IsSome || flag "expanded" attributes then
            invalidArg "attributes" "Use fveChoiceParentItem for an expandable choice."
        SelectPart("group", choices children, fun owner ->
            ComponentElement.render "div" [_role "group"; _ariaLabel label; _class "mt-1 border-t border-[var(--fve-border)] pt-1 first:mt-0 first:border-0 first:pt-0"] (ComponentHtml.safeAttributes ["label"] attributes)
                [ div {
                      _ariaHidden true
                      _class "px-[calc(var(--fve-control-padding-inline)-1px)] py-1 text-[length:var(--fve-control-font-size)] font-normal text-[var(--fve-muted-text)]"
                      label
                  }
                  yield! ownedChildren owner children ]) :> HtmlElement

    let parentItem attributes children =
        let parent = itemChoice attributes []
        let expanded = flag "expanded" attributes
        let descendants = choices children |> List.map (fun child -> { child with label = parent.label + " / " + child.label })
        SelectPart("branch", parent :: descendants, fun owner ->
            div {
                _role "treeitem"; _ariaLabel parent.label; _ariaExpanded expanded; _ariaSelected false
                _data ("fve-branch", parent.label); _data ("fve-option-label", parent.label.ToLowerInvariant())
                _dataPreserveAttr "id aria-expanded aria-selected data-active"
                _data ("fve-option-value", parent.value)
                _data ("fve-option-text", parent.label)
                if parent.disabled then _data ("fve-option-disabled", "")
                for attribute in ComponentHtml.safeAttributes ["label"; "value"; "expanded"; "disabled"] attributes do attribute
                div {
                    _data ("fve-branch-row", "")
                    _class (ComponentHtml.classes [
                        "flex w-full items-center gap-1.5 pe-[var(--fve-control-padding-inline)] py-[var(--fve-control-padding-block)] leading-[var(--fve-control-line-height)] text-[length:var(--fve-control-font-size)] text-[var(--fve-text)]"
                        "[[aria-selected=true]>&]:bg-[var(--fve-brand-subtle)] [[aria-selected=true]>&]:text-[var(--fve-brand-text)] [[aria-selected=true]>&]:font-semibold"
                        if parent.disabled then "cursor-not-allowed [[data-active=true]>&]:outline-2 [[data-active=true]>&]:-outline-offset-2 [[data-active=true]>&]:outline-[var(--fve-brand-ring)]"
                        else "cursor-pointer [[data-active=true]>&]:bg-[var(--fve-popup-active-background)] [[data-active=true]>&]:text-[var(--fve-popup-active-text)]" ])
                    span {
                        _ariaHidden true; _data ("fve-expand", ""); _class "relative -my-0.5 -ms-0.5 me-0.5 grid size-6 shrink-0 cursor-pointer place-items-center rounded-md hover:bg-[var(--fve-hover-wash)] active:bg-[var(--fve-pressed-wash)]"
                        raw """<svg viewBox="0 0 20 20" fill="none" stroke="currentColor" stroke-width="1.7" class="size-4 [[aria-expanded=true]>div>span>&]:rotate-90"><path d="m7 4 6 6-6 6"/></svg>"""
                    }
                    span {
                        _class (ComponentHtml.classes [ "min-w-0 flex-1 wrap-anywhere"; if parent.disabled then "opacity-50" ])
                        parent.label
                    }
                    span { _ariaHidden true; _hidden true; _data ("fve-select-check", ""); _class "shrink-0 font-semibold"; "✓" }
                }
                div {
                    _role "group"; _hidden (not expanded)
                    _class "relative before:pointer-events-none before:absolute before:z-10 before:inset-y-0 before:start-[var(--fve-guide)] before:border-s before:border-[var(--fve-border)]"
                    yield! ownedChildren owner children
                }
            }) :> HtmlElement

    let content inlineList =
        let actions = div {
            _hidden true; _data ("fve-select-multiple-actions", "")
            // Keep the listbox first in tab order: it receives focus when the popup opens.
            _class [Panel.toolbar; "order-first justify-between"]
            // Explicit tab stops keep both actions reachable in WebKit popovers.
            fveButton { _type "button"; _tabindex 0; _variant ButtonVariant.Ghost; _data ("fve-select-action", "all"); "Select all" }
            fveButton { _type "button"; _tabindex 0; _variant ButtonVariant.Ghost; _data ("fve-select-action", "clear"); "Clear all" }
        }
        Suggestions.contentFor (if inlineList then Inline else SelectResults) [actions]

    let root inlineList attributes (children:HtmlElement list) =
        let isMultiple = flag "multiple" attributes
        let attributes = ComponentElement.attributes attributes
        // Composite editors submit their own value, not the individual controls.
        let name = ComponentElement.value "name" attributes |> Option.defaultValue ""
        let controlId = ComponentElement.value "id" attributes |> Option.defaultValue name
        if String.IsNullOrWhiteSpace controlId || controlId |> Seq.exists Char.IsWhiteSpace then invalidArg "attributes" "A stable Select ID without whitespace is required."
        let custom =
            match children |> List.choose (function :? Trigger as trigger -> Some trigger | _ -> None) with
            | [] -> None
            | [trigger] when not inlineList -> Some trigger
            | _ -> invalidArg "children" "Only Select accepts a single fveSelectTrigger."
        let triggerAttrs = custom |> Option.map _.Attributes |> Option.defaultValue []
        let contentParts = children |> List.choose (function :? SelectPart as part when part.Kind = "content" -> Some part | _ -> None)
        if contentParts.Length <> 1 then invalidArg "children" "Provide exactly one content part."
        let items = contentParts.Head.Choices
        let selectedItems = children |> List.collect (function :? SelectPart as part when part.Kind = "selected" -> part.Choices | _ -> [])
        ChoiceSelection.validateKeys _.value items
        ChoiceSelection.validateKeys _.value selectedItems
        if (ComponentElement.attribute (if isMultiple then "value" else "values") attributes).IsSome then invalidArg "attributes" "Use _value for single selection and _values with _multiple true."
        let selection =
            if isMultiple then
                match ComponentElement.value "values" attributes with
                | None -> []
                | Some json ->
                    try
                        let values = System.Text.Json.JsonSerializer.Deserialize<string array>(json)
                        if isNull values || values |> Array.exists isNull then invalidArg "attributes" "Selected values cannot be null."
                        values |> Array.toList |> List.distinct
                    with :? System.Text.Json.JsonException -> invalidArg "attributes" "Multiple Select values must be a JSON array of strings."
            else ComponentElement.value "value" attributes |> Option.toList
        let allItems = items @ (selectedItems |> List.filter(fun selected -> items |> List.exists(fun item -> item.value = selected.value) |> not))
        let searchable = flag "searchable" attributes
        let selected =
            selection |> List.map (fun value ->
                match allItems |> List.tryFind (fun item -> item.value = value) with
                | Some choice -> choice
                | None -> invalidArg "attributes" "Every selected value needs an item or fveChoiceSelectedItem label.")
        let config =
            { isMultiple = isMultiple; selectedMany = selected; searchable = searchable
              filter = searchable && ComponentElement.value "filter" attributes <> Some "false"
              query = ComponentElement.value "query" attributes
              name = name; id = Some controlId; options = allItems; selected = if isMultiple then None else selection |> List.tryHead
              label = ComponentElement.value "aria-label" attributes |> Option.defaultValue ""
              placeholder = ComponentElement.value "placeholder" attributes; invalid = flag "aria-invalid" attributes
              isRequired = flag "required" attributes; isDisabled = flag "disabled" attributes || flag "disabled" triggerAttrs; isPending = flag "aria-busy" attributes; isReadOnly = flag "readonly" attributes || ComponentTrigger.unavailable triggerAttrs
              size = ComponentElement.size None attributes; position = match ComponentElement.choice "position" "selected-item" ["selected-item"; "trigger-start"; "trigger-end"] attributes with "trigger-start" -> SelectPosition.TriggerStart | "trigger-end" -> SelectPosition.TriggerEnd | _ -> SelectPosition.SelectedItem
              controlClass = ComponentContent.classes attributes
              attributes = ComponentHtml.safeAttributes ["class"; "size"; "multiple"; "searchable"; "filter"; "position"; "query"; "values"; "value"; "readonly"; "placeholder"] attributes }
        let body = children |> List.filter(function :? Trigger -> false | :? SelectPart as part when part.Kind = "selected" -> false | _ -> true)
        renderRoot inlineList custom (ownedChildren (Some("fve-select-" + ComponentHtml.signalToken controlId)) body) config

/// <category>choice-list</category>
[<AutoOpen>]
module ChoiceListDsl =
    /// Inline selection. Use _multiple true and _values for repeated form values.
    let fveChoiceList = ComponentElementBuilder(ChoiceList.root true)
    let fveChoiceListContent = ComponentElementBuilder(ChoiceList.content true)
    let fveChoiceItem = ComponentElementBuilder(Suggestions.item)
    let fveChoiceGroup = ComponentElementBuilder(ChoiceList.group)
    let fveChoiceParentItem = ComponentElementBuilder(ChoiceList.parentItem)
    let fveChoiceSelectedItem = ComponentElementBuilder(Suggestions.selectedItem)
