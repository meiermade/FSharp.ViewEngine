namespace Docs.ComponentPages.Popover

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
    let popoverRegistration =
        registration "components-popover" "/components/popover" "Popover" "Popover"

    let profilePopover =
        fvePopover {
            _id "profile-popover"
            fvePopoverTrigger { fveButton { "Profile details" } }
            fvePopoverContent {
                _tabindex 0
                _autofocus true
                _class "grid gap-3"
                h3 { _class "font-semibold"; "Personal workspace" }
                p { _class "text-sm text-[var(--fve-muted-text)]"; "Profile information and workspace access." }
                dl {
                    _class "grid grid-cols-1 gap-x-4 gap-y-2 break-words text-sm sm:grid-cols-2"
                    dt { _class "text-[var(--fve-muted-text)]"; "Access" }
                    dd { "Owner" }
                    dt { _class "text-[var(--fve-muted-text)]"; "Environment" }
                    dd { "Production" }
                }
            }
        }

    let previewSizePopover =
        div {
            _class "grid w-full justify-items-start gap-4"
            _attr ("data-signals__root__ifmissing", "{_popover_preview_width: 240, _popover_preview_height: 120}")
            fvePopover {
                _id "preview-size-popover"
                _focusOnOpen true
                fvePopoverTrigger { fveButton { "Preview size" } }
                fvePopoverContent {
                    form {
                        _ariaLabel "Preview dimensions"
                        _class "grid gap-3"
                        _dataOn ("submit", "evt.preventDefault()")
                        _dataOn ("reset", "$_popover_preview_width = 240; $_popover_preview_height = 120")
                        h3 { _class "font-semibold"; "Preview dimensions" }
                        p { _class "text-sm text-[var(--fve-muted-text)]"; "Changes resize the sample immediately." }
                        for key, label, value, minimum, maximum in
                            [ "width", "Width", "240", "120", "400"
                              "height", "Height", "120", "64", "240" ] do
                            fveField {
                                fveLabel { _for ("popover-preview-" + key); label }
                                fveInput {
                                    _id ("popover-preview-" + key); _name key; _type InputType.Number
                                    _value value; _min minimum; _max maximum; _required true
                                    _dataBind ("_popover_preview_" + key, ["root"])
                                }
                            }
                        fveButton { _type "reset"; "Reset size" }
                    }
                }
            }
            div {
                _ariaLabel "Size preview"
                _class "flex items-center justify-center rounded border border-[var(--fve-border)] bg-[var(--fve-surface-subtle)] text-sm text-[var(--fve-muted-text)]"
                _style "width:240px;height:120px;min-width:120px;max-width:min(400px,100%);min-height:64px;max-height:240px"
                _dataStyle ("width", "$_popover_preview_width + 'px'")
                _dataStyle ("height", "$_popover_preview_height + 'px'")
                "Preview"
            }
        }

    let alignedPopover =
        fvePopover {
            _id "activity-popover"
            _alignment PopoverAlignment.End
            _side PopoverSide.Top
            fvePopoverTrigger { fveButton { "Activity details" } }
            fvePopoverContent {
                _ariaLabel "Activity details"
                _tabindex 0
                _autofocus true
                h3 { _class "font-semibold"; "Active items" }
                p { _class "mt-2 text-sm text-[var(--fve-muted-text)]"; "Showing items updated this month." }
            }
        }

    let availabilityContent detailed =
        fvePopoverContent {
            _id "availability-panel"
            _class "grid gap-3"
            p {
                _role "status"
                if detailed then "12 in stock: 8 at the main store and 4 at the outlet."
                else "12 in stock"
            }
            fveButton {
                _id "availability-toggle"
                _variant ButtonVariant.Outline
                if detailed then
                    _dataOn ("click", "@get('/components/popover/availability')")
                    "Show summary"
                else
                    _dataOn ("click", "@get('/components/popover/availability?details=true')")
                    "Show locations"
            }
        }

    let availabilityPopover =
        fvePopover {
            _id "availability"
            _alignment PopoverAlignment.Center
            _focusOnOpen true
            fvePopoverTrigger { fveButton { "Availability" } }
            availabilityContent false
        }

    let availabilityRoute : HttpHandler =
        Giraffe.Core.GET >=> route "/components/popover/availability"
        >=> fun next context ->
            let detailed = context.Request.Query["details"].ToString() = "true"
            htmlString (availabilityContent detailed |> Render.toString) next context

    let nativeTriggerPopover =
        fvePopover {
            _id "native-workspace-popover"
            fvePopoverTrigger {
                _ariaLabel "Workspace information"
                fun (attributes: HtmlAttribute list) ->
                    button {
                        for attribute in attributes do attribute
                        _class "inline-flex size-9 items-center justify-center rounded-full bg-[var(--fve-brand-subtle)] text-sm font-semibold text-[var(--fve-brand-text)]"
                        span { _ariaHidden true; "AM" }
                    }
            }
            fvePopoverContent {
                _tabindex 0
                _autofocus true
                h3 { _class "font-semibold"; "Personal workspace" }
                p { _class "mt-2 text-sm text-[var(--fve-muted-text)]"; "You have owner access in this workspace." }
            }
        }

    let examples () =
            [ sample "popover" "Content panel" [ "profilePopover" ] (centered profilePopover)
              sample "popover-focus" "With form" [ "previewSizePopover" ] (detailsSurface previewSizePopover)
              |> note (p { "Press Escape to return focus to the trigger." })
              sample "popover-alignment" "Side and alignment" [ "alignedPopover" ] (centered alignedPopover)
              serverSample "popover-remote" "Server-rendered content" [ "availabilityContent"; "availabilityPopover"; "availabilityRoute" ] (centered availabilityPopover)
              |> note (p { "Return only "; Html.code { "fvePopoverContent" }; " with the same ID. The open panel keeps its placement, layout and accessible name. Give controls stable IDs to preserve focus." })
              sample "popover-native-trigger" "Custom native trigger" [ "nativeTriggerPopover" ] (centered nativeTriggerPopover)
              |> note (p { "Apply the supplied attributes to your custom trigger so it opens and positions the popover." }) ]


    let private galleryContent : Content =
        { description = "Open a small panel beside a control without blocking the page."
          usage = [
              p {
                  "Use a popover for forms and other interactive content. For a list of commands, use "
                  fveLink { _href "/components/dropdown-menu"; _underline LinkUnderline.Always; "Dropdown menu" }
                  "."
              }
          ]
          sections = []
          apiCategory = Some "popover" }

    let popoverPage = gallery popoverRegistration galleryContent (examples ())
