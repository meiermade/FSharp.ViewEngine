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
        let help = "Moves the item out of active lists."
        fveButton {
            _ariaDescription help
            _tooltip help
            "Archive"
        }

    let bottomTooltip =
        button {
            _type "button"
            _class "rounded-md border px-3 py-2 text-sm"
            _tooltip "Moves the item out of active lists."
            _tooltipSide TooltipSide.Bottom
            _tooltipDelay 150
            "Archive"
        }

    let iconTooltip =
        fveButton {
            _ariaLabel "Delete draft"
            _tooltip "Delete draft"
            fveIcon { _name IconName.Trash; _variant IconVariant.Mini }
        }

    let linkTooltip =
        fveLink {
            _href "/components/choice-list"
            _tooltip "Explore inline single and multiple selection."
            "Choice list"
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
        let reason = "Add a delivery address to check out."
        fveButton {
            _type "submit"
            _disabled true
            _ariaDescription reason
            _tooltip reason
            "Checkout"
        }

    let deliveryOptions =
        let reason = "Express delivery is unavailable in your area."
        let pickup = "Collect from the store tomorrow."
        fveToggleGroup {
            _id "delivery"
            _name "delivery"
            _ariaLabel "Delivery"
            _value "standard"
            fveToggleGroupItem { _value "standard"; "Standard" }
            fveToggleGroupItem { _value "express"; _disabled true; _ariaDescription reason; _tooltip reason; "Express" }
            fveToggleGroupItem { _value "pickup"; _ariaDescription pickup; _tooltip pickup; "Pickup" }
        }

    let giftOptions =
        let reason = "Gift wrap is out of stock."
        fveMultiToggleGroup {
            _id "extras"
            _name "extras"
            _ariaLabel "Gift options"
            fveToggleGroupItem { _value "note"; _tooltip "Include a handwritten message."; "Note" }
            fveToggleGroupItem { _value "wrap"; _disabled true; _ariaDescription reason; _tooltip reason; "Wrap" }
        }

    let examples () =
            [ sample "tooltip" "Default" [ "basicTooltip" ] (centered basicTooltip)
              sample "tooltip-icon" "Icon button" [ "iconTooltip" ] (centered iconTooltip)
              |> note (p { "Use _ariaLabel to name the icon button. The tooltip does not supply an accessible name." })
              sample "tooltip-link" "Link" [ "linkTooltip" ] (centered linkTooltip)
              sample "tooltip-disabled" "Disabled button" [ "disabledCheckout" ] (centered disabledCheckout)
              |> note (p { "Hover, tab to the disabled control or tap it to learn why it’s unavailable." })
              sample "tooltip-delivery" "Single choice" [ "deliveryOptions" ] (centered deliveryOptions)
              sample "tooltip-extras" "Multiple choices" [ "giftOptions" ] (centered giftOptions)
              sample "tooltip-described" "Existing description" [ "describedTooltip" ] (centered describedTooltip)
              sample "tooltip-bottom" "Placement and delay" [ "bottomTooltip" ] (centered bottomTooltip)
              |> note (p { "The first hover waits 400 ms by default. Keyboard focus shows the tooltip immediately. The preferred side can flip near a screen edge." }) ]


    let private galleryContent : Content =
        { description = "Use _tooltip for a visual hint on hover or focus. It does not change the accessible name or description. Use _ariaDescription for supplementary text or _ariaDescribedby to reference visible guidance. Keep essential instructions visible."
          usage = []
          sections = []
          apiCategory = Some "tooltip" }

    let tooltipPage = gallery tooltipRegistration galleryContent (examples ())
