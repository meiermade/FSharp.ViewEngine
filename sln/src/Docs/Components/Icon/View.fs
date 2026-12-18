namespace Docs.ComponentPages.Icon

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
    let iconRegistration =
        registration "components-icon" "/components/icon" "Icon" "Icon"

    let iconExample = fveIcon { _name IconName.Cog6Tooth }

    let brandIcons =
        div {
            _class "grid gap-6"
            div {
                _class "flex flex-wrap items-center justify-center gap-8"
                for name in [ IconName.GitHub; IconName.X; IconName.LinkedIn ] do
                    div {
                        _class "grid justify-items-center gap-3"
                        fveIcon { _name name }
                        span { _class "text-sm"; string name }
                    }
            }
            p {
                _class "text-sm text-[var(--fve-muted-text)]"
                "Brand artwork from "
                fveLink { _href "https://icons.getbootstrap.com/"; _underline LinkUnderline.Always; "Bootstrap Icons" }
                "."
            }
        }

    let iconFamilies =
        div {
            _class "flex flex-wrap items-center justify-center gap-8"
            for label, variant in [ "Outline · 24px", IconVariant.Outline; "Solid · 24px", IconVariant.Solid; "Mini · 20px", IconVariant.Mini; "Micro · 16px", IconVariant.Micro ] do
                div {
                    _class "grid justify-items-center gap-3"
                    fveIcon { _name IconName.Cog6Tooth; _variant variant }
                    span { _class "text-sm"; label }
                }
        }

    let iconSizes =
        div {
            _class "flex flex-wrap items-center justify-center gap-8"
            for size, label in [ Size.ExtraSmall, "12px"; Size.Small, "16px"; Size.Medium, "20px"; Size.Large, "24px"; Size.ExtraLarge, "32px" ] do
                div {
                    _class "grid justify-items-center gap-3"
                    fveIcon { _name IconName.Heart; _variant IconVariant.Solid; _size size }
                    span { _class "text-sm"; label }
                }
        }

    let examples () =
            [ sample "icon-default" "Default" [ "iconExample" ] (centered iconExample)
              sample "icon-families" "Heroicons families" [ "iconFamilies" ] (centered iconFamilies)
              sample "icon-brands" "Brand logos" [ "brandIcons" ] (centered brandIcons)
              |> note (p { "Logos default to 24px." })
              |> note (p { "Icons inherit the text color. Give icon-only buttons and links an "; Html.code { "_ariaLabel" }; "." })
              sample "icon-sizes" "Rendered-size overrides" [ "iconSizes" ] (centered iconSizes)
              |> note (p { "Use "; Html.code { "_size" }; " to resize an icon without changing its artwork." }) ]


    let private galleryContent : Content =
        { description = "Typed inline SVG with Heroicons artwork families, brand logos and inherited color."
          usage = []
          sections = []
          apiCategory = Some "icon" }

    let iconPageFor count search =
        let page = gallery iconRegistration galleryContent (examples ())
        { page with
            descriptionContent = Some(span {
                "Typed inline SVG with "
                fveLink { _href "https://heroicons.com/"; _underline LinkUnderline.Always; "Heroicons" }
                " artwork families, brand logos and inherited color."
            })
            lead = IconBrowser.render count search :: page.lead }

    let iconPage = iconPageFor IconBrowser.batchSize ""
