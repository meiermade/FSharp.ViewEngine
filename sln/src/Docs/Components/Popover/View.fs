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

    let sizePreview (width:int) (height:int) =
        div {
            _id "size-preview"; _ariaLabel "Size preview"
            _class "flex max-w-full items-center justify-center rounded border border-[var(--fve-border)] bg-[var(--fve-surface-subtle)] text-sm text-[var(--fve-muted-text)]"
            _style $"width:{width}px;height:{height}px"
            "Preview"
        }

    let previewSizePopover =
        div {
            _class "grid w-full justify-items-start gap-4"
            fvePopover {
                _id "preview-size-popover"
                _focusOnOpen true
                fvePopoverTrigger { fveButton { _id "preview-size-trigger"; "Preview size" } }
                fvePopoverContent {
                    _dataOn ("beforetoggle", """
                        const form = el.querySelector('form');
                        if (evt.newState === 'open') {
                            const saved = document.getElementById('size-preview').style;
                            form.reset();
                            form.elements.width.value = parseInt(saved.width);
                            form.elements.height.value = parseInt(saved.height);
                        } else form.request?.abort()
                    """)
                    fvePopoverHeader { h3 { _class "font-semibold"; "Preview dimensions" } }
                    fvePopoverBody {
                        form {
                            _id "preview-dimensions"; _ariaLabel "Preview dimensions"
                            _class "grid gap-3"
                            _method "get"; _action "/components/popover/size"; _novalidate true
                            _dataIndicator ("_saving_size", ["root"])
                            _dataOn ("submit", """
                                if (!el.checkValidity()) el.querySelector(':invalid').focus();
                                else if (!$_saving_size) @get(el.action, {contentType:'form', requestCancellation:el.request = new AbortController(), retry:'never'})
                            """)
                            _dataOn ("reset", "el.querySelectorAll('[aria-invalid]').forEach(field => field.removeAttribute('aria-invalid'))")
                            for key, label, value, minimum, maximum in
                                [ "width", "Width", "240", "120", "400"
                                  "height", "Height", "120", "64", "240" ] do
                                fveField {
                                    _class "group"
                                    fveLabel { _for ("popover-preview-" + key); label }
                                    fveInput {
                                        _id ("popover-preview-" + key); _name key; _type InputType.Number
                                        _value value; _min minimum; _max maximum; _required true
                                        _ariaDescribedby ("preview-error-" + key)
                                        _dataOn ("invalid", "el.setAttribute('aria-invalid', 'true')")
                                        _dataOn ("input", "if (el.validity.valid) el.removeAttribute('aria-invalid')")
                                    }
                                    fveFieldError {
                                        _id ("preview-error-" + key)
                                        _class "hidden group-has-[[aria-invalid=true]]:block"
                                        $"Enter a whole number from {minimum} to {maximum}."
                                    }
                                }
                        }
                    }
                    fvePopoverFooter {
                        fveButton {
                            _type "reset"; _form "preview-dimensions"; _class "me-auto"
                            _variant ButtonVariant.Ghost; "Reset"
                        }
                        fveButton {
                            _type "submit"; _form "preview-dimensions"; _dataAttr ("disabled", "$_saving_size")
                            _color Color.Primary; _variant ButtonVariant.Solid; "Save"
                        }
                    }
                }
            }
            sizePreview 240 120
        }

    let sizeRoute : HttpHandler =
        Giraffe.Core.GET >=> route "/components/popover/size"
        >=> fun next context -> task {
            let dimension (key:string) = Int32.TryParse(context.Request.Query[key].ToString())
            match dimension "width", dimension "height" with
            | (true, w), (true, h) when w >= 120 && w <= 400 && h >= 64 && h <= 240 ->
                let ds = context.RequestServices.GetRequiredService<IDatastarService>()
                do! ds.PatchElementsAsync(Render.toString (sizePreview w h), cancellationToken = context.RequestAborted)
                do! ds.ExecuteScriptAsync("document.getElementById('preview-size-popover-content')?.hidePopover(); document.getElementById('preview-size-trigger')?.focus()", ExecuteScriptOptions(AutoRemove = true), context.RequestAborted)
                return Some context
            | _ -> return! (setStatusCode 400 >=> Giraffe.Core.text "Invalid preview dimensions.") next context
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
              serverSample "popover-focus" "With form" [ "sizePreview"; "previewSizePopover"; "sizeRoute" ] (detailsSurface previewSizePopover)
              |> note (p { "Save applies the dimensions. Reset fills in the defaults without saving. Close the popover to discard edits." })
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
