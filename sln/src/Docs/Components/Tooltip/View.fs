namespace Docs.ComponentPages.Tooltip

open System
open Docs.Common
open Giraffe
open Microsoft.Extensions.DependencyInjection
open StarFederation.Datastar
open StarFederation.Datastar.DependencyInjection
open FSharp.ViewEngine
open FSharp.ViewEngine.Components
open FSharp.ViewEngine.Components.Templates
open type Html
open type Svg
open type Datastar
open Docs.Common.SamplesExamples
open Docs.Common.Gallery

open Docs.Common.Registration

module View =
    let tooltipRegistration =
        registration "components-tooltip" "/components/tooltip" "Tooltip" "Tooltip"

    let basicTooltip =
        fveTooltip {
            _id "archive-tooltip"
            _description "Moves the item out of active lists."

            fveButton {
                _ariaDescribedby "archive-tooltip-content"
                "Archive"
            }
        }

    let bottomTooltip =
        fveTooltip {
            _id "bottom-placement-tooltip"
            _description "Moves the item out of active lists."
            _delay 150
            _side TooltipSide.Bottom

            fveButton {
                _variant ButtonVariant.Outline
                _ariaDescribedby ("bottom-placement-tooltip" + "-content")
                "Archive"
            }
        }

    let describedTooltip =
        div {
            _class "grid gap-3"

            p {
                _id "archive-description"
                _class "text-sm text-[var(--fve-muted-text)]"
                "Archived items remain searchable."
            }

            fveButton {
                _ariaDescribedby "archive-description"
                _tooltip "Moves the item out of active lists."
                "Archive"
            }
        }

    let disabledCheckout =
        fveButton {
            _type "submit"
            _disabled true
            _tooltip "Add a delivery address to check out."
            "Checkout"
        }

    let deliveryOptions =
        fveToggleGroup {
            _id "delivery"
            _name "delivery"
            _ariaLabel "Delivery"
            _value "standard"
            fveToggleGroupItem { _value "standard"; "Standard" }
            fveToggleGroupItem { _value "express"; _disabled true; _tooltip "Express delivery is unavailable in your area."; "Express" }
            fveToggleGroupItem { _value "pickup"; _tooltip "Collect from the store tomorrow."; "Pickup" }
        }

    let giftOptions =
        fveMultiToggleGroup {
            _id "extras"
            _name "extras"
            _ariaLabel "Gift options"
            fveToggleGroupItem { _value "note"; _tooltip "Include a handwritten message."; "Note" }
            fveToggleGroupItem { _value "wrap"; _disabled true; _tooltip "Gift wrap is out of stock."; "Wrap" }
        }

    let examples () =
            [ sample "tooltip" "Default" [ "basicTooltip" ] (centered basicTooltip)
              sample "tooltip-disabled" "Disabled button" [ "disabledCheckout" ] (centered disabledCheckout)
              sample "tooltip-delivery" "Single choice" [ "deliveryOptions" ] (centered deliveryOptions)
              sample "tooltip-extras" "Multiple choices" [ "giftOptions" ] (centered giftOptions)
              sample "tooltip-described" "Existing description" [ "describedTooltip" ] (centered describedTooltip)
              sample "tooltip-bottom" "Bottom placement" [ "bottomTooltip" ] (centered bottomTooltip) ]


    let private galleryContent : Content =
        { description = "Add _tooltip to a button or toggle item. Hover, focus or tap a disabled control to learn why it’s unavailable. For other triggers, placement or delay, use fveTooltip and add its ID plus -content to aria-describedby."
          usage = []
          sections = []
          apiCategory = Some "tooltip" }

    let tooltipPage = gallery tooltipRegistration galleryContent (examples ())
