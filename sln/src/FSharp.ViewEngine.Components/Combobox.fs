namespace FSharp.ViewEngine.Components

open FSharp.ViewEngine
open type Html

module internal Combobox =
    let option attributes (children: HtmlElement list) =
        let value = ComponentElement.required "value" attributes
        button {
            _type "button"; _role "option"; _tabindex -1; _ariaSelected false
            _value value
            _class (ComponentHtml.classes [ComponentHtml.popupItemClasses; "fve-popup-item block w-full px-3 py-2 text-left text-sm text-[var(--fve-text)] [overflow-wrap:anywhere]"])
            for attr in ComponentHtml.safeAttributes ["role"; "type"; "tabindex"; "aria-selected"; "value"] attributes do attr
            if List.isEmpty children then Html.text value else for child in children do child
        }

    let render attributes (children: HtmlElement list) =
        let id = ComponentElement.required "id" attributes |> TextField.stableId
        let anchor = "--fve-combobox-" + ComponentHtml.optionToken id
        (Html.el "fve-combobox") {
            _class "relative block min-w-0"
            fveInput {
                _id id; _role "combobox"; _autocomplete "off"
                _ariaControls (id + "-options"); _ariaExpanded false; _attr ("aria-autocomplete", "list")
                _style ("anchor-name:" + anchor)
                for attr in ComponentHtml.safeAttributes ["id"; "role"; "type"; "autocomplete"; "masked"; "aria-controls"; "aria-expanded"; "aria-autocomplete"; "style"] attributes do attr
            }
            div {
                _popover "auto"
                _class (ComponentHtml.classes [ComponentHtml.popupClasses; "fve-popup fixed z-30 max-h-60 overflow-y-auto rounded-[var(--fve-radius-control)] py-1"])
                _style $"inset:auto;margin:0.25rem 0;position-anchor:{anchor};position-area:block-end span-inline-end;position-try-fallbacks:flip-block;width:anchor-size(width)"
                div {
                    _id (id + "-options"); _role "listbox"; _ariaLabelledby id
                    for child in children do child
                }
            }
        }

/// <category>combobox</category>
[<AutoOpen>]
module ComboboxDsl =
    /// An editable text input with local or server-rendered suggestions. Supply a stable _id.
    let fveCombobox = ComponentElementBuilder(Combobox.render)
    /// A suggestion. _value supplies the input text; children optionally customize the label.
    let fveComboboxOption = ComponentElementBuilder(Combobox.option)
