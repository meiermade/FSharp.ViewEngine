namespace Docs.ComponentPages.Link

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
open Docs.ComponentPages.Button.View
open Docs.Common.SamplesExamples
open Docs.Common.Gallery

open Docs.Common.Registration

module View =
    let linkRegistration =
        registration "components-link" "/components/link" "Link" "Link"

    let basicLink =
        fveLink {
            _href "/components"
            "Read documentation"
        }

    let textUnderlineExamples =
        div {
            _class "flex flex-wrap items-center justify-center gap-3"
            fveLink {
                _href "#"
                _underline LinkUnderline.Always
                "Always underlined"
            }
            fveLink {
                _href "#"
                "Underline on interaction (default)"
            }
        }

    let linkVariantExamples =
        div {
            _class "flex flex-wrap items-center justify-center gap-3"

            for label, treatment in
                [ "Text", LinkVariant.Text
                  "Solid", LinkVariant.Solid
                  "Soft", LinkVariant.Soft
                  "Outline", LinkVariant.Outline
                  "Ghost", LinkVariant.Ghost ] do
                fveLink {
                    _variant treatment
                    _href "#"
                    label
                }
        }

    let linkColorExamples =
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
                fveLink {
                    _color palette
                    _href "#"
                    label
                }
        }

    let linkSizeExamples =
        div {
            _class "flex flex-wrap items-center justify-center gap-3"

            for label, size in [ "Extra small", Size.ExtraSmall; "Small", Size.Small; "Medium", Size.Medium; "Large", Size.Large; "Extra large", Size.ExtraLarge ] do
                fveLink {
                    _variant LinkVariant.Solid
                    _size size
                    _href "#"
                    label
                }
        }

    let plainLink =
        fveNotice {
            _label "Inherited presentation"
            _color Color.Info
            _variant NoticeVariant.Solid
            fveLink {
                _href "/components/notice"
                _variant LinkVariant.Plain
                _class "underline"
                "Read notice documentation"
            }
        }

    let linkIconVariants =
        div {
            _class "flex flex-wrap items-center justify-center gap-6"
            for label, variant in [ "Text", LinkVariant.Text; "Solid", LinkVariant.Solid; "Soft", LinkVariant.Soft; "Outline", LinkVariant.Outline; "Ghost", LinkVariant.Ghost ] do
                div {
                    _class "grid justify-items-center gap-3"
                    fveLink {
                        _href "#"
                        _variant variant; _color Color.Neutral; _size Size.Medium
                        if variant <> LinkVariant.Text then _padding Padding.Uniform
                        _ariaLabel (label + " settings")
                        fveIcon { _name IconName.Cog6Tooth; _variant IconVariant.Mini }
                    }
                    span { _class "text-sm"; label }
                }
        }

    let linkIconSizes =
        div {
            _class "flex flex-wrap items-center justify-center gap-6"
            for size, label in [ Size.ExtraSmall, "Extra small"; Size.Small, "Small"; Size.Medium, "Medium"; Size.Large, "Large"; Size.ExtraLarge, "Extra large" ] do
                div {
                    _class "grid justify-items-center gap-3"
                    fveLink {
                        _href "#"; _variant LinkVariant.Outline; _size size
                        _ariaLabel (label + " settings")
                        fveIcon { _name IconName.Cog6Tooth; _variant IconVariant.Micro }
                    }
                    span { _class "text-sm"; label }
                }
        }

    let uniformPaddingLinks =
        div {
            _class "flex flex-wrap items-center justify-center gap-4"
            for size, label in [ Size.ExtraSmall, "Extra small"; Size.Small, "Small"; Size.Medium, "Medium"; Size.Large, "Large"; Size.ExtraLarge, "Extra large" ] do
                for variant, treatment in [ "Outline", LinkVariant.Outline; "Ghost", LinkVariant.Ghost ] do
                    fveLink {
                        _href "#"
                        _variant treatment
                        _size size
                        _padding Padding.Uniform
                        _ariaLabel (label + " " + variant + " settings")
                        fveIcon { _name IconName.Cog6Tooth; _size Size.Small }
                    }
        }

    let newTabLink =
        fveLink {
            _variant LinkVariant.Outline
            _href "/components"
            _target "_blank"
            _rel "noopener"
            "Open components in a new tab"
        }

    let navigationModes =
        div {
            _class "flex flex-wrap items-center justify-center gap-3"
            fveLink { _href "/components/input"; "Navigate in place" }
            fveLink { _href "/components/button"; "Open Button docs" }
            fveLink { _href "/components"; _native true; "Load a new page" }
            newTabLink
        }

    let linkPaletteExamples =
        [ for variant, treatment in [ "Text", LinkVariant.Text; "Solid", LinkVariant.Solid; "Soft", LinkVariant.Soft; "Outline", LinkVariant.Outline; "Ghost", LinkVariant.Ghost ] do
              variant,
              [ for color, label in actionColors do
                    fveLink {
                        _href "#"
                        _variant treatment; _color color
                        _ariaLabel (variant + " " + label)
                        _data("action-color", label.ToLowerInvariant())
                        label
                    } ] ]
        |> actionPaletteGrid

    let examples () =
            [ sample "link-basic" "Default" [ "basicLink" ] (connectedCentered basicLink)
              sample "link-underline" "Text underline" [ "textUnderlineExamples" ] (centered textUnderlineExamples)
              |> note (p { "Use "; Html.code { "_underline LinkUnderline.Always" }; " for links in prose." })
              sample "link-plain" "Inherited styles" [ "plainLink" ] (connectedCentered plainLink)
              |> note (p { "Use "; Html.code { "Plain" }; " to inherit the surrounding text style." })
              sample "link-sizes" "Sizes" [ "linkSizeExamples" ] (centered linkSizeExamples)
              sample "link-colors" "Colors" [ "linkColorExamples" ] (centered linkColorExamples)
              sample "link-variants" "Variants" [ "linkVariantExamples" ] (centered linkVariantExamples)
              sample "link-icon-variants" "Icon only" [ "linkIconVariants" ] (centered linkIconVariants)
              |> note (p { "Give icon-only links an "; Html.code { "_ariaLabel" }; "." })
              sample "link-navigation" "Navigation modes" [ "newTabLink"; "navigationModes" ] (connectedCentered navigationModes) ]


    let private galleryContent : Content =
        { description = "Navigate to a page, a section or an external site."
          usage = [ p { Html.code { "fveLink" }; " uses Datastar for internal navigation. Set "; Html.code { "_native true" }; " for a full page load." } ]
          sections = [
              titledSection "page-navigation" "Server responses"
                  [ p {
                        "Link doesn’t change the URL itself. The server decides what to patch and whether to update history. See "
                        fveLink { _href "/guides/giraffe#history"; _underline LinkUnderline.Always; "Server-owned navigation in Giraffe" }
                        " for pushUrl and Back/Forward."
                    } ]
          ]
          apiCategory = Some "link" }

    let linkPage = gallery linkRegistration galleryContent (examples ())

    let linkFixturePage =
        gallery linkRegistration galleryContent
            (examples () @
                [ sample "link-padding" "Uniform padding" [ "uniformPaddingLinks" ] (centered uniformPaddingLinks)
                  sample "link-color-variants" "All color variants" [ "actionColors"; "actionPaletteGrid"; "linkPaletteExamples" ] (centered linkPaletteExamples)
                  sample "link-icon-sizes" "Icon sizes" [ "linkIconSizes" ] (centered linkIconSizes) ])
