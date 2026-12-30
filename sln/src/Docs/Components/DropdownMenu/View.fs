namespace Docs.ComponentPages.DropdownMenu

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
open Docs.Common.SharedExamples
open Docs.Common.Gallery

open Docs.Common.Registration

module View =
    let dropdownMenuRegistration =
        registration "components-dropdown-menu" "/components/dropdown-menu" "Dropdown menu" "Dropdown menu"

    let menuLeadingIcon = fveIcon { _name IconName.Check; _variant IconVariant.Micro }

    let basicDropdownMenu =
        fveDropdownMenu {
            _id "components-menu-basic"
            fveDropdownMenuTrigger { fveButton { "Actions" } }

            fveDropdownMenuContent {
                fveDropdownMenuItem { _href "#"; "Edit" }
                fveDropdownMenuSeparator { () }
                fveDropdownMenuItem { _href "#"; "Delete" }
            }
        }

    let menuDocumentIcon = fveIcon { _name IconName.DocumentText; _size Size.Small }

    let shortcutDropdownMenu =
        fveDropdownMenu {
            _id "components-menu-shortcuts"
            fveDropdownMenuTrigger { fveButton { _variant ButtonVariant.Outline; "Find documentation" } }
            fveDropdownMenuContent {
                fveDropdownMenuItem {
                    _href "/components/button"
                    fveDropdownMenuItemLeading { plusIcon }
                    "Button"
                    fveDropdownMenuItemShortcut { "B" }
                }
                fveDropdownMenuItem {
                    _href "/components/popover"
                    fveDropdownMenuItemLeading { menuDocumentIcon }
                    "Popover"
                    fveDropdownMenuItemShortcut { "P" }
                }
            }
        }

    let statefulDropdownMenu =
        div {
            _class "grid gap-3"
            _attr ("data-signals__root__ifmissing", "{_showOwners: true, _showDates: true, _rowDensity: 'Comfortable'}")
            fveDropdownMenu {
                _id "files-view"
                _class "justify-self-end"
                fveDropdownMenuTrigger { fveButton { "View" } }
                fveDropdownMenuContent {
                    fveDropdownMenuItem {
                        _dataOn ("click", "$_showOwners = true; $_showDates = true; $_rowDensity = 'Comfortable'")
                        "Reset layout"
                    }
                    fveDropdownMenuSeparator { () }
                    fveDropdownMenuItem {
                        _role "menuitemcheckbox"; _ariaChecked true
                        _dataAttr ("aria-checked", "$_showOwners ? 'true' : 'false'")
                        _dataOn ("click", "$_showOwners = !$_showOwners")
                        "Show owners"
                    }
                    fveDropdownMenuItem {
                        _role "menuitemcheckbox"; _ariaChecked true
                        _dataAttr ("aria-checked", "$_showDates ? 'true' : 'false'")
                        _dataOn ("click", "$_showDates = !$_showDates")
                        "Show dates"
                    }
                    fveDropdownMenuSeparator { () }
                    fveDropdownMenuGroup {
                        _label "Row density"
                        for density in [ "Comfortable"; "Compact" ] do
                            fveDropdownMenuItem {
                                _role "menuitemradio"
                                _ariaChecked ("Comfortable" = density)
                                _dataAttr ("aria-checked", $"$_rowDensity === '{density}' ? 'true' : 'false'")
                                _dataOn ("click", $"$_rowDensity = '{density}'")
                                density
                            }
                    }
                }
            }
            ul {
                _ariaLabel "Files"
                _class "divide-y divide-[var(--fve-border)] text-sm"
                for name, owner, date in [ "Project brief", "Alex", "Jun 12"; "Design notes", "Jordan", "Jun 10" ] do
                    li {
                        _class "flex flex-wrap items-center gap-x-3 py-3 data-[density=Compact]:py-1"
                        _dataAttr ("data-density", "$_rowDensity")
                        span { _class "mr-auto font-medium"; name }
                        span { _dataShow "$_showOwners"; owner }
                        span { _dataShow "$_showDates"; _class "text-[var(--fve-muted-text)]"; date }
                    }
            }
        }

    let destructiveDropdownMenu =
        div {
            _class "grid w-full max-w-sm gap-3"
            _attr ("data-signals__root__ifmissing", "{_menu_draft: 'Review September reports.'}")
            fveField {
                fveLabel { _for "menu-draft-note"; "Draft note" }
                fveTextarea {
                    _id "menu-draft-note"; _name "draftNote"
                    _dataBind ("_menu_draft", ["root"])
                    "Review September reports."
                }
            }
            fveDropdownMenu {
                _id "components-menu-destructive"
                fveDropdownMenuTrigger { fveButton { "Draft actions" } }
                fveDropdownMenuContent {
                    fveDropdownMenuItem {
                        _disabled true
                        _description "Save the draft first."
                        "Export draft"
                    }
                    fveDropdownMenuItem {
                        _color Color.Error
                        _dataOn ("click", "$_menu_draft = ''")
                        "Clear draft"
                    }
                    fveDropdownMenuSeparator { () }
                    fveDropdownMenuItem {
                        _dataOn ("click", "$_menu_draft = 'Review September reports.'")
                        "Restore sample"
                    }
                }
            }
        }

    let dropdownMenuItems refreshed =
        [ fveDropdownMenuGroup {
              _label "Item"

              fveDropdownMenuItem {
                  _href "/components/dropdown-menu#usage"
                  "Dropdown menu guidance"
              }

              fveDropdownMenuItem {
                  _dataOn ("click", "$menuActivations++")
                  "Record review"
                  fveDropdownMenuItemLeading { menuLeadingIcon }
                  fveDropdownMenuItemShortcut { "R" }
              }
          }
          fveDropdownMenuSeparator { () }
          fveDropdownMenuGroup {
              _label "Reports"

              if refreshed then
                  fveDropdownMenuItem {
                      _id "review-refreshed-actions"
                      _dataOn ("click", "$menuActivations++")
                      "Review refreshed actions"
                  }
              else
                  fveDropdownMenuItem {
                      _id "refresh-actions"
                      _dataOn ("click", ["prevent"], "@get('/components/menus/actions')")
                      "Refresh actions"
                  }

              fveDropdownMenuItem {
                  _dataOn ("click", "$menuActivations++")
                  "Export file"
                  _disabled true
              }

              fveDropdownMenuItem {
                  _dataOn ("click", "$menuActivations++")
                  "Syncing"
                  _readonly true
                  _ariaBusy true
              }

              fveDropdownMenuItem {
                  _dataOn ("click", "$menuActivations++")
                  "Create report"
              }

              fveDropdownMenuItem {
                  _dataOn ("click", "$menuActivations++")
                  "Close item"
              }
          }
          fveDropdownMenuSeparator { () }
          fveDropdownMenuItem {
              _dataOn ("click", "$menuDeletes++")
              "Delete draft"
              _color Color.Error
          } ]

    let actionContent refreshed =
        fveDropdownMenuContent {
            _id "components-menu-actions-content"
            yield! dropdownMenuItems refreshed
        }

    let actionMenu refreshed =
        fveDropdownMenu {
            _id "components-menu-actions"
            _ariaLabel "Actions"
            fveDropdownMenuTrigger { fveButton { "Actions" } }
            actionContent refreshed
            _alignment DropdownMenuAlignment.Start
        }

    let menuOverflowIcon = fveIcon { _name IconName.EllipsisHorizontal; _variant IconVariant.Micro }

    let customDropdownMenu =
        div {
            _class "grid justify-items-start gap-3"
            _attr ("data-signals__root__ifmissing", "{customMenuClicks: 0}")

            fveDropdownMenu {
                _id "components-menu-custom"

                fveDropdownMenuTrigger {
                    _id "workspace-menu-control"

                    _class
                        "inline-flex items-center justify-center rounded-full border border-[var(--fve-border)] p-1.5 text-sm font-medium text-[var(--fve-text)] [&:not([readonly])]:not-disabled:not-aria-disabled:not-aria-busy:hover:bg-[linear-gradient(var(--fve-hover-wash),var(--fve-hover-wash))] [&:not([readonly])]:not-disabled:not-aria-disabled:not-aria-busy:active:bg-[linear-gradient(var(--fve-pressed-wash),var(--fve-pressed-wash))] focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-[var(--fve-brand-ring)]"

                    _dataOn ("click", "$customMenuClicks++")

                    fun (triggerAttributes: HtmlAttribute list) ->
                        button {
                            for attribute in triggerAttributes do
                                attribute

                            span {
                                _ariaHidden true

                                _class
                                    "flex size-9 items-center justify-center rounded-full bg-[var(--fve-brand-subtle)] text-xs font-semibold text-[var(--fve-brand-text)]"

                                "PW"
                            }

                            span {
                                _class "sr-only"
                                "Personal workspace"
                            }
                        }

                }

                fveDropdownMenuContent {
                    fveDropdownMenuItem {
                        _href "/components/side-nav"
                        "Side navigation"
                    }

                    fveDropdownMenuItem {
                        _href "/components/breadcrumbs"
                        "Breadcrumbs"
                    }
                }
            }

            p {
                _class "text-sm text-[var(--fve-muted-text)]"
                "Trigger activations: "

                span {
                    _dataText "$customMenuClicks"
                    "0"
                }
            }
        }

    let moreActionsMenu =
        fveDropdownMenu {
            _id "components-menu-more"
            _ariaLabel "More actions"

            fveDropdownMenuTrigger {
                fveButton {
                    _variant ButtonVariant.Ghost

                    menuOverflowIcon
                }
            }

            fveDropdownMenuContent {
                fveDropdownMenuGroup {
                    _label "View"

                    fveDropdownMenuItem {
                        _href "/components/dropdown-menu#usage"
                        "Read menu guidance"
                    }

                    fveDropdownMenuItem {
                        _dataOn ("click", "$menuActivations++")
                        "Record secondary action"
                    }
                }
            }
        }

    let dropdownMenuRegion refreshed =
        div {
            _id "components-dropdown-menu-region"
            _attr ("data-signals__root__ifmissing", "{menuActivations: 0, menuDeletes: 0}")
            _class "grid justify-items-center text-center"

            div {
                _class "flex flex-wrap items-center justify-center gap-3"
                [ actionMenu refreshed; moreActionsMenu ]
            }

            p {
                _class "mt-4 text-sm text-[var(--fve-muted-text)]"
                _dataText "'Completed menu actions: ' + $menuActivations"
                "Completed menu actions: 0"
            }

            p {
                _class "mt-1 text-sm text-[var(--fve-critical-text)]"
                _dataText "'Delete activations: ' + $menuDeletes"
                "Delete activations: 0"
            }

        }

    let examples () =
            [ sample "dropdown-menu" "Basic menu" [ "basicDropdownMenu" ] (centered basicDropdownMenu)
              sample "dropdown-menu-shortcuts" "Icons and keyboard hints" [ "plusIcon"; "menuDocumentIcon"; "shortcutDropdownMenu" ] (centered shortcutDropdownMenu)
              |> note (p { "Type a letter to focus a matching item, then press Enter to follow its link." })
              sample "dropdown-menu-stateful" "Stateful actions" [ "statefulDropdownMenu" ] (fieldSurface statefulDropdownMenu)
              |> note (p { "Use checkboxes for independent toggles and radio items for mutually exclusive settings alongside other actions. If the only task is selecting values, use "; fveLink { _href "/components/select"; "Select" }; "." })
              sample "dropdown-menu-destructive" "Disabled and destructive items" [ "destructiveDropdownMenu" ] (fieldSurface destructiveDropdownMenu)
              sample
                  "dropdown-menu-custom"
                  "Custom trigger"
                  [ "customDropdownMenu" ]
                  (centered customDropdownMenu)
              sample
                  "dropdown-menu-advanced"
                  "Grouped items"
                  [ "menuLeadingIcon"
                    "dropdownMenuItems"
                    "actionContent"
                    "actionMenu"
                    "menuOverflowIcon"
                    "moreActionsMenu"
                    "dropdownMenuRegion" ]
                  (fieldSurface (dropdownMenuRegion false))
              sample "dropdown-menu-row-actions" "Row actions"
                  [ "RowActionAccount"; "rowActionAccounts"; "moreActionsIcon"; "rowActionMenu"; "rowActionMenuExample" ]
                  (connectedCentered rowActionMenuExample)
              |> note (p { "Press Escape to return focus to the menu button." }) ]


    let private galleryContent : Content =
        { description = "A list of actions and links with built-in arrow-key navigation. For selecting values, use Select. For forms and other interactive content, use Popover."
          usage = [
              p { "Place all items, groups and separators inside "; Html.code { "fveDropdownMenuContent" }; ". Its ID defaults to the menu ID plus "; Html.code { "-content" }; "." }
              p { "To refresh just the items, give the content an explicit "; Html.code { "_id" }; " and return it with the same ID from the server. The trigger and panel stay mounted." }
          ]
          sections = []
          apiCategory = Some "dropdown-menu" }

    let dropdownMenuPage =
        gallery dropdownMenuRegistration galleryContent (examples ())
        |> withDescriptionLinks [ "Select", "/components/select"; "Popover", "/components/popover" ]
