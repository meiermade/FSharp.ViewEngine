namespace Docs.ComponentPages.Button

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
open Docs.Common.SharedExamples
open Docs.Common.Gallery

open Docs.Common.Registration

module View =
    let buttonRegistration =
        registration "components-button" "/components/button" "Button" "Button"

    let pendingSyncButton =
        fveButton {
            _color Color.Primary
            _variant ButtonVariant.Solid
            _dataIndicator ("_sync_pending", ["root"])
            _dataOn ("click", "@get('/components/button/settled', {filterSignals: {exclude: /.*/}, retry: 'never'})")
            "Sync"
        }

    let disabledDeleteButton =
        fveButton {
            _color Color.Error
            _variant ButtonVariant.Solid
            _disabled true
            "Delete"
        }

    let plusIcon = fveIcon { _name IconName.Plus; _variant IconVariant.Micro }


    let removeIcon = fveIcon { _name IconName.Trash; _variant IconVariant.Micro }

    let createIconOnlyButton =
        fveButton {
            _color Color.Primary
            _variant ButtonVariant.Solid
            _padding Padding.Uniform
            _ariaLabel "Create"
            plusIcon
        }

    let refreshingIconOnlyButton =
        fveButton {
            _variant ButtonVariant.Ghost
            _ariaLabel "Refresh"
            _dataIndicator ("_refresh_pending", ["root"])
            _dataOn ("click", "@get('/components/button/settled', {filterSignals: {exclude: /.*/}, retry: 'never'})")
            refreshIcon
        }

    let disabledRemoveIconOnlyButton =
        fveButton {
            _color Color.Error
            _variant ButtonVariant.Solid
            _ariaLabel "Remove"
            _disabled true
            removeIcon
        }

    let uniformPaddingButtons =
        form {
            _method "get"
            _action "/components/button"
            _dataOn ("submit", "@get(el.action, {contentType:'form', retry:'never'})")
            input { _type "hidden"; _name "fixtures"; _value "1" }
            _class "flex flex-wrap items-center justify-center gap-4"
            for size, label in [ Size.ExtraSmall, "Extra small"; Size.Small, "Small"; Size.Medium, "Medium"; Size.Large, "Large"; Size.ExtraLarge, "Extra large" ] do
                for kind in [ "button"; "submit"; "reset" ] do
                    fveButton {
                        _type kind
                        _size size
                        _padding Padding.Uniform
                        _ariaLabel (label + " " + kind)
                        refreshIcon
                    }
        }

    let backIcon = fveIcon { _name IconName.ChevronLeft; _variant IconVariant.Micro }

    let basicButton =
        fveButton {
            _dataIndicator ("_basic_sync_pending", ["root"])
            _dataOn ("click", "@get('/components/button/settled', {filterSignals: {exclude: /.*/}, retry: 'never'})")
            "Sync"
        }

    let buttonSizeExamples =
        div {
            _class "flex min-w-0 flex-wrap items-end justify-center gap-6"
            for size, label in
                [ Size.ExtraSmall, "Extra small"
                  Size.Small, "Small"
                  Size.Medium, "Medium"
                  Size.Large, "Large"
                  Size.ExtraLarge, "Extra large" ] do
                div {
                    _class "flex flex-col items-center gap-3"
                    fveButton {
                        _size size; _color Color.Primary; _variant ButtonVariant.Solid
                        label
                    }
                    fveButton {
                        _size size; _variant ButtonVariant.Outline
                        _ariaLabel (label + " refresh")
                        refreshIcon
                    }
                }
        }

    let buttonColorExamples =
        div {
            _class "flex flex-wrap items-center justify-center gap-3"

            for label, palette in
                [ "Primary", Color.Primary
                  "Secondary", Color.Secondary
                  "Success", Color.Success
                  "Warning", Color.Warning
                  "Error", Color.Error
                  "Info", Color.Info
                  "Neutral", Color.Neutral ] do
                fveButton {
                    _color palette
                    _variant ButtonVariant.Solid
                    label
                }
        }

    let buttonVariantExamples =
        div {
            _class "flex flex-wrap items-center justify-center gap-3"

            for label, treatment in
                [ "Solid", ButtonVariant.Solid
                  "Soft", ButtonVariant.Soft
                  "Outline", ButtonVariant.Outline
                  "Ghost", ButtonVariant.Ghost ] do
                fveButton {
                    _color Color.Primary
                    _variant treatment
                    label
                }
        }

    let actionColors =
        [ Color.Primary, "Primary"; Color.Secondary, "Secondary"; Color.Success, "Success"
          Color.Warning, "Warning"; Color.Error, "Error"; Color.Info, "Info"; Color.Neutral, "Neutral" ]

    let actionPaletteGrid (rows: (string * HtmlElement list) list) =
        div {
            _class "grid min-w-0 w-full gap-6"
            for label, controls in rows do
                div {
                    _data("action-variant", label.ToLowerInvariant())
                    _class "grid min-w-0 gap-3"
                    h3 { _class "text-sm font-semibold"; label }
                    div { _class "flex min-w-0 flex-wrap items-center gap-3"; yield! controls }
                }
        }

    let buttonPaletteExamples =
        [ for variant, treatment in [ "Solid", ButtonVariant.Solid; "Soft", ButtonVariant.Soft; "Outline", ButtonVariant.Outline; "Ghost", ButtonVariant.Ghost ] do
              variant,
              [ for color, label in actionColors do
                    fveButton {
                        _variant treatment; _color color
                        _ariaLabel (variant + " " + label)
                        _data("action-color", label.ToLowerInvariant())
                        label
                    } ] ]
        |> actionPaletteGrid

    let customButtonPalette: ColorPalette =
        { light =
            { solid = "#9a3412"
              solidHover = "#7c2d12"
              solidActive = "#431407"
              onSolid = "#ffffff"
              soft = "#fff7ed"
              softHover = "#ffedd5"
              softActive = "#fed7aa"
              text = "#9a3412"
              border = "#9a3412"
              focus = "#9a3412" }
          dark =
            { solid = "#fdba74"
              solidHover = "#fed7aa"
              solidActive = "#ffedd5"
              onSolid = "#431407"
              soft = "#431407"
              softHover = "#5c2209"
              softActive = "#7c2d12"
              text = "#ffedd5"
              border = "#fdba74"
              focus = "#fdba74" } }

    let customPaletteButtons =
        div {
            _class "flex flex-wrap items-center justify-center gap-3"

            for label, treatment in
                [ "Solid", ButtonVariant.Solid
                  "Soft", ButtonVariant.Soft
                  "Outline", ButtonVariant.Outline
                  "Ghost", ButtonVariant.Ghost ] do
                fveButton {
                    _color Color.Custom
                    _palette customButtonPalette
                    _variant treatment
                    label
                }
        }

    let pendingErrorButton =
        fveButton {
            _color Color.Error
            _variant ButtonVariant.Solid
            _dataIndicator ("_delete_pending", ["root"])
            _dataOn ("click", "@get('/components/button/settled', {filterSignals: {exclude: /.*/}, retry: 'never'})")
            "Delete"
        }

    let iconOnlyButtonVariantExamples =
        div {
            _class "flex flex-wrap items-center justify-center gap-3"
            createIconOnlyButton

            for label, treatment in
                [ "Solid", ButtonVariant.Solid
                  "Soft", ButtonVariant.Soft
                  "Outline", ButtonVariant.Outline
                  "Ghost", ButtonVariant.Ghost ] do
                fveButton {
                    _padding Padding.Uniform
                    _color Color.Secondary
                    _variant treatment
                    _ariaLabel (label + " refresh")
                    refreshIcon
                }
        }

    let buttonContentExamples =
        let continueIcon = fveIcon { _name IconName.ChevronRight; _variant IconVariant.Micro }

        div {
            _class "flex flex-wrap items-center justify-center gap-3"

            fveButton {
                plusIcon
                "New branch"
            }

            fveButton {
                "Continue"
                continueIcon
            }

        }

    let formActions =
        form {
            _method "get"
            _action "/components/icon"
            _dataOn ("submit", "@get(el.action, {contentType:'form', retry:'never'})")
            _class "flex flex-wrap items-end justify-center gap-3"
            div {
                _class "grid gap-2"
                label { _for "icon-query"; _class "text-sm font-medium"; "Icon name" }
                fveInput { _id "icon-query"; _name "search"; _value "Arrow" }
            }
            fveButton { _type "submit"; _variant ButtonVariant.Solid; _color Color.Primary; "Search" }
            fveButton { _type "reset"; _variant ButtonVariant.Ghost; "Reset" }
        }

    let pendingButtons =
        div {
            _class "flex flex-wrap items-center justify-center gap-3"
            pendingSyncButton
            pendingErrorButton
            refreshingIconOnlyButton
        }

    let disabledButtons =
        div {
            _class "flex flex-wrap items-center justify-center gap-3"
            disabledDeleteButton
            disabledRemoveIconOnlyButton
        }

    let examples () =
            [ sample "button-basic" "Default" [ "basicButton" ] (centered basicButton)
              sample "button-sizes" "Sizes" [ "refreshIcon"; "buttonSizeExamples" ] (centered buttonSizeExamples)
              |> note (p { "Medium is the default at 32px. Sizes range from 24px to 40px." })
              sample "button-colors" "Colors" [ "buttonColorExamples" ] (centered buttonColorExamples)
              sample "button-variants" "Variants" [ "buttonVariantExamples" ] (centered buttonVariantExamples)
              sample "button-content" "With icons" [ "plusIcon"; "buttonContentExamples" ] (centered buttonContentExamples)
              sample "button-icon-variants" "Icon only" [ "plusIcon"; "refreshIcon"; "createIconOnlyButton"; "iconOnlyButtonVariantExamples" ] (centered iconOnlyButtonVariantExamples)
              |> note (p { "Use "; Html.code { "Padding.Uniform" }; " for a square button and "; Html.code { "_ariaLabel" }; " for its accessible name." })
              sample "button-disabled" "Disabled" [ "removeIcon"; "disabledDeleteButton"; "disabledRemoveIconOnlyButton"; "disabledButtons" ] (centered disabledButtons)
              sample "button-pending" "Pending" [ "refreshIcon"; "pendingSyncButton"; "pendingErrorButton"; "refreshingIconOnlyButton"; "pendingButtons" ] (centered pendingButtons)
              |> note (p { "Use "; Html.code { "_dataIndicator" }; " to show a loading state while the request is pending." })
              sample "button-form" "Form actions" [ "formActions" ] (centered formActions)
              sample "button-custom" "Custom palette" [ "customButtonPalette"; "customPaletteButtons" ] (centered customPaletteButtons)
              sample "button-row-actions" "Row actions"
                  [ "RowActionAccount"; "rowActionAccounts"; "moreActionsIcon"; "rowActionMenu"; "rowActionButtons" ]
                  (connectedGallerySurface (div { _class "p-3 sm:p-6"; rowActionButtons }))
              |> note (p { "Include the record name in the action button’s accessible label." }) ]


    let private galleryContent : Content =
        { description = "Run an action or submit a form."
          usage = []
          sections = [
              titledSection "server-actions" "Server actions"
                  [ p {
                        "Buttons run actions. Return a patch without changing the URL for an in-page update. If the action commits a shareable state, see "
                        fveLink { _href "/guides/giraffe#history"; _underline LinkUnderline.Always; "Server-owned navigation in Giraffe" }
                        "."
                    } ]
              titledSection "accessibility" "Labels and focus"
                  [ p { "Give icon-only buttons an "; Html.code { "_ariaLabel" }; "." } ]
          ]
          apiCategory = Some "button" }

    let buttonPage = gallery buttonRegistration galleryContent (examples ())

    let buttonFixturePage =
        gallery buttonRegistration galleryContent
            (examples () @
                [ sample "button-padding" "Uniform padding" [ "refreshIcon"; "uniformPaddingButtons" ] (centered uniformPaddingButtons)
                  sample "button-color-variants" "All color variants" [ "actionColors"; "actionPaletteGrid"; "buttonPaletteExamples" ] (centered buttonPaletteExamples) ])
