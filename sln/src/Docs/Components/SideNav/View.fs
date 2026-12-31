namespace Docs.ComponentPages.SideNav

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
open Docs.Common.SharedExamples
open Docs.Common.SamplesExamples
open Docs.Common.Gallery

open Docs.Common.Registration

module View =
    let sideNavRegistration =
        registration "components-side-nav" "/components/side-nav" "Side nav" "Side nav"

    let private ledgerMark =
        raw
            """<svg viewBox="0 0 20 20" fill="currentColor" class="size-5"><path d="M4 3.75A1.75 1.75 0 0 1 5.75 2h8.5A1.75 1.75 0 0 1 16 3.75v12.5A1.75 1.75 0 0 1 14.25 18h-8.5A1.75 1.75 0 0 1 4 16.25V3.75Zm3 1.5A.75.75 0 0 0 7.75 6h4.5a.75.75 0 0 0 0-1.5h-4.5a.75.75 0 0 0-.75.75Zm0 4A.75.75 0 0 0 7.75 10h4.5a.75.75 0 0 0 0-1.5h-4.5a.75.75 0 0 0-.75.75Zm0 4a.75.75 0 0 0 .75.75h2.5a.75.75 0 0 0 0-1.5h-2.5a.75.75 0 0 0-.75.75Z"/></svg>"""

    let navigationGlyph = fveIcon { _name IconName.Stop; _variant IconVariant.Mini }

    let shellItem destination (label: string) =
        fveTreeLinkItem {
            _href (shellDestinationUrl destination)
            label
            fveTreeItemIcon { navigationGlyph }
        }

    let defaultSideNav =
        fveSideNav {
            _id "default-side-navigation"
            _ariaLabel "Primary navigation"

            fveSideNavBody {
                fveTree {
                    fveTreeLinkItem {
                        _href "#demo-overview"
                        "Overview"
                    }

                    fveTreeLinkItem {
                        _href "#demo-settings"
                        "Settings"
                    }
                }
            }
        }

    // Resolve your destination values to URLs.

    let breadcrumbsExample resolve home collection detail =
        fveBreadcrumbs {
            _id "item-breadcrumbs"
            _ariaLabel "Breadcrumb"

            fveBreadcrumbItem {
                _href (resolve home)
                "Home"
            }

            fveBreadcrumbItem {
                _href (resolve collection)
                "Items"
            }

            fveBreadcrumbItem {
                _href (resolve detail)
                "Project notes"
            }
        }

    let defaultSideNavPreview = div { defaultSideNav } |> themedSurface

    let sideNavStructureExample =
        fveSideNav {
            _id "structure-navigation"
            _ariaLabel "Navigation structure"
            _persistenceKey "structure-navigation-preferences"

            fveSideNavBody {
                fveTree {
                    fveTreeLinkItem {
                        _href "#demo-home"
                        "Home"
                    }

                    fveTreeSection {
                        _label "Workspace"

                        fveTreeLinkItem {
                            _href "#demo-items"
                            "Items"
                        }

                        fveTreeLinkItem {
                            _href "#demo-calendar"
                            "Calendar"
                        }
                    }

                    fveTreeBranch {
                        _id "structure-documentation"
                        _expanded true
                        fveTreeLabelItem { "Documentation" }
                        fveTreeBranchContent {
                            fveTreeLinkItem { _href "#demo-specification"; "Specification" }
                            fveTreeBranch {
                                _id "structure-components"
                                _expanded true
                                fveTreeLabelItem { "Components" }
                                fveTreeBranchContent {
                                    fveTreeLinkItem { _href "#demo-button"; "Button" }
                                    fveTreeLinkItem { _href "#demo-table"; "Table" }
                                }
                            }
                        }
                    }
                }
            }

            _value "#demo-items"
        }

    let sideNavStructurePreview = div { sideNavStructureExample } |> themedSurface

    let sideNavRowIcon (name: IconName) = fveIcon { _name name; _size Size.Medium }

    let iconSideNav =
        fveSideNav {
            _id "icon-side-navigation"
            _ariaLabel "Navigation with icons"
            _value "#demo-table"
            fveSideNavBody {
                fveTree {
                    for path, label, glyph in
                        [ "#demo-home", "Overview", IconName.Home
                          "#demo-table", "Table", IconName.TableCells
                          "#demo-calendar", "Calendar", IconName.Calendar ] do
                        fveTreeLinkItem {
                            _href path
                            fveTreeItemIcon { sideNavRowIcon glyph }
                            label
                        }
                }
            }
        }

    let workspaceSideNav =
        let destinations (title: string) (settingsLabel: string option) links =
            section {
                div {
                    _class "flex items-center justify-between gap-3 text-xs"
                    h3 { _class "font-semibold uppercase text-[var(--fve-muted-text)]"; title }
                    for label in Option.toList settingsLabel do
                        fveLink { _href "#"; _ariaLabel label; "Settings" }
                }
                for (name: string), current in links do
                    fveLink {
                        _href "#"
                        _variant LinkVariant.Ghost
                        _class "mt-1 w-full justify-between!"
                        if current then _ariaCurrent "true"
                        name
                        if current then sideNavRowIcon IconName.Check
                    }
            }

        let workspacePicker =
            fvePopover {
                _id "workspace-picker"
                _class "w-full"
                fvePopoverTrigger {
                    fveButton {
                        _ariaLabel "Choose workspace"
                        _variant ButtonVariant.Ghost
                        _class "w-full rounded-none! px-4! justify-stretch!"
                        span {
                            _class "flex min-w-0 items-center gap-3"
                            sideNavRowIcon IconName.Squares2x2
                            span { _class "min-w-0 truncate"; "Household" }
                            fveBadge { _ariaLabel "2 workspaces"; "2" }
                            sideNavRowIcon IconName.ChevronDown
                        }
                    }
                }
                fvePopoverContent {
                    _class "grid gap-3"
                    destinations "Organizations" (Some "Organization settings")
                        [ "Household", true
                          "Client Organization", false ]
                    fveSeparator { () }
                    destinations "Workspaces" (Some "Workspace settings")
                        [ "Production", true
                          "Testing", false ]
                    fveSeparator { () }
                    destinations "Projects" None [ "Website", true; "Mobile app", false ]
                }
            }

        fveSideNav {
            _id "slot-navigation"
            _ariaLabel "Application navigation"

            fveSideNavTopBar {
                _label "Workspace"

                fveLink {
                    _variant LinkVariant.Plain
                    _href "#demo-home"
                    _class "flex items-center gap-3 text-sm font-semibold"
                    sideNavRowIcon IconName.BuildingOffice2
                    "Workspace"
                }
            }

            fveSideNavHeader { workspacePicker }

            fveSideNavBody {
                fveTree {
                    fveTreeLinkItem {
                        _href "#demo-home"
                        fveTreeItemIcon { sideNavRowIcon IconName.Home }
                        "Home"
                    }

                    fveTreeSection {
                        _label "Workspace"

                        fveTreeLinkItem {
                            _href "#demo-items"
                            fveTreeItemIcon { sideNavRowIcon IconName.Folder }
                            "Items"
                        }

                        fveTreeLinkItem {
                            _href "#demo-calendar"
                            fveTreeItemIcon { sideNavRowIcon IconName.Calendar }
                            "Calendar"
                        }
                        fveTreeLinkItem {
                            _href "#demo-settings"
                            fveTreeItemIcon { sideNavRowIcon IconName.Cog6Tooth }
                            "Settings"
                        }
                    }
                }
            }

            _value "#demo-items"
        }

    let profileSideNav =
        fveSideNav {
            _id "profile-navigation"
            _ariaLabel "Personal navigation"
            fveSideNavTopBar { _label "Workspace" }

            fveSideNavBody {
                fveTree {
                    fveTreeLinkItem { _href "#demo-home"; "Home" }
                    fveTreeLinkItem { _href "#demo-calendar"; "Calendar" }
                    fveTreeLinkItem { _href "#demo-settings"; "Settings" }
                }
            }
            fveSideNavFooter {
                fveLink {
                    _href "#"
                    _variant LinkVariant.Plain
                    _class "flex items-center gap-3 px-4 py-3"
                    fveAvatar { _ariaLabel "Andrew Meier"; _ariaHidden true; "AM" }
                    span {
                        _class "min-w-0"
                        span { _class "block truncate text-sm font-semibold"; "Andrew Meier" }
                        span { _class "block truncate text-xs text-[var(--fve-muted-text)]"; "andrew@meiermade.com" }
                    }
                }
            }
        }

    let contextPreview (navigation: HtmlElement) =
        div {
            for attribute in galleryDestinationAttributes do attribute
            _class (
                ComponentsTheme.sky
                |> ComponentsTheme.withDensity Density.Compact
                |> ComponentsTheme.className
            )

            div {
                _class "overflow-hidden rounded-xl ring-1 ring-[var(--fve-border)]"
                navigation
            }
        }

    let ledgerNavigation current =
        let navigationCurrent =
            match current with
            | LedgerAccount _
            | LedgerCreateAccount -> LedgerAccounts
            | LedgerHome
            | LedgerAccounts
            | LedgerReports
            | LedgerSettings -> current
            | _ -> LedgerHome

        let workspace =
            div {
                p {
                    _class "text-xs font-semibold uppercase tracking-wide text-[var(--fve-muted-text)]"
                    "Workspace"
                }

                p {
                    _class "mt-1 truncate text-sm font-semibold"
                    "Meier Made"
                }
            }

        let navigationHeader =
            fveSideNavTopBar {
                _label "Ledger"

                fveLink {
                    _variant LinkVariant.Plain
                    _href (shellDestinationUrl LedgerHome)
                    _ariaLabel "Ledger home"

                    _class
                        "flex min-w-0 items-center gap-3 rounded-[var(--fve-radius-control)] outline-none focus-visible:ring-2 focus-visible:ring-[var(--fve-brand-ring)]"

                    span {
                        _ariaHidden true

                        _class
                            "flex size-8 shrink-0 items-center justify-center rounded-[var(--fve-radius-control)] bg-[var(--fve-brand-solid)] text-white"

                        ledgerMark
                    }

                    strong {
                        _class "truncate text-sm font-semibold in-[[data-fve-collapsed=true]]:hidden"
                        "Ledger"
                    }
                }

            }

        let accountAction =
            fveButton {
                _variant ButtonVariant.Ghost
                _size Size.Small
                _ariaLabel "Pin Accounts"

                _dataOn (
                    "click",
                    "el.setAttribute('aria-pressed', el.getAttribute('aria-pressed') != 'true' ? 'true' : 'false')"
                )

                _ariaPressed false
                fveIcon { _name IconName.MapPin; _variant IconVariant.Micro }
            }

        fveSideNav {
            _id "ledger-side-navigation"
            _ariaLabel "Ledger primary navigation"
            Html._width SideNavWidth.Standard

            match current with
            | LedgerTransaction _ -> ()
            | _ -> _value (shellDestinationUrl navigationCurrent)

            navigationHeader
            fveSideNavHeader { _class "px-4 py-3 in-[[data-fve-collapsed=true]]:hidden"; workspace }

            fveSideNavBody {
                fveTree {
                    fveTreeSection {
                        _label "Manage"
                        shellItem LedgerHome "Dashboard"

                        fveTreeLinkItem {
                            _href (shellDestinationUrl LedgerAccounts)
                            fveTreeItemIcon { navigationGlyph }

                            fveTreeItemBadge {
                                fveBadge {
                                    _color Color.Neutral
                                    "6"
                                }
                            }

                            fveTreeItemActions { accountAction }
                            "Accounts"
                        }
                    }

                    fveTreeSection {
                        _label "Analyze"

                        fveTreeBranch {
                            _expanded true
                            fveTreeLabelItem { fveTreeItemIcon { navigationGlyph }; "Reporting" }
                            fveTreeBranchContent { shellItem LedgerReports "Reports" }
                        }
                    }

                    fveTreeSection {
                        _label "Configure"
                        shellItem LedgerSettings "Settings"
                    }
                }
            }

        }

    let groupedLedgerNavigation = ledgerNavigation LedgerAccounts

    let nestedSideNav =
        let action =
            fveButton {
                _variant ButtonVariant.Ghost
                _ariaLabel "Pin items"
                _ariaPressed false

                _dataOn (
                    "click",
                    "el.setAttribute('aria-pressed', el.getAttribute('aria-pressed') !== 'true' ? 'true' : 'false')"
                )
                fveIcon { _name IconName.MapPin; _variant IconVariant.Micro }
            }

        fveSideNav {
            _id "nested-item-navigation"
            _ariaLabel "Workspace navigation"
            fveSideNavTopBar { _label "Workspace" }

            fveSideNavBody {
                fveTree {
                    fveTreeLinkItem {
                        _href "#demo-home"
                        "Home"
                    }

                    fveTreeLinkItem {
                        _href "#demo-items"
                        "Items"
                        fveTreeItemBadge { fveBadge { "24" } }
                        fveTreeItemActions { action }
                    }

                    fveTreeBranch {
                        _id "nested-documentation"
                        _expanded true
                        fveTreeLabelItem { "Documentation" }
                        fveTreeBranchContent {
                            fveTreeLinkItem { _href "#demo-button"; "Button" }
                            fveTreeBranch {
                                _id "nested-content"
                                fveTreeLinkItem { _href "#demo-content"; "Content" }
                                fveTreeBranchContent {
                                    fveTreeLinkItem { _href "#demo-table"; "Table" }
                                    fveTreeLinkItem { _href "#demo-card"; "Card" }
                                }
                            }
                        }
                    }
                }
            }

            _value "#demo-items"
        }

    let sideNavigationPreview =
        div {
            _class "h-[36rem] overflow-hidden rounded-xl ring-1 ring-[var(--fve-border)]"
            nestedSideNav
        }
        |> themedSurface

    let sideNavExample = nestedSideNav

    let examples () =
            [ sample
                  "side-nav-default"
                  "Default"
                  [ "defaultSideNav" ]
                  defaultSideNavPreview
              sample "side-nav-icons" "With icons" [ "sideNavRowIcon"; "iconSideNav" ] (div { iconSideNav } |> themedSurface)
              sample
                  "side-nav-structure"
                  "Sections and collapsible groups"
                  [ "sideNavStructureExample" ]
                  sideNavStructurePreview
              sample
                  "side-nav-slots"
                  "With workspace selector"
                  [ "sideNavRowIcon"; "workspaceSideNav" ]
                  (contextPreview workspaceSideNav)
              |> note (p { "Use a Popover for Settings links beside section headings. Use a dropdown menu for a list of actions and links." })
              sample "side-nav-profile" "With profile" [ "profileSideNav" ] (contextPreview profileSideNav)
              sample "side-nav" "Nested navigation with badges and actions" [ "nestedSideNav"; "sideNavExample" ] sideNavigationPreview ]


    let private galleryContent : Content =
        { description = "Organize navigation links into sections and collapsible groups."
          usage = [
              p { "Give the sidebar a bounded height. Only "; Html.code { "fveSideNavBody" }; " scrolls. Use the optional "; Html.code { "fveSideNavHeader" }; " and "; Html.code { "fveSideNavFooter" }; " to keep controls visible above and below the links." }
              p { "Add "; Html.code { "fveSideNavTopBar" }; " above the header to align the sidebar with "; fveLink { _href "/components/page-top-bar"; "Page top bar" }; "." }
              p { "For hierarchical links, put a "; fveLink { _href "/components/tree"; "Tree" }; " inside the body. Use "; Html.code { "fveTreeLinkItem" }; " for a destination or "; Html.code { "fveTreeLabelItem" }; " for a static label. Only the arrow toggles the branch." } ]
          sections = [
              titledSection
                  "expansion-and-scroll"
                  "Expansion and scroll"
                  [ p { "The browser remembers open groups and scroll position per tab. Set "; Html.code { "_persistenceKey" }; " to share preferences between layouts." }
                    p { "Give reordered groups stable "; Html.code { "_id" }; " values. Load preferences before the app module to avoid a flicker." }
                    code "fsharp" "head {\n    SideNavPreferences.assetsWithNonce (Some nonce)\n    // Your stylesheet and application module follow.\n}"
                    p { "With "; Html.code { "_expandedSignal" }; ", your app saves and restores the group’s state." } ]
          ]
          apiCategory = Some "side-nav" }

    let sideNavPage = gallery sideNavRegistration galleryContent (examples ())

    let siblingTrees =
        fveSideNav {
            _id "reports-navigation"
            _ariaLabel "Reports navigation"
            fveSideNavBody {
                for period in [ "Monthly"; "Yearly" ] do
                    fveTree {
                        fveTreeBranch {
                            fveTreeLabelItem { "Reports" }
                            fveTreeBranchContent {
                                fveTreeLinkItem { _href ("#demo-" + period); period }
                            }
                        }
                    }
            }
        }

    let sideNavFixturePage =
        gallery sideNavRegistration galleryContent
            [ sample "side-nav-trees" "Sibling trees" [ "siblingTrees" ] (themedSurface siblingTrees) ]
