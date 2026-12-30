namespace FSharp.ViewEngine.Components

/// <category>select</category>
[<AutoOpen>]
module SelectDsl =
    /// Use _value for a single choice or _multiple true and _values for repeated form values.
    let fveSelect = ComponentElementBuilder(ChoiceList.root false)
    /// Supply an fveButton or an attribute-forwarding control instead of the default selection summary.
    let fveSelectTrigger = ComponentTriggerBuilder(fun attrs children -> ChoiceList.Trigger(attrs,children) :> FSharp.ViewEngine.HtmlElement)
    let fveSelectContent = ComponentElementBuilder(ChoiceList.content false)
    let fveSelectItem = ComponentElementBuilder(Suggestions.item)
    let fveSelectGroup = ComponentElementBuilder(ChoiceList.group)
    let fveSelectParentItem = ComponentElementBuilder(ChoiceList.parentItem)
    /// Supply the label of a selected value outside the current results.
    let fveSelectSelectedItem = ComponentElementBuilder(Suggestions.selectedItem)
    let fveSelectHeader = ComponentElementBuilder(Suggestions.header)
    let fveSelectFooter = ComponentElementBuilder(Suggestions.footer)
