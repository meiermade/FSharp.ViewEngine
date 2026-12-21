namespace Example.Ecommerce.Components

open System
open FSharp.ViewEngine
open type Html

module internal Filter =
    type Choice(value:string, label:string) =
        inherit HtmlElement()
        member _.Value = value
        member _.Label = label
        override _.Render(_) = invalidOp "Use fveFilterOption inside fveFilterGroup."

    type Group(name:string, title:string, values:string list, choices:Choice list, multiple:bool, editor:HtmlElement list) =
        inherit HtmlElement()
        member _.Name = name
        member _.Title = title
        member _.Values = values
        member _.Choices = choices
        member _.Multiple = multiple
        member _.Editor = editor
        member _.Active = not values.IsEmpty
        member _.Summary =
            match values with
            | [] -> ""
            | [value] -> choices |> List.tryPick (fun c -> if c.Value = value then Some c.Label else None) |> Option.defaultValue value
            | many -> $"{many.Length} selected"
        override _.Render(_) = invalidOp "Use fveFilterGroup inside fveFilter."

    let option attributes children =
        let value = ComponentElement.required "value" attributes
        if value.Contains ',' then invalidArg "value" "Filter choices cannot contain commas."
        let label = Net.WebUtility.HtmlDecode(Render.toString (ComponentContent.fragment children))
        Choice(value, label) :> HtmlElement

    let group attributes (children:HtmlElement list) =
        let name = ComponentElement.required "name" attributes
        let title = ComponentElement.required "label" attributes
        let multiple = ComponentElement.attribute "multiple" attributes |> Option.exists (fun a -> a.Value <> ValueSome "false")
        let values =
            if multiple then
                ComponentElement.value "values" attributes
                |> Option.map (fun json -> Text.Json.JsonSerializer.Deserialize<string array>(json) |> Array.toList |> List.distinct)
                |> Option.defaultValue []
            else ComponentElement.value "value" attributes |> Option.filter (String.IsNullOrWhiteSpace >> not) |> Option.toList
        if ComponentElement.attribute (if multiple then "value" else "values") attributes |> Option.isSome then
            invalidArg "attributes" "Use _values with multiple selection and _value otherwise."
        let choices = children |> List.choose (function :? Choice as choice -> Some choice | _ -> None)
        let custom = children |> List.filter (function :? Choice | :? NoopElement -> false | _ -> true)
        if not custom.IsEmpty && (multiple || not choices.IsEmpty) then invalidArg "children" "Use one custom value control or a list of filter options."
        let valid = choices |> List.map _.Value |> Set.ofList
        if valid.Count <> choices.Length then invalidArg "children" "Filter option values must be unique."
        let selected = if custom.IsEmpty then List.filter valid.Contains values else values
        Group(name, title, selected, choices, multiple, custom) :> HtmlElement

    let private row = ComponentHtml.classes [ComponentHtml.popupItemClasses; "flex w-full min-h-11 sm:min-h-8 items-center gap-2 px-3 py-[var(--fve-control-padding-block)] text-left text-sm cursor-pointer hover:bg-[var(--fve-popup-active-background)] hover:text-[var(--fve-popup-active-text)] has-focus-visible:bg-[var(--fve-popup-active-background)] has-focus-visible:text-[var(--fve-popup-active-text)]"]

    let render attributes (children:HtmlElement list) =
        let id = ComponentElement.required "id" attributes |> TextField.stableId
        let groups = children |> List.choose (function :? Group as g -> Some g | _ -> None) |> List.sortBy (fun g -> not g.Active)
        if groups.IsEmpty || (groups |> List.distinctBy _.Name |> List.length) <> groups.Length then invalidArg "children" "Provide uniquely named filter groups."
        let count = groups |> List.filter _.Active |> List.length
        let caption = match count with 0 -> "Filter" | 1 -> "1 filter" | n -> $"{n} filters"
        let trigger (attrs:HtmlAttribute list) = fveButton {
            _type "button"
            if count > 0 then _variant ButtonVariant.Soft
            yield! attrs
            span {
                _class "inline-flex items-center gap-1.5 whitespace-nowrap"
                fveIcon { _name IconName.Funnel; _variant IconVariant.Mini }
                Html.text caption
            }
        }
        let editor = div {
            _attr ("data-filter-editor", "")
            div {
                _attr ("data-categories", ""); _class "py-1"
                if count > 0 then
                    div {
                        _class "flex justify-end px-3 py-2"
                        button { _type "button"; _attr ("data-clear", ""); _class "cursor-pointer text-sm text-[var(--fve-brand-text)]"; "Clear all" }
                    }
                for i,g in List.indexed groups do
                    button {
                        _type "button"; _ariaControls (id + "-group-" + string i); _class row
                        span { _class "shrink-0"; Html.text g.Title }
                        span { _class "ml-auto truncate opacity-80"; Html.text g.Summary }
                        fveIcon { _name IconName.ChevronRight; _variant IconVariant.Mini }
                    }
            }
            for i,g in List.indexed groups do
                let groupId = id + "-group-" + string i
                fieldset {
                    _id groupId; _ariaLabel g.Title; _hidden true; _disabled true; _attr ("data-group", g.Name); _class "min-w-0"
                    div {
                        _class "flex items-center gap-2 p-3 text-sm"
                        fveButton { _type "button"; _attr ("data-back", ""); _ariaLabel "Back to filters"; _padding Padding.Uniform; fveIcon { _name IconName.ChevronLeft; _variant IconVariant.Mini } }
                        strong { Html.text g.Title }
                        if g.Active then button { _type "button"; _attr ("data-remove", ""); _class "ml-auto cursor-pointer text-[var(--fve-brand-text)]"; "Remove" }
                    }
                    if g.Choices.Length > 8 then
                        let label = "Search " + g.Title
                        div {
                            _class "px-3 pb-2"
                            TextField.renderInput "search" [ _attr ("data-filter-search", ""); _ariaLabel label; _placeholder label ]
                        }
                    if not g.Editor.IsEmpty then
                        div { _class "px-3"; _attr ("data-custom", ""); yield! g.Editor }
                    else
                        div {
                            _class "max-h-[min(45dvh,17rem)] overflow-y-auto overscroll-contain"
                            if g.Choices.IsEmpty then p { _class "px-3 text-sm"; "No options available" }
                            for c in g.Choices do
                                label {
                                    _attr ("data-filter-option", "")
                                    _class row
                                    input {
                                        _type (if g.Multiple then "checkbox" else "radio")
                                        if not g.Multiple then _name groupId; _attr ("form", "")
                                        _value c.Value; _checked (List.contains c.Value g.Values)
                                        _class "size-4 shrink-0 accent-[var(--fve-brand)]"
                                    }
                                    span { _class "min-w-0 [overflow-wrap:anywhere]"; Html.text c.Label }
                                }
                        }
                    div {
                        _class "p-3"
                        fveButton { _type "button"; _attr ("data-apply", ""); _variant ButtonVariant.Solid; _class "w-full"; _disabled (g.Choices.IsEmpty && g.Editor.IsEmpty); "Apply" }
                    }
                }
        }
        ComponentElement.render "fve-filter" [_id id; _class "inline-flex"] (ComponentHtml.safeAttributes ["id"] attributes) [
            for g in groups do
                input { _type "hidden"; _attr ("data-committed", ""); _name g.Name; _value (String.concat "," g.Values); _disabled (not g.Active) }
            div {
                _class "hidden sm:block"
                fvePopover {
                    _id (id + "-popover"); _ariaLabel "Filter"; _alignment PopoverAlignment.End
                    fvePopoverTrigger { trigger [] }
                    fvePopoverContent { _class "p-0! max-w-80"; editor }
                }
            }
            div {
                _class "sm:hidden"
                trigger [_commandfor (id + "-drawer"); _command "show-modal"]
                fveDrawer {
                    _id (id + "-drawer"); _label "Filter"; _side DrawerSide.Bottom; _size DrawerSize.Large; _variant DrawerVariant.Navigation
                    _class "h-fit! max-h-[calc(100dvh-3rem)]!"
                    div { _attr ("data-mobile-editor", "") }
                    fveButton { _type "button"; _class "mx-3 my-2"; _commandfor (id + "-drawer"); _command "close"; "Close" }
                }
            }
        ]

/// <category>filter</category>
[<AutoOpen>]
module FilterDsl =
    /// Place inside a form. Apply, Remove and Clear all submit only committed group values.
    let fveFilter = ComponentElementBuilder(Filter.render)
    /// Supply choices or a custom unnamed input. Multiple values submit as a comma-separated field.
    let fveFilterGroup = ComponentElementBuilder(Filter.group)
    let fveFilterOption = ComponentElementBuilder(Filter.option)
