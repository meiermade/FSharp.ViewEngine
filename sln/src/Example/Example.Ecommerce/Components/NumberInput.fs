namespace Example.Ecommerce.Components

open FSharp.ViewEngine
open type Html

module internal NumberInput =
    let render attributes children =
        ComponentContent.noChildren "fveNumberInput" children
        let number key =
            ComponentElement.value key attributes
            |> Option.bind (fun value ->
                match System.Double.TryParse(value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture) with
                | true, n -> Some n
                | _ -> None)
        let locked = TextField.flag "disabled" attributes || TextField.flag "readonly" attributes || ComponentElement.value "step" attributes = Some "any"
        let step (label:string) (icon:IconName) bound reached =
            let atLimit = Option.map2 reached (number "value") (number bound) |> Option.defaultValue false
            fveButton {
                _type "button"
                _ariaLabel label
                _disabled (locked || atLimit)
                _variant ButtonVariant.Outline
                _padding Padding.Uniform
                _class "focus-visible:ring-inset focus-visible:ring-offset-0!"
                fveIcon { _name icon; _variant IconVariant.Mini }
            }
        (Html.el "fve-number-input") {
            _class "inline-flex min-w-0 max-w-full align-middle"
            fveButtonGroup {
                _ariaLabel (ComponentElement.value "aria-label" attributes |> Option.defaultValue "Number input")
                _class ("w-36 p-0! overflow-visible! " + ComponentHtml.controlSizeClass (TextField.size attributes))
                step "Decrease" IconName.Minus "min" (<=)
                fveInput {
                    _type InputType.Number
                    _data ("fve-group-control", "outline")
                    _class "flex-1! px-1! text-center tabular-nums focus-visible:-outline-offset-2! appearance-none [&::-webkit-inner-spin-button]:appearance-none [&::-webkit-outer-spin-button]:appearance-none"
                    for item in ComponentHtml.safeAttributes ["type"; "masked"; "size"] attributes do item
                }
                step "Increase" IconName.Plus "max" (>=)
            }
        }

/// <category>number-input</category>
[<AutoOpen>]
module NumberInputDsl =
    /// Native numeric field with decrement and increment controls. Use min, max and a positive step.
    let fveNumberInput = ComponentElementBuilder(NumberInput.render)
