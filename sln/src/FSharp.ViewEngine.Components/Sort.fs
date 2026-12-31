namespace FSharp.ViewEngine.Components

open FSharp.ViewEngine
open type Html

module internal Sort =
    type Field(key:string, label:string, directions:string*string) =
        inherit HtmlElement()
        member _.Key = key
        member _.Label = label
        member _.Directions = directions
        override _.Render(_) = invalidOp "Use fveSortField inside fveSortContent."

    let field attrs (children:HtmlElement list) =
        let key = ComponentElement.required "name" attrs
        if key.Contains ',' || not children.IsEmpty then invalidArg "children" "Use a field name without commas and a label."
        let directions =
            match ComponentElement.choice "type" "text" ["text";"number";"date"] attrs with
            | "number" -> "Low to high", "High to low"
            | "date" -> "Oldest first", "Newest first"
            | _ -> "A to Z", "Z to A"
        Field(key, ComponentElement.required "label" attrs, directions) :> HtmlElement

    let content attrs (children:HtmlElement list) =
        let id = ComponentElement.required "id" attrs
        let name = ComponentElement.value "name" attrs |> Option.defaultValue "sort"
        let fields = children |> List.choose (function :? Field as field -> Some field | :? NoopElement -> None | _ -> invalidArg "children" "Expected fveSortField.")
        let keys = fields |> List.map _.Key
        if fields.IsEmpty || keys.Length <> (List.distinct keys).Length then invalidArg "children" "Provide unique sort fields."
        let rules =
            (ComponentElement.value "value" attrs |> Option.defaultValue "").Split(',')
            |> Array.choose (fun token ->
                fields |> List.tryPick (fun field ->
                    if token = field.Key + "-asc" then Some(field, "asc")
                    elif token = field.Key + "-desc" then Some(field, "desc")
                    else None))
            |> Array.distinctBy (fun (field,_) -> field.Key)
        let serialized = rules |> Array.map (fun (field,order) -> field.Key + "-" + order) |> String.concat ","
        let choices current =
            fveSelectContent {
                for field in fields do
                    if current = Some field.Key || not (rules |> Array.exists (fun (f,_) -> f.Key = field.Key)) then
                        fveSelectItem { _value field.Key; _label field.Label }
            }
        let editor = div {
            _class [Panel.body; "@container/sort grid gap-2 py-2"]
            for field,order in rules do
                let rowId = id + "-" + ComponentHtml.optionToken field.Key
                div {
                    _id rowId; _data ("rule", field.Key)
                    _class [
                        "mx-2 grid min-w-0 grid-cols-[auto_minmax(0,1fr)_auto] items-center gap-1.5 rounded-md data-[over]:outline-2 data-[over]:outline-[var(--fve-brand-ring)]"
                        "@min-[23rem]/sort:flex [&>fve-select]:flex-1 @min-[16rem]/sort:[&>fve-select]:col-start-2"
                        "@max-[16rem]/sort:[&>fve-select]:col-span-full @max-[16rem]/sort:[&_[data-fve-select-label]]:whitespace-normal @max-[16rem]/sort:[&_[data-fve-select-label]]:wrap-anywhere" ]
                    if rules.Length > 1 then
                        fveButton {
                            _variant ButtonVariant.Ghost; _padding Padding.Uniform
                            _type "button"; _draggable true; _data ("move", ""); _ariaLabel ("Move " + field.Label)
                            _ariaKeyshortcuts "ArrowUp ArrowDown"
                            _tooltip "Drag or use the up and down arrows"
                            _class "col-start-1 row-start-1 @min-[16rem]/sort:row-end-3 shrink-0 cursor-grab touch-none"
                            fveIcon { _name IconName.Bars3; _variant IconVariant.Mini }
                        }
                    fveSelect {
                        _id (rowId + "-field"); _ariaLabel ("Field: " + field.Label); _data ("field", "")
                        _value field.Key; _position SelectPosition.TriggerStart
                        choices (Some field.Key)
                    }
                    fveSelect {
                        _id (rowId + "-direction"); _ariaLabel ("Direction: " + field.Label); _data ("direction", "")
                        _value order; _position SelectPosition.TriggerEnd
                        fveSelectContent {
                            fveSelectItem { _value "asc"; _label (fst field.Directions) }
                            fveSelectItem { _value "desc"; _label (snd field.Directions) }
                        }
                    }
                    fveButton {
                        _class "col-start-3 row-start-1 @min-[16rem]/sort:row-end-3"
                        _type "button"; _ariaLabel ("Remove " + field.Label); _data ("remove", ""); _padding Padding.Uniform
                        fveIcon { _name IconName.XMark; _variant IconVariant.Mini }
                    }
                }
            if rules.Length < fields.Length then
                div {
                    _class "px-2"
                    fveSelect {
                        _id (id + "-add-" + string rules.Length); _ariaLabel "Add sort"; _data ("add", "")
                        _searchable true; _position SelectPosition.TriggerStart
                        fveSelectTrigger {
                            fveButton {
                                _variant ButtonVariant.Ghost; _class "w-full justify-start!"
                                fveIcon { _name IconName.Plus; _variant IconVariant.Mini }
                                "Add sort"
                            }
                        }
                        choices None
                    }
                }
        }
        let body = div {
            _id id; _data ("sort-content", serialized); _class [Panel.stack; "text-sm"]
            input { _type "hidden"; _name name; _value serialized; _disabled (rules.Length = 0); _data ("rules", "") }
            if rules.Length > 0 then CollectionPanel.clearAll
            editor
        }
        CollectionPanel.Content(rules.Length, body) :> HtmlElement

    let render attrs (children:HtmlElement list) =
        match children with
        | [ (:? CollectionPanel.Content as panel) ] -> CollectionPanel.render "fve-sort" attrs "Sort" IconName.ArrowsUpDown "24rem" panel
        | _ -> invalidArg "children" "Provide one fveSortContent."

/// <category>sort</category>
[<AutoOpen>]
module SortDsl =
    let fveSort = ComponentElementBuilder(Sort.render)
    /// _value is a comma-separated list of field-asc or field-desc tokens in priority order.
    let fveSortContent = ComponentElementBuilder(Sort.content)
    /// Use _type "text", "date" or "number" to choose direction labels.
    let fveSortField = ComponentElementBuilder(Sort.field)
