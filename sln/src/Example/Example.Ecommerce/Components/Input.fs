namespace Example.Ecommerce.Components

open FSharp.ViewEngine
open type Html

/// <category>input</category>
[<RequireQualifiedAccess>]
type InputType = Text | Email | Telephone | Password | Number | Search | Url | Date | Time | DateTimeLocal

/// <category>input</category>
[<AutoOpen>]
module InputAttributes =
    type Html with
        static member _type(value:InputType) =
            Html._type (match value with InputType.Text -> "text" | InputType.Email -> "email" | InputType.Telephone -> "tel" | InputType.Password -> "password" | InputType.Number -> "number" | InputType.Search -> "search" | InputType.Url -> "url" | InputType.Date -> "date" | InputType.Time -> "time" | InputType.DateTimeLocal -> "datetime-local")

module internal Input =
    let render attributes (children:HtmlElement list) =
        let attributes = ComponentElement.attributes attributes
        let kind = ComponentElement.choice "type" "text" ["text"; "email"; "tel"; "password"; "number"; "search"; "url"; "date"; "time"; "datetime-local"] attributes
        match children with
        | [ :? SelectPart as popup ] when popup.Kind = "content" ->
            if MaskedValue.enabled attributes || not (List.contains kind ["text"; "search"; "email"; "tel"; "url"]) then
                invalidArg "attributes" "Suggestions require an unmasked text field."
            let id = ComponentElement.required "id" attributes |> TextField.stableId
            let owner = "fve-input-" + ComponentHtml.signalToken id
            let inputAttributes = ComponentHtml.safeAttributes ["filter"; "autocomplete"; "role"; "aria-autocomplete"; "aria-expanded"; "aria-controls"; "aria-activedescendant"; "masked"] attributes
            (Html.el "fve-input-suggestions") {
                _class (ComponentHtml.classes ["relative block min-w-0"; ComponentHtml.controlSizeClass (TextField.size attributes)])
                _attr("data-fve-select-field", owner)
                _attr("data-filter", if ComponentElement.value "filter" attributes = Some "false" then "false" else "true")
                TextField.renderInput kind (inputAttributes @ [ _role "combobox"; _attr("data-fve-select-trigger-control", ""); _autocomplete "off"; _data ("1p-ignore", "true"); _attr("aria-autocomplete", "list"); _ariaControls(owner + "-options"); _ariaExpanded false ])
                popup.RenderOwned(Some owner)
            }
        | _ :: _ -> invalidArg "children" "Input accepts one fveInputSuggestions child."
        | [] when not (MaskedValue.enabled attributes) ->
            TextField.renderInput kind (ComponentHtml.safeAttributes ["masked"] attributes)
        | [] ->
            if kind <> "text" && kind <> "password" then
                invalidArg "attributes" "Masked inputs support text and password types. Use inputmode for the keyboard layout."
            let id = ComponentElement.value "id" attributes
            (Html.el "fve-masked-value") {
                _data ("fve-masked-input", "")
                _class ("relative block min-w-0 " + ComponentHtml.controlSizeClass (TextField.size attributes))
                let inputAttributes = ComponentHtml.safeAttributes ["masked"; "type"] attributes |> ComponentHtml.outerSignals
                TextField.renderInput "password" (inputAttributes @ [_class "pe-10"])
                MaskedValue.action "toggle" "Show value" id "absolute end-1 top-1/2 -translate-y-1/2 max-h-[max(24px,calc(var(--fve-control-min-height)-4px))]"
            }

/// <category>input</category>
[<AutoOpen>]
module InputDsl =
    /// A native input. _masked true adds a Show/Hide control.
    let fveInput = ComponentElementBuilder(Input.render)
    /// Optional floating list. Give the content a stable ID when replacing it from the server.
    let fveInputSuggestions = ComponentElementBuilder(Suggestions.content)
    /// The value fills the field; a label or rich content can describe the suggestion.
    let fveInputSuggestion = ComponentElementBuilder(Suggestions.item)
    /// Provider attribution or supporting content outside the listbox.
    /// Context or attribution pinned above the scrolling suggestions.
    let fveInputSuggestionsHeader = ComponentElementBuilder(Suggestions.header)
    let fveInputSuggestionsFooter = ComponentElementBuilder(Suggestions.footer)
