namespace Example.UI.Views

open FSharp.ViewEngine
open Example.Components
open type Html
open type Svg
open type Datastar
open Model
open ViewData

/// Ordinary consumer-owned markup. The same installed controls can be used by a real app or its Spec.
module Layout =
    let theme = ComponentsTheme.custom "geldos-theme"

    let link (href: string) (label: string) =
        fveLink { _href href; _variant LinkVariant.Ghost; label }

    let inlineLink (href: string) (label: string) =
        fveLink { _href href; _underline LinkUnderline.OnInteraction; label }

    let secondaryLink (href: string) (label: string) =
        fveLink {
            _variant LinkVariant.Outline
            _color Color.Neutral
            _href href
            label
        }

    let primaryLink (href: string) (label: string) =
        fveLink { _href href; _variant LinkVariant.Solid; label }

    let section (title: string) (content: HtmlElement) =
        fveSection { _label title; content }

    let prose (content: HtmlElement) =
        div {
            _class
                "prose max-w-none text-[var(--fve-text)] dark:prose-invert [&_p:first-child]:mt-0 [&_p:last-child]:mb-0 [&_ul:first-child]:mt-0 [&_ul:last-child]:mb-0"

            content
        }

    let icon (name: IconName) = fveIcon { _name name; _size Size.Medium }

    let private sidebarMark =
        span {
            _class "flex w-5 shrink-0 justify-center"
            img {
                _src "/examples/assets/images/geldos.svg"
                _alt ""
                _ariaHidden true
                Html._width "24"; Html._height "24"
                _class "size-6 max-w-none shrink-0"
            }
        }

    let sectionWithEdit (title:string) (href:string) (content:HtmlElement) =
        fveSection {
            _label title
            fveSectionActions {
                fveLink {
                    _href href; _variant LinkVariant.Outline; _color Color.Neutral
                    icon IconName.PencilSquare
                    "Edit"
                }
            }
            content
        }

    let private organizationIcon =
        icon IconName.BuildingOffice2

    let documentationSearch label (groups: (string * (string * string) list) list) =
        let id = "template-document-search"
        div {
            _id (id + "-shell")
            _class "whitespace-normal"
            _dataOn (
                "keydown__window",
                $"if ((evt.metaKey || evt.ctrlKey) && evt.key.toLowerCase() === 'k') {{ evt.preventDefault(); const dialog = document.getElementById('{id}-dialog'); const input = document.getElementById('{id}-input'); input.value = ''; input.dispatchEvent(new Event('input', {{ bubbles: true }})); if (!dialog.open) document.getElementById('{id}-dialog-trigger').click(); input.focus(); }}"
            )
            fveButton {
                for attribute in Command.triggerAttributes id do attribute
                _type "button"
                _ariaLabel label
                _title label
                _variant ButtonVariant.Outline
                _size Size.Medium
                _class "max-sm:w-8 max-sm:justify-center max-sm:p-0"
                fveIcon { _name IconName.MagnifyingGlass; _size Size.Small }
                fveKbd {
                    _class "max-sm:hidden"
                    _dataText "navigator.userAgent.includes('Mac') ? '⌘K' : 'Ctrl+K'"
                    "Ctrl+K"
                }
            }
            fveCommandDialog {
                Command.navigation
                _id id
                _ariaLabel label
                _placeholder (label + "…")
                for group, entries in groups do
                    fveCommandGroup {
                        _label (if group = "" then "Overview" else group)
                        for href, title in entries do
                            fveCommandItem {
                                _href href
                                _keywords [ group; href.Replace('/', ' ').Replace('-', ' ') ]
                                title
                            }
                    }
            }
        }

    let private documentationTheme () =
        let signal = "_documentation_mode"

        div {
            _dataSignals (signal, ["root"; "ifmissing"], "window.fveColorMode.current()")
            _dataInit $"${signal} = window.fveColorMode.current()"
            _dataOn ("fve-color-mode", ["window"], $"${signal} = window.fveColorMode.current()")

            fveDropdownMenu {
                _id "template-document-theme"

                fveDropdownMenuTrigger {
                    fveButton {
                        _variant ButtonVariant.Ghost
                        _ariaLabel "Choose color theme"
                        _title "Choose color theme"
                        _padding Padding.Uniform

                        span {
                            _class "inline-flex dark:hidden"
                            fveIcon { _name IconName.Sun; _variant IconVariant.Mini }
                        }
                        span {
                            _class "hidden dark:inline-flex"
                            fveIcon { _name IconName.Moon; _variant IconVariant.Mini }
                        }
                    }
                }

                for mode, caption in [ ColorMode.System, "System"; ColorMode.Light, "Light"; ColorMode.Dark, "Dark" ] do
                    let value = ColorMode.value mode
                    let initial = mode = ColorMode.System
                    fveDropdownMenuItem {
                        _role "menuitemradio"
                        _ariaChecked initial
                        _dataAttr ("aria-checked", $"${signal} == '{value}' ? 'true' : 'false'")
                        _dataOn ("click", $"window.fveColorMode.set('{value}')")
                        caption
                    }
            }
        }

    let private chevron = icon IconName.ChevronRight
    let private navigationTrigger dialogId =
        fveDrawerTrigger {
            _ariaControls dialogId
            fveButton {
                _variant ButtonVariant.Ghost
                _padding Padding.Uniform
                _id (dialogId + "-trigger")
                _ariaLabel "Open navigation"
                fveIcon { _name IconName.Bars3; _variant IconVariant.Mini }
            }
        }

    let private navigationClose dialogId =
        fveDrawerClose {
            _ariaControls dialogId
            _variant ButtonVariant.Ghost
            _ariaLabel "Close navigation"
            _id (dialogId + "-navigation-close")
            _padding Padding.Uniform
            _autofocus true
            fveIcon { _name IconName.XMark; _variant IconVariant.Mini }
        }

    let private navigationDrawer dialogId label (content: HtmlElement) =
        fveDrawer {
            _id dialogId
            _label (label + " navigation")
            _side DrawerSide.Start
            _variant DrawerVariant.Navigation
            _initialFocus (dialogId + "-navigation-close")
            _data ("fve-navigation-dialog", "true")

            _dataOn (
                "resize__window",
                $"if (el.open && !document.getElementById('{dialogId}-trigger')?.getClientRects().length) el.close()"
            )

            _class "[&_aside]:w-full [&_fve-side-nav]:w-full"

            content
        }

    let private workspaceChoice (href:string) (name:string) (detail:string) (selected:bool) =
        fveLink {
            _href href
            _variant LinkVariant.Plain
            _class "group block"
            fveCard {
                _size Size.Small
                _class "group-hover:bg-[var(--fve-surface-hover)]"
                div {
                    _class "flex items-center justify-between gap-3"
                    span {
                        strong { _class "block text-sm"; name }
                        span { _class "text-xs text-[var(--fve-muted-text)]"; detail }
                    }
                    if selected then fveBadge { "Current" }
                }
            }
        }

    let private workspaceSelector navId current (query: Query) =
        let workspace = query.workspace

        let destination (selected: Workspace) =
            workspaceUrl current selected
            + (if query.specification then
                   querySuffix
                       [ yield "specState", query.specState
                         if query.resource <> "" then
                             yield "resource", query.resource
                         if query.appMode then
                             yield "appMode", "1"
                         if query.fixture then
                             yield "fveFixture", "product" ]
               elif query.embedded then
                   "&embedded=1"
               else
                   "")

        let organizationDialog =
            fveDialog {
                _id (navId + "-organizations")
                _label "Change organization"

                div {
                    _class "grid gap-3"

                    for organization in query.catalog.organizations do
                        let selected =
                            workspaceFromStrings query.catalog
                                organization.id
                                "production"
                                (if organization.id = workspace.organization.id then
                                     workspace.ledger.id
                                 else
                                     "")

                        workspaceChoice (destination selected) organization.name
                            (organization.role + " · " + selected.ledger.name)
                            (organization.id = workspace.organization.id)

                    link (applicationHref query ApplicationPage.ProfileOrganizations) "Manage organizations"
                }

                _description "Choose an organization."

                fveDialogFooter {
                    fveButton {
                        _dataOn ("click", $"document.getElementById('{navId}-organizations').close()")
                        "Cancel"
                    }
                }

                _data ("fve-navigation-dialog", "true")
                _dataOn ("close", ["capture"], $"document.getElementById('{navId}-workspace-trigger')?.focus()")
            }

        let environmentDialog =
            fveDialog {
                _id (navId + "-environments")
                _label "Change environment"

                div {
                    _class "grid gap-3"

                    for environment in query.catalog.environments do
                        workspaceChoice (destination { workspace with environment = environment }) environment.name
                            (if environment.sandbox then "Sandbox" else "Production")
                            (environment.id = workspace.environment.id)

                    link (applicationHref query (ApplicationPage.SettingsSection "environments")) "Manage environments"
                }

                _description "Choose an environment."

                fveDialogFooter {
                    fveButton {
                        _dataOn ("click", $"document.getElementById('{navId}-environments').close()")
                        "Cancel"
                    }
                }

                _data ("fve-navigation-dialog", "true")
                _dataOn ("close", ["capture"], $"document.getElementById('{navId}-workspace-trigger')?.focus()")
            }

        div {
            _class "w-full"

            fveDropdownMenu {
                _id (navId + "-workspace")
                _ariaLabel ("Open workspace menu: " + workspace.ledger.name)

                fveDropdownMenuTrigger {
                    _variant ButtonVariant.Outline

                    fun (triggerAttributes: HtmlAttribute list) ->
                        fveButton {
                            for attribute in triggerAttributes do
                                attribute

                            "Open workspace menu: " + workspace.ledger.name
                        }

                }

                _alignment DropdownMenuAlignment.Start

                fveDropdownMenuGroup {
                    _label "Ledger"

                    for ledger in
                        query.catalog.ledgers
                        |> List.filter (fun ledger -> ledger.organizationId = workspace.organization.id) do
                        fveDropdownMenuItem {
                            _href (destination { workspace with ledger = ledger })
                            ledger.name

                            if ledger.id = workspace.ledger.id then
                                fveDropdownMenuItemTrailing { icon IconName.Check }
                        }
                }

                fveDropdownMenuSeparator { () }

                fveDropdownMenuItem {
                    _dataOn ("click", $"document.getElementById('{navId}-organizations').showModal()")
                    "Organization"
                    _description workspace.organization.name
                    fveDropdownMenuItemLeading { organizationIcon }
                    fveDropdownMenuItemTrailing { chevron }
                }

                fveDropdownMenuItem {
                    _dataOn ("click", $"document.getElementById('{navId}-environments').showModal()")
                    "Environment"
                    _description workspace.environment.name
                    fveDropdownMenuItemLeading {
                        icon IconName.ServerStack
                    }
                    fveDropdownMenuItemTrailing { chevron }
                }
            }
            |> fun menu ->
                fveSideNavRow {
                    _label workspace.ledger.name

                    fveSideNavLeading {
                        icon IconName.Squares2x2
                    }

                    menu
                }

            organizationDialog
            environmentDialog
        }

    let private personalPage =
        function
        | ApplicationPage.Profile
        | ApplicationPage.ProfileOrganizations -> true
        | _ -> false

    let private applicationUtilities (query: Query) (page: ApplicationPage) =
        let settings =
            match page with
            | ApplicationPage.Settings
            | ApplicationPage.SettingsSection _
            | ApplicationPage.Environment _ -> true
            | _ -> false

        fragment {
            for destination, label, image, selected in
                [ ApplicationPage.Settings, "Settings", (fveIcon { Html._name IconName.Cog6Tooth; _variant IconVariant.Mini }), settings
                  ApplicationPage.Profile, "Profile",
                    (fveIcon { Html._name IconName.UserCircle; _variant IconVariant.Mini }),
                    personalPage page ] do
                fveLink {
                    _href (applicationHref query destination)
                    _variant LinkVariant.Ghost
                    _color Color.Neutral
                    _size Size.Medium
                    _padding Padding.Uniform
                    _ariaLabel label
                    _title label
                    if selected then
                        _ariaCurrent "true"
                        _class "bg-[var(--fve-surface-hover)]"
                    image
                }
        }

    let private organizationSelector navId page (query: Query) =
        fveDropdownMenu {
            _id (navId + "-organization")
            _ariaLabel ("Change organization: " + query.workspace.organization.name)

            fveDropdownMenuTrigger {
                _variant ButtonVariant.Outline

                fun (triggerAttributes: HtmlAttribute list) ->
                    fveButton {
                        for attribute in triggerAttributes do
                            attribute

                        "Change organization: " + query.workspace.organization.name
                    }

            }

            _alignment DropdownMenuAlignment.Start

            for organization in query.catalog.organizations do
                fveDropdownMenuItem {
                    _href (applicationHref (organizationQuery query organization.id) page)
                    _description organization.role
                    organization.name

                    if organization.id = query.workspace.organization.id then
                        fveDropdownMenuItemTrailing { icon IconName.Check }
                }
        }
        |> fun menu ->
            fveSideNavRow {
                _label query.workspace.organization.name
                fveSideNavLeading { organizationIcon }
                menu
            }

    let private appNavigation navId mobile page (current: string) (query: Query) (settingsKey: string option) =
        let url = applicationHref query
        let personal = personalPage page

        let label =
            if personal then "Profile"
            elif settingsKey.IsSome then "Settings"
            else "Geldos"

        let item destination glyph (text: string) =
            fveSideNavItem {
                _href (url destination)
                fveSideNavLeading { icon glyph }
                text
            }

        let groups =
            if personal then
                [ item ApplicationPage.Profile IconName.UserCircle "Details"
                  item ApplicationPage.ProfileOrganizations IconName.BuildingOffice2 "Organizations" ]
            elif settingsKey.IsSome then
                [ for key, label in settingsSections do
                      let glyph =
                          match key with
                          | "environments" -> IconName.ServerStack
                          | "users" -> IconName.Users
                          | "api-clients" -> IconName.Key
                          | "ledgers" -> IconName.BookOpen
                          | "billing" -> IconName.CreditCard
                          | _ -> IconName.Cog6Tooth
                      item (ApplicationPage.SettingsSection key) glyph label ]
            else
                [ item ApplicationPage.Home IconName.Home "Home"
                  item ApplicationPage.Accounts IconName.Wallet "Accounts"
                  item ApplicationPage.Transactions IconName.ArrowsRightLeft "Transactions" ]

        let header =
            fveSideNavHeader {
                _label label

                div {
                    _class "flex min-w-0 items-center gap-3"

                    div {
                        _class "min-w-0 flex-1"

                        fveLink {
                            _variant LinkVariant.Plain
                            _href (
                                if personal || settingsKey.IsSome then
                                    applicationHref (ledgerReturnQuery query) ApplicationPage.Home
                                else
                                    url ApplicationPage.Home
                            )

                            _ariaLabel "Geldos"
                            _title "Geldos"
                            _class
                                "flex min-w-0 items-center gap-3 text-sm font-semibold text-[var(--fve-text)] focus-visible:outline-2 focus-visible:outline-[var(--fve-brand-ring)]"

                            sidebarMark

                            span { _class "truncate"; "Geldos" }
                        }
                    }

                    if mobile then
                        navigationClose (elementId query "template-navigation-dialog")
                }
            }

        let currentNav =
            match page with
            | ApplicationPage.Account _
            | ApplicationPage.CreateAccount
            | ApplicationPage.EditAccount _
            | ApplicationPage.DeleteAccount _ -> url ApplicationPage.Accounts
            | ApplicationPage.Transaction _ -> url ApplicationPage.Transactions
            | ApplicationPage.Environment _ -> url (ApplicationPage.SettingsSection "environments")
            | _ -> current

        fveSideNav {
            _id navId
            _ariaLabel label

            _persistenceKey (
                if personal then "ledger-profile-navigation"
                elif settingsKey.IsSome then "ledger-settings-navigation"
                else "ledger-application-navigation"
            )

            header
            fveSideNavContent { yield! groups }
            Html._width SideNavWidth.Standard
            _value currentNav

            fveSideNavContext {
                if personal || settingsKey.IsSome then
                    div {
                        _class ("flex min-h-10 min-w-0 flex-wrap items-center gap-3 px-4 py-0.5" + if personal then "" else " border-b border-[var(--fve-border)]")

                        fveLink {
                            _href (applicationHref (ledgerReturnQuery query) ApplicationPage.Home)
                            _ariaLabel "Back to Geldos"
                            _title "Back to Geldos"
                            _variant LinkVariant.Ghost
                            _color Color.Neutral
                            _padding Padding.Uniform
                            _class "-mx-1.5"
                            icon IconName.ArrowUturnLeft
                        }

                        h2 {
                            _class "flex min-w-0 flex-1 basis-36 flex-wrap items-center gap-2 text-sm font-semibold text-[var(--fve-text)]"
                            span { label }
                        }
                    }

                if settingsKey.IsSome then
                    organizationSelector navId page query
                elif not personal then
                    workspaceSelector navId (current.Split('?')[0]) query
            }

        }

    let private applicationFrame
        previewId
        framed
        (navigationLabel: string)
        (navigation: string -> bool -> HtmlElement)
        (bar: HtmlElement)
        (title: string)
        (actions: HtmlElement)
        collection
        (content: HtmlElement)
        =
        let preview = previewId <> ""
        let bounded = preview || framed || collection

        let localId id =
            if preview then previewId + "-" + id else id

        let body =
            div {
                _class (
                    if collection then
                        "flex h-full min-h-0 flex-col"
                    else
                        "min-w-0"
                )

                div {
                    _class "w-full shrink-0"

                    fvePageHeader {
                        _label title
                        fvePageHeaderActions { actions }
                    }
                }

                div {
                    _class (
                        if collection then
                            "flex min-h-0 w-full flex-1 flex-col px-4 sm:px-6 lg:px-8"
                        else
                            "grid min-w-0 w-full grid-cols-1 gap-8 px-4 pb-8 sm:px-6 lg:px-8"
                    )

                    content
                }
            }

        div {
            _attr ("data-template-shell", "true")

            _class (
                (theme
                 |> ComponentsTheme.withDensity Density.Compact
                 |> ComponentsTheme.withControlSize Size.Medium
                 |> ComponentsTheme.className)
                + " @container/fve-shell flex bg-[var(--fve-background)] text-[var(--fve-text)] "
                + (if preview || framed then "h-full min-h-0"
                   elif collection then "h-dvh min-h-0"
                   else "min-h-dvh")
            )

            navigationDrawer
                (localId "template-navigation-dialog")
                navigationLabel
                (navigation (localId "template-mobile-navigation") true)

            aside {
                _class (
                    "hidden min-h-0 w-60 shrink-0 @3xl/fve-shell:block "
                    + (if bounded then "h-full" else "sticky top-0 h-dvh")
                )

                navigation (localId "template-desktop-navigation") false
            }

            div {
                _class "flex min-h-0 min-w-0 flex-1 flex-col"

                div {
                    _class (if bounded then "shrink-0" else "sticky top-0 z-30 shrink-0")
                    bar
                }

                noscript {
                    details {
                        _class "shrink-0 border-b border-[var(--fve-border)] @3xl/fve-shell:hidden"

                        summary {
                            _class "cursor-pointer px-4 py-3 text-sm font-semibold"
                            text (navigationLabel + " navigation")
                        }

                        div {
                            _class "h-[min(24rem,calc(100dvh-6rem))]"
                            navigation (localId "template-native-navigation") false
                        }
                    }
                }

                if preview then
                    Html.section {
                        _ariaLabel title
                        _attr ("data-fve-page-scroll", "true")

                        _class (
                            if collection then
                                "min-h-0 min-w-0 flex-1 overflow-hidden outline-none"
                            else
                                "min-h-0 min-w-0 flex-1 overflow-y-auto outline-none"
                        )

                        body
                    }
                else
                    main {
                        _id "main-content"
                        _tabindex -1

                        _class (
                            if collection then
                                "min-h-0 min-w-0 flex-1 overflow-hidden outline-none"
                            elif framed then
                                "min-h-0 min-w-0 flex-1 overflow-y-auto outline-none"
                            else
                                "min-w-0 flex-1 outline-none"
                        )

                        _attr ("data-fve-page-scroll", "true")
                        body
                    }
            }
        }

    let documentationSection id (title: string) (content: HtmlElement) =
        Html.section {
            _id id
            _tabindex -1
            _class "scroll-mt-6 outline-none"

            h2 {
                _class "mb-5 text-xl font-semibold tracking-tight"
                title
            }

            div {
                _class "grid min-w-0 gap-4"
                content
            }
        }

    /// Explicit documentation composition, using the same installed controls as the FVE catalog.
    /// Content, hierarchy, routes, and article/workflow selection belong to this consumer.
    let documentationShell
        (name: string)
        current
        (sections: HtmlElement list)
        (crumbs: HtmlElement list)
        (heading: (string * string) option)
        (actions: HtmlElement)
        (contents: (string * string) list)
        wide
        (content: HtmlElement)
        =
        let navigation navId mobile =
            let header =
                fveSideNavHeader {
                    _label name

                    div {
                        _class "flex min-w-0 items-center gap-3"
                        sidebarMark

                        span {
                            _class "min-w-0 flex-1 truncate text-sm font-semibold"
                            name
                        }

                        if mobile then
                            navigationClose "template-navigation-dialog"
                    }
                }

            fveSideNav {
                _id navId
                _ariaLabel "Documentation"
                _persistenceKey (name + "-navigation")
                header
                fveSideNavContent { yield! sections }
                _value current
            }

        let toc mobile =
            nav {
                _ariaLabel "On this page"
                _class (if mobile then "grid gap-2" else "grid gap-2 text-sm")

                for href, label in contents do
                    a {
                        _href ("#" + href)

                        _class
                            "min-w-0 whitespace-normal text-[var(--fve-muted-text)] [overflow-wrap:anywhere] hover:text-[var(--fve-brand-text)] focus-visible:outline-2 focus-visible:outline-[var(--fve-brand-ring)]"

                        label
                    }
            }

        let bar =
            fvePageTopBar {
                _navigationIndicator true
                div {
                    _class "flex min-w-0 items-center gap-3"

                    span {
                        _class "lg:hidden"
                        navigationTrigger "template-navigation-dialog"
                    }

                    fveBreadcrumbs {
                        _id "template-document-breadcrumbs"
                        _ariaLabel "Documentation breadcrumb"
                        yield! crumbs
                    }
                }

                fvePageTopBarActions {
                    _class "max-w-full flex-wrap"
                    actions
                    documentationTheme ()
                }
            }

        let mainView =
            main {
                _id "main-content"
                _tabindex -1
                _attr ("data-fve-page-scroll", "true")

                _class (
                    "min-h-0 min-w-0 flex-1 overflow-y-auto px-4 outline-none [overflow-wrap:anywhere] sm:px-6 lg:px-10 "
                    + (if heading.IsSome then "py-10" else "py-6")
                )

                div {
                    _class (
                        if wide then
                            "mx-auto grid min-w-0 grid-cols-1 gap-12"
                        else
                            "mx-auto grid min-w-0 max-w-4xl grid-cols-1 gap-12"
                    )

                    match heading with
                    | Some(title, description) ->
                        Html.section {
                            h1 {
                                _class
                                    "m-0 max-w-3xl text-4xl leading-[1.1] font-semibold tracking-tight [overflow-wrap:anywhere]"

                                title
                            }

                            if description <> "" then
                                p {
                                    _class "mt-4 max-w-3xl text-base leading-7 text-[var(--fve-muted-text)]"
                                    description
                                }
                        }
                    | None -> ()

                    if not (List.isEmpty contents) then
                        fveDisclosure {
                            _label "On this page"
                            _class "xl:hidden"
                            toc true
                        }

                    content
                }
            }

        let handle =
            "relative z-10 hidden w-1 shrink-0 touch-none cursor-col-resize bg-[var(--fve-border)] outline-none [&:not([readonly])]:not-disabled:not-aria-disabled:not-aria-busy:hover:bg-[linear-gradient(var(--fve-hover-wash),var(--fve-hover-wash))] [&:not([readonly])]:not-disabled:not-aria-disabled:not-aria-busy:active:bg-[linear-gradient(var(--fve-pressed-wash),var(--fve-pressed-wash))] focus-visible:ring-2 focus-visible:ring-[var(--fve-brand-ring)]"

        let pageContent =
            div {
                _class "flex min-h-0 min-w-0 flex-1 flex-col overflow-hidden"
                bar

                if List.isEmpty contents then
                    mainView
                else
                    let rail =
                        aside {
                            _class
                                "hidden h-full min-h-0 min-w-0 w-full overflow-x-hidden overflow-y-auto px-4 py-8 xl:block"

                            div {
                                _class
                                    "mb-3 text-xs font-semibold tracking-[0.14em] text-[var(--fve-muted-text)] uppercase"

                                "On this page"
                            }

                            toc false
                        }

                    fveResizable {
                        _id "template-content-panels"
                        _ariaLabel "On this page width"
                        _framed false
                        _minSize 55
                        _maxSize 85
                        _initialSize 80
                        _class "w-full flex-1 max-xl:contents"

                        fveResizablePanel {
                            _class "flex flex-col overflow-hidden max-xl:contents"
                            mainView
                        }

                        fveResizableHandle { _class (handle + " xl:flex") }

                        fveResizablePanel {
                            _class "hidden overflow-hidden xl:flex"
                            rail
                        }
                    }
            }

        div {
            _attr ("data-template-shell", "true")

            _class (
                (theme
                 |> ComponentsTheme.withDensity Density.Compact
                 |> ComponentsTheme.withControlSize Size.Medium
                 |> ComponentsTheme.className)
                + " flex h-dvh min-w-0 overflow-hidden bg-[var(--fve-background)] text-[var(--fve-text)]"
            )

            fveLink {
                _variant LinkVariant.Plain
                _href "#main-content"

                _class
                    "fixed top-2 left-2 z-100 -translate-y-[200%] rounded-md bg-[var(--fve-surface)] px-3 py-2 font-semibold focus:translate-y-0"

                "Skip to main content"
            }

            navigationDrawer "template-navigation-dialog" "Documentation" (navigation "template-mobile-navigation" true)

            noscript {
                details {
                    _class "fixed top-0 left-0 z-50 max-h-dvh overflow-y-auto bg-[var(--fve-background)] lg:hidden"

                    summary {
                        _class "px-4 py-3 text-sm font-semibold"
                        name + " navigation"
                    }

                    navigation "template-native-navigation" false
                }
            }

            fveResizable {
                _id "template-navigation-panels"
                _ariaLabel "Documentation navigation width"
                _framed false
                _minSize 12
                _maxSize 28
                _initialSize 19
                _class "h-full w-full"

                fveResizablePanel {
                    _class "overflow-hidden max-lg:contents"

                    div {
                        _class "hidden h-full [&>aside]:w-full [&>fve-side-nav]:w-full lg:block"
                        navigation "template-desktop-navigation" false
                    }
                }

                fveResizableHandle { _class (handle + " lg:flex") }

                fveResizablePanel {
                    _class "flex overflow-hidden"
                    pageContent
                }
            }
        }

    let private shellWithNavigation (name: string) current sections overview (resource: (string * string) option) (title: string) actions content =
        let crumbs =
            [ fveBreadcrumbItem {
                  _href overview
                  "Overview"
              }
              if current <> overview then
                  match resource with
                  | Some (href, label) when current = href -> fveBreadcrumbItem { label }
                  | _ ->
                      for href, label in Option.toList resource do
                          fveBreadcrumbItem { _href href; label }
                      fveBreadcrumbItem { title } ]

        documentationShell name current sections crumbs None actions [] true content

    let shell (name: string) (current: string) (groups: (string * (string * string) list) list) resource title actions content =
        let sections =
            groups
            |> List.collect (fun (label, items) ->
                let items =
                    items
                    |> List.map (fun (href, label) ->
                        fveSideNavItem {
                            _href href
                            label
                        })

                if label = "" then
                    items
                else
                    [ fveSideNavSection {
                          _label label
                          yield! items
                      } ])

        shellWithNavigation name current sections (groups.Head |> snd |> List.head |> fst) resource title actions content

    let applicationShell page current (query: Query) (title: string) (actions: HtmlElement) (content: HtmlElement) =
        let url = applicationHref query

        let settingsKey =
            match page with
            | ApplicationPage.Settings -> Some "general"
            | ApplicationPage.SettingsSection key -> Some key
            | ApplicationPage.Environment _ -> Some "environments"
            | _ -> None

        let personal = personalPage page

        let current =
            if page = ApplicationPage.Settings then
                url (ApplicationPage.SettingsSection "general")
            else
                current

        let crumbs =
            [ if personal then
                  fveBreadcrumbItem {
                      _href (url ApplicationPage.Profile)
                      "Profile"
                  }
              elif settingsKey.IsSome then
                  fveBreadcrumbItem {
                      _href (url ApplicationPage.Settings)
                      "Settings"
                  }
              else
                  fveBreadcrumbItem {
                      _href (url ApplicationPage.Home)
                      "Home"
                  }
              if not personal && settingsKey.IsNone && page <> ApplicationPage.Home then
                  match page with
                  | ApplicationPage.Account _
                  | ApplicationPage.CreateAccount
                  | ApplicationPage.EditAccount _
                  | ApplicationPage.DeleteAccount _ ->
                      fveBreadcrumbItem {
                          _href (url ApplicationPage.Accounts)
                          "Accounts"
                      }
                  | ApplicationPage.Transaction _ ->
                      fveBreadcrumbItem {
                          _href (url ApplicationPage.Transactions)
                          "Transactions"
                      }
                  | _ -> ()
              match page with
              | ApplicationPage.Environment _ ->
                  fveBreadcrumbItem {
                      _href (url (ApplicationPage.SettingsSection "environments"))
                      "Environments"
                  }
              | _ -> ()
              if page <> ApplicationPage.Home then
                  fveBreadcrumbItem {
                      _href current
                      title
                  } ]

        let bar =
            fvePageTopBar {
                _navigationIndicator true
                div {
                    _class "flex min-w-0 items-center gap-3"

                    span {
                        _class "@3xl/fve-shell:hidden"
                        navigationTrigger (elementId query "template-navigation-dialog")
                    }

                    div {
                        _class "min-w-0 flex-1 overflow-hidden"

                        fveBreadcrumbs {
                            _id (elementId query "template-breadcrumbs")
                            _ariaLabel "Breadcrumb"
                            yield! crumbs
                        }
                    }
                }

                fvePageTopBarActions {
                    fragment {
                        yield! query.topBarActions

                        applicationUtilities query page
                    }
                }
            }

        let collection =
            page = ApplicationPage.Accounts || page = ApplicationPage.Transactions

        let body =
            div {
                _class (
                    if collection then
                        "flex min-h-0 flex-1 flex-col gap-4"
                    else
                        "grid min-w-0 grid-cols-1 gap-6 [overflow-wrap:anywhere]"
                )

                if not personal && settingsKey.IsNone && query.workspace.environment.sandbox then
                    fveNotice {
                        _id (elementId query "template-sandbox")
                        _label ("Sandbox · " + query.workspace.environment.name)
                        p { "You are viewing a sandbox environment." }
                        _color Color.Warning
                    }

                content
            }

        applicationFrame
            query.previewId
            query.specification
            (if personal then "Profile"
             elif settingsKey.IsSome then "Settings"
             else "Geldos")
            (fun navId mobile -> appNavigation navId mobile page current query settingsKey)
            bar
            title
            actions
            collection
            body

    let historyAttributes =
        [ _dataInit "window.renderedPageUrl ??= location.pathname + location.search"
          _dataOn ("popstate", ["window"], """
window.fveNavigationRequest?.abort();
if (window.renderedPageUrl !== location.pathname + location.search) {
    window.fveNavigationRequest = new AbortController();
    @get(location.href, { filterSignals: { exclude: /.*/ }, requestCancellation: window.fveNavigationRequest, retry: 'never' });
}""") ]

    let commitNavigation (href:string) activeSearch =
        let historyMethod, intent = if activeSearch then "replaceState", "search" else "pushState", "update"
        $"""
{{
const previousHref = window.renderedPageUrl ?? location.pathname + location.search;
const url = {System.Text.Json.JsonSerializer.Serialize href};
const restoring = location.pathname + location.search === url && previousHref !== url;
if (location.pathname + location.search !== url) history.{historyMethod}(history.state, '', url);
window.renderedPageUrl = url;
window.fveColorMode?.refresh();
if (previousHref && previousHref.split('?')[0] !== location.pathname) {{
    const scroll = document.querySelector('[data-fve-page-scroll]') ?? window;
    scroll.scrollTo(0, 0);
    document.getElementById('main-content')?.focus({{ preventScroll: true }});
}}
requestAnimationFrame(() => window.dispatchEvent(new CustomEvent('fve-interaction-complete', {{ detail: {{ intent: restoring ? 'restore' : '{intent}', previousHref: new URL(previousHref, location.href).href, href: location.href }} }})));
}}
"""

    let navigationRoot embedded (content: HtmlElement) =
        div {
            _id "example-navigation-root"
            _attr ("data-example-viewer", "true")
            _attr ("data-template-embedded", if embedded then "true" else "false")
            content
        }

    let canonicalLink url =
        Html.link {
            _id "example-canonical"
            _rel "canonical"
            _href url
        }

    let documentTitle (title: string) =
        Html.title {
            _id "docs-document-title"
            title
        }

    /// Complete standalone host document; no catalog-only viewer chrome is required.
    let documentWithNonce stylesheet applicationScript (bodyAttributes: HtmlAttribute list) (nonce: string option) canonical embedded (title: string) (content: HtmlElement) =
        html {
            _lang "en"

            match nonce with
            | Some value -> _attr ("data-nonce", value)
            | None -> ()

            head {
                meta { _charset "utf-8" }

                meta {
                    _name "viewport"
                    _content "width=device-width, initial-scale=1"
                }

                documentTitle title
                canonicalLink canonical
                Html.link { _rel "icon"; _type "image/svg+xml"; _href "/examples/assets/images/geldos.svg" }
                ColorMode.assetsWithNonce "financial-example-appearance" ColorMode.System nonce
                SideNavPreferences.assetsWithNonce nonce

                Html.link {
                    _rel "stylesheet"
                    _href stylesheet
                }

                script {
                    _type "module"
                    _src applicationScript
                }
            }

            body {
                _class "m-0 bg-[var(--fve-background)] font-sans text-sm text-[var(--fve-text)] antialiased"

                _data ("fve-page-navigation", "")
                for attribute in bodyAttributes do
                    attribute

                navigationRoot embedded content
            }
        }

    let document title content =
        documentWithNonce "/examples/assets/css/output.css" "/examples/js/app.js" [] None "/examples/application" false title content
