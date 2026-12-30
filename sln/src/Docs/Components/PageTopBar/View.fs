namespace Docs.ComponentPages.PageTopBar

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
    let pageTopBarRegistration =
        applicationRegistration "components-page-top-bar" "/components/page-top-bar" "Page top bar" "Page top bar"

    let pageTopBar (breadcrumbs: HtmlElement) =
        fvePageTopBar {
            div {
                _class "flex min-w-0 flex-1 items-center"
                breadcrumbs
            }
        }

    let pageTopBarExample =
        let breadcrumbs =
            fveBreadcrumbs {
                _id "page-bar-breadcrumbs"
                _ariaLabel "Breadcrumb"

                fveBreadcrumbItem {
                    _href "#demo-home"
                    "Home"
                }

                fveBreadcrumbItem {
                    _href "#demo-items"
                    "Items"
                }

                fveBreadcrumbItem {
                    _href "#demo-notes"
                    "Project notes"
                }
            }
        pageTopBar breadcrumbs

    let navigationTopBar =
        fvePageTopBar {
            _id "project-navigation"
            _navigationIndicator true
            "Projects"
            fvePageTopBarActions {
                fveButton {
                    _dataOn ("click", "document.getElementById('project-navigation').toggleAttribute('data-fve-navigating')")
                    "Toggle loading"
                }
            }
        }

    let shellTopBarExample =
        div {
            _class "@container/fve-shell"

            fvePageTopBar {
                fvePageTopBarBrand {
                    strong {
                        _class "text-base font-semibold"
                        "Workspace"
                    }
                }

                fveBreadcrumbs {
                    _id "shell-bar-breadcrumbs"
                    _ariaLabel "Shell breadcrumb"

                    fveBreadcrumbItem {
                        _href "#demo-home"
                        "Home"
                    }

                    fveBreadcrumbItem {
                        _href "#demo-items"
                        "Items"
                    }
                }

                fvePageTopBarActions {
                    a {
                        _href "#"
                        _class "whitespace-nowrap text-sm font-medium"
                        "View profile"
                    }
                }
            }

            div {
                _class "flex min-h-32"

                div {
                    _class "hidden w-60 shrink-0 @3xl/fve-shell:block"

                    fveSideNav {
                        _id "shell-top-bar-navigation"
                        _ariaLabel "Workspace"

                        fveSideNavBody {
                            fveTree {
                                fveTreeLinkItem {
                                    _href "#demo-home"
                                    "Home"
                                }

                                fveTreeLinkItem {
                                    _href "#demo-items"
                                    "Items"
                                }
                            }
                        }

                        Html._width SideNavWidth.Standard
                    }
                }

                div {
                    _class "min-w-0 flex-1 px-4 py-6 sm:px-6 lg:px-8"

                    p {
                        _class "text-sm text-[var(--fve-muted-text)]"
                        "Page region"
                    }
                }
            }
        }

    let examples () =
            [ sample "page-top-bar" "With breadcrumbs" [ "pageTopBar"; "pageTopBarExample" ] (themedSurface pageTopBarExample)
              sample "page-top-bar-loading" "Page navigation" [ "navigationTopBar" ] (themedSurface navigationTopBar)
              |> note (p { "Set "; Html.code { "_navigationIndicator true" }; " to show pending navigation. Mark the Back and Forward handler with "; Html.code { "data-fve-page-navigation" }; "." })
              sample
                  "page-top-bar-shell"
                  "Full-width shell bar"
                  [ "shellTopBarExample" ]
                  (shellTopBarExample |> themedSurface)
              |> note (p { "Set "; Html.code { "--fve-shell-sidebar-width" }; " to match the sidebar width." }) ]


    let private galleryContent : Content =
        { description = "Compose compact page context and actions above the primary page heading."
          usage = []
          sections = []
          apiCategory = Some "page-top-bar" }

    let pageTopBarPage = gallery pageTopBarRegistration galleryContent (examples ())
