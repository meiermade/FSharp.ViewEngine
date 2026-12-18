namespace Docs.ComponentPages.Avatar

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
    let avatarRegistration =
        registration "components-avatar" "/components/avatar" "Avatar" "Avatar"

    let defaultAvatar =
        fveAvatar {
            _ariaLabel "Alex Morgan"
            "AM"
        }

    let avatarFallbackExample =
        div {
            _class "flex flex-wrap items-center gap-4"

            fveAvatar {
                _ariaLabel "Alex Morgan"
                _size Size.Small
                "AM"
            }

            fveAvatar {
                _ariaLabel "Jamie Lee"
                "JL"
            }

            fveAvatar {
                _ariaLabel "Riley Chen"
                _size Size.Large
                "RC"
            }
        }

    let avatarImageExample =
        fveAvatar {
            _ariaLabel "FSharp.ViewEngine"
            _src "/android-chrome-512x512.png"
            _referrerpolicy "no-referrer"
            _size Size.Large
            "FV"
        }

    let failedAvatarImageExample =
        fveAvatar {
            _ariaLabel "Unavailable profile image"
            _src "data:image/png;base64,broken"
            "AM"
        }

    let decorativeAvatarExample =
        fveAvatar {
            _ariaLabel "Decorative profile mark"
            _ariaHidden true
            "AM"
        }

    let avatarImages =
        div {
            _class "flex flex-wrap items-center justify-center gap-3"
            avatarImageExample
            failedAvatarImageExample
        }

    let examples () =
            [ sample "avatar-default" "Default" [ "defaultAvatar" ] (centered defaultAvatar)
              sample
                  "avatar-fallback"
                  "Fallbacks and sizes"
                  [ "avatarFallbackExample" ]
                  (centered avatarFallbackExample)
              sample "avatar-image" "Image and fallback" [ "avatarImageExample"; "failedAvatarImageExample"; "avatarImages" ] (centered avatarImages)
              |> note (p { "Initials stay visible if the image fails to load." })
              sample "avatar-decorative" "Decorative" [ "decorativeAvatarExample" ] (centered decorativeAvatarExample) ]


    let private galleryContent : Content =
        { description = "Show a profile image or initials."
          usage = []
          sections = []
          apiCategory = Some "avatar" }

    let avatarPage = gallery avatarRegistration galleryContent (examples ())
