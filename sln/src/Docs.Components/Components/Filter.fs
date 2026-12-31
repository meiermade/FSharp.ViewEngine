namespace FSharp.ViewEngine.Components

open System
open FSharp.ViewEngine
open type Html
open type Datastar

module internal Filter =
    type Field(name:string, title:string, values:string list, summary:string, editor:string -> HtmlElement) =
        inherit HtmlElement()
        member _.Name = name
        member _.Title = title
        member _.Values = values
        member _.Summary = summary
        member _.Editor id = editor id
        override _.Render(_) = invalidOp "Use fveFilterField inside fveFilterContent."

    let field attributes (children:HtmlElement list) =
        let name = ComponentElement.required "name" attributes
        let title = ComponentElement.required "label" attributes
        let multiple = Suggestions.flag "multiple" attributes
        if ComponentElement.attribute (if multiple then "value" else "values") attributes |> Option.isSome then
            invalidArg "attributes" "Use _values with multiple selection and _value otherwise."
        let values =
            if multiple then
                ComponentElement.value "values" attributes
                |> Option.map (fun json -> Text.Json.JsonSerializer.Deserialize<string array>(json) |> Array.toList |> List.distinct)
                |> Option.defaultValue []
            else ComponentElement.value "value" attributes |> Option.filter (String.IsNullOrWhiteSpace >> not) |> Option.toList
        let choices = Suggestions.choices children
        let labels = choices |> List.map (fun choice -> choice.value, choice.label) |> Map.ofList
        if choices |> List.exists (fun choice -> choice.value.Contains ',' || choice.value = "") then
            invalidArg "children" "Filter choices require nonempty values without commas."
        let values = if choices.IsEmpty then values else List.filter labels.ContainsKey values
        let summary =
            match values with
            | [] -> ""
            | [value] -> Map.tryFind value labels |> Option.defaultValue value
            | many -> $"{many.Length} selected"
        let editor id =
            if choices.IsEmpty then div { _class [Panel.body; "px-3 py-2"]; yield! children }
            else
                let selected, items = children |> List.partition (function :? SelectPart as p when p.Kind = "selected" -> true | _ -> false)
                if items |> List.exists (function :? SelectPart as p -> not (List.contains p.Kind ["item";"branch";"group"]) | :? NoopElement -> false | _ -> true) then
                    invalidArg "children" "Use choice items or a custom editor, not both."
                fveChoiceList {
                    _id (id + "-choices"); _ariaLabel title
                    _searchable (ComponentElement.value "searchable" attributes |> Option.map ((=) "true") |> Option.defaultValue (choices.Length > 8))
                    _placeholder (ComponentElement.value "placeholder" attributes |> Option.defaultValue ("Search " + title))
                    if multiple then
                        _multiple true
                        _values values
                    else
                        for value in values do _value value
                    yield! selected
                    fveChoiceListContent { yield! items }
                }
        Field(name,title,values,summary,editor) :> HtmlElement

    let content attributes (children:HtmlElement list) =
        let id = ComponentElement.required "id" attributes
        let fields = children |> List.choose (function :? Field as field -> Some field | :? NoopElement -> None | _ -> invalidArg "children" "Expected fveFilterField.")
        ChoiceSelection.validateKeys (fun (field:Field) -> field.Name) fields
        let count = fields |> List.filter (fun field -> not field.Values.IsEmpty) |> List.length
        let key (field:Field) = id + "-" + ComponentHtml.optionToken field.Name
        let body = div {
            _id id; _data ("filter-content", string count); _class [Panel.stack; "text-sm"]
            for field in fields do
                input { _type "hidden"; _data ("committed", ""); _name field.Name; _value (String.concat "," field.Values); _disabled field.Values.IsEmpty }
            div {
                _id (id + "-groups"); _data ("groups", ""); _dataPreserveAttr "hidden"
                _tabindex -1; _class [Panel.stack; "outline-none"]
                if count > 0 then CollectionPanel.clearAll
                div {
                    _class [Panel.body; "py-1"]
                    for field in fields do
                        button {
                            _id (key field + "-trigger"); _type "button"; _ariaControls (key field); _data ("category", field.Name)
                            _class (ComponentHtml.classes [ComponentHtml.popupItemClasses; "fve-popup-item flex w-full cursor-pointer items-center gap-3 px-3 py-[var(--fve-control-padding-block)] text-left text-[length:var(--fve-control-font-size)] leading-[var(--fve-control-line-height)] font-normal"])
                            span { _class "shrink-0"; field.Title }
                            span { _class "ms-auto truncate"; field.Summary }
                            fveIcon { _name IconName.ChevronRight; _variant IconVariant.Mini }
                        }
                }
            }
            for field in fields do
                fieldset {
                    _id (key field); _hidden true; _disabled true; _dataPreserveAttr "hidden disabled"; _data ("editor", field.Name)
                    // Keep native fieldset disabling without its anonymous box blocking flex shrink.
                    _class "contents [&_fve-choice-list]:py-1 [&_fve-choice-list>input]:mx-2 [&_fve-choice-list>input]:w-auto"; _ariaLabel field.Title
                    div {
                        _class [Panel.toolbar; "font-medium"]
                        fveButton { _type "button"; _data ("back", ""); _ariaLabel "Back to filters"; _variant ButtonVariant.Ghost; _padding Padding.Uniform; fveIcon { _name IconName.ChevronLeft; _variant IconVariant.Mini } }
                        field.Title
                        if not field.Values.IsEmpty then fveButton { _type "button"; _data ("remove", ""); _variant ButtonVariant.Ghost; _class "ms-auto"; "Remove" }
                    }
                    field.Editor (key field)
                }
        }
        CollectionPanel.Content(count, body) :> HtmlElement

    let render attributes (children:HtmlElement list) =
        let id = ComponentElement.required "id" attributes
        let panel =
            match children with
            | [ (:? CollectionPanel.Content as part) ] -> part
            | _ -> content [_id (id + "-content")] children :?> CollectionPanel.Content
        CollectionPanel.render "fve-filter" attributes "Filter" IconName.Funnel "20rem" panel

/// <category>filter</category>
[<AutoOpen>]
module FilterDsl =
    let fveFilter = ComponentElementBuilder(Filter.render)
    let fveFilterContent = ComponentElementBuilder(Filter.content)
    /// A named filter with choice items or a custom editor.
    let fveFilterField = ComponentElementBuilder(Filter.field)
    let fveFilterItem = ComponentElementBuilder(Suggestions.item)
    let fveFilterGroup = ComponentElementBuilder(ChoiceList.group)
    let fveFilterParentItem = ComponentElementBuilder(ChoiceList.parentItem)
    /// Supply the label of a selected value outside the current results.
    let fveFilterSelectedItem = ComponentElementBuilder(Suggestions.selectedItem)
