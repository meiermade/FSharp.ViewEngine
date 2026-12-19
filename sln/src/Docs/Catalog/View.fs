namespace Docs.Web

open System
open Docs.Common
open Docs.Pages
open Docs.Catalog
open FSharp.ViewEngine
open FSharp.ViewEngine.Components.Templates
open FSharp.ViewEngine.Components
open type Html

module View =
    let rec private renderInline (content: InlineContent) =
        match content with
        | Text value -> text value
        | Strong children ->
            strong {
                for child in children do
                    renderInline child
            }
        | InlineContent.Code value ->
            code {
                _class "whitespace-normal [overflow-wrap:anywhere]"
                value
            }
        | InlineContent.Link(label, href)
        | InlineContent.Download(label, href) ->
            fveLink {
                _href href
                _underline LinkUnderline.Always
                if href.StartsWith("/examples/", StringComparison.Ordinal) then _native true
                match content with
                | InlineContent.Download _ -> _download ""
                | _ -> ()

                label
            }

    let private comparisonChart (chart: ComparisonChart) =
        figure {
            _ariaLabel chart.label
            _class "my-6 rounded-xl border border-(--fve-border) bg-(--fve-surface-subtle) p-5 text-(--fve-text)"

            figcaption {
                strong { _class "block text-[0.9375rem]"; chart.title }
                p { _class "mt-[0.35rem] text-sm leading-[1.6] text-(--fve-muted-text)"; chart.description }

                span {
                    _class "mt-2 block text-[0.75rem] font-[650] tracking-[0.02em] text-(--fve-muted-text)"
                    "Mean duration per operation"
                }
            }

            div {
                _class "mt-5 flex flex-col gap-4"

                for bar in chart.bars do
                    div {
                        _class "grid min-w-0 grid-cols-1 items-center gap-[0.4rem] min-[701px]:grid-cols-[minmax(10rem,1fr)_minmax(10rem,2fr)] min-[701px]:gap-3"

                        div {
                            _class "flex min-w-0 items-baseline justify-between gap-3 text-[0.8125rem]"
                            strong { _class "wrap-anywhere"; bar.label }

                            span {
                                _class "text-[0.75rem] whitespace-nowrap text-(--fve-muted-text)"
                                bar.duration
                            }
                        }

                        div {
                            _class "h-[0.65rem] overflow-hidden rounded-full bg-(--fve-border)"
                            _ariaHidden true

                            div {
                                _class [ "h-full min-w-[0.35rem] rounded-full"
                                         if bar.highlighted then "bg-(--fve-brand-ring)" else "bg-(--fve-muted-text)" ]

                                _style ("width:" + string (Math.Clamp(bar.widthPercent, 0, 100)) + "%")
                            }
                        }

                    }
            }
        }

    let private element (node: DocNode) =
        match node with
        | DocNode.Paragraph children ->
            p {
                _class "m-0 text-base leading-relaxed [overflow-wrap:anywhere]"

                for child in children do
                    renderInline child
            }
        | DocNode.Callout(title, children) ->
            fveNotice {
                _label title
                p {
                    for child in children do
                        renderInline child
                }
            }
        | DocNode.UnorderedList items ->
            ul {
                _class
                    "m-0 list-disc pl-5 text-base leading-relaxed marker:text-[var(--fve-brand-ring)]"

                for item in items do
                    li {
                        _class "mt-2 first:mt-0"

                        for child in item do
                            renderInline child
                    }
            }
        | DocNode.OrderedList items ->
            ol {
                _class
                    "m-0 list-decimal pl-5 text-base leading-relaxed marker:text-[var(--fve-brand-ring)]"

                for item in items do
                    li {
                        _class "mt-2 first:mt-0"

                        for child in item do
                            renderInline child
                    }
            }
        | DocNode.BarChart chart -> comparisonChart chart
        | DocNode.DataTable(headers, rows) ->
            div {
                _class "overflow-x-auto rounded-xl border border-[var(--fve-border)]"

                table {
                    _class "w-full border-collapse text-sm"

                    thead {
                        tr {
                            for header in headers do
                                th {
                                    _class
                                        "bg-[var(--fve-surface-subtle)] p-3 text-left text-xs tracking-wide text-[var(--fve-muted-text)] uppercase"

                                    header
                                }
                        }
                    }

                    tbody {
                        for row in rows do
                            tr {
                                for cell in row do
                                    td {
                                        _class "border-t border-[var(--fve-border)] p-3 align-top"
                                        cell
                                    }
                            }
                    }
                }
            }
        | DocNode.CodeBlock(language, source) ->
            fveCodeBlock {
                _language language
                source
            }
        | DocNode.HighlightedCodeBlock(language, fileName, source, lines) ->
            fveCodeBlock {
                _language language
                for name in Option.toList fileName do _fileName name
                _highlightLines lines
                source
            }
        | DocNode.ScriptFile(fileName, source) ->
            let markers =
                source.Split('\n')
                |> Array.indexed
                |> Array.choose (fun (index, line) ->
                    match line.TrimEnd('\r') with
                    | "// fve:components:start" | "// fve:components:end" -> Some (index + 1)
                    | _ -> None)
                |> Array.toList
            fveCodeBlock {
                _language "fsharp"
                _fileName fileName
                _download true
                _highlightLines markers
                source
            }
        | DocNode.Example(id, label, language, source, preview) ->
            fveExample {
                _name id
                _label label
                _variant ExampleVariant.CodeFirst
                _language language
                fveExampleCode { source }
                preview
            }
        | DocNode.Heading _ -> invalidOp "Headings are converted to documentation sections."

    let private sections (nodes: DocNode list) : DocumentationSectionConfig list =
        let flush isDeclared title id level content sections =
            if not isDeclared && List.isEmpty content then
                sections
            else
                { id = id
                  title = title
                  level = level
                  content = List.rev content }
                :: sections

        let rec loop isDeclared title id level content sections remaining =
            match remaining with
            | [] -> flush isDeclared title id level content sections |> List.rev
            | DocNode.Heading heading :: tail ->
                let sections = flush isDeclared title id level content sections
                loop true heading.title heading.id heading.level [] sections tail
            | node :: tail -> loop isDeclared title id level (element node :: content) sections tail

        loop false "Overview" "overview" 2 [] [] nodes

    let private slug (value: string) =
        value.ToLowerInvariant()
        |> Seq.map (fun character -> if Char.IsLetterOrDigit character then character else '-')
        |> Seq.toArray
        |> String

    let private navigation (sections: NavSection list) =
        let rec group parentId (section: NavSection) =
            match section.pages, section.sections with
            | [ page ], [] when String.IsNullOrEmpty parentId && section.label = page.navLabel ->
                Nav.page page.id page.navLabel page.path page.path
            | _ ->
                let id =
                    if String.IsNullOrEmpty parentId then
                        slug section.label
                    else
                        parentId + "-" + slug section.label

                let pages =
                    section.pages
                    |> List.map (fun page -> Nav.page page.id page.navLabel page.path page.path)

                let groups = section.sections |> List.map (group id)

                let links =
                    if section.label = "Project" then
                        [ Nav.externalLink "changelog" "Changelog" Registry.changelogUrl
                          Nav.externalLink "packages" "Packages" Registry.packagesUrl ]
                    else
                        []

                let children = pages @ groups @ links
                let defaultOpen = section.label = "Getting started"
                let overviewId = Docs.Catalog.ComponentRegistry.overviewRegistration.id

                match section.pages |> List.tryFind (fun page -> page.id = overviewId) with
                | Some overview -> Nav.groupWithBreadcrumb id section.label overview.path defaultOpen children
                | None -> Nav.group id section.label defaultOpen children

        sections |> List.map (group "")

    let private assets =
        { DocsAssets.defaults with
            productStylesheets = [ BrowserAssets.stylesheet ]
            datastarScript = Some BrowserAssets.script
            additionalHead =
                [ link {
                      _rel "icon"
                      _href "/favicon.svg"
                      _type "image/svg+xml"
                  }
                  link {
                      _rel "manifest"
                      _href "/site.webmanifest"
                  } ] }

    let private site (sections: NavSection list) search : DocsSite<string> =
        { name = "FSharp.ViewEngine"
          baseUrl = Some "https://fve.meiermade.com"
          description = Some "Documentation, API reference, and executable specifications for FSharp.ViewEngine."
          repository = Some(DocsRepository.github "https://github.com/meiermade/FSharp.ViewEngine")
          brandMark =
            img {
                _src "/logo.svg"
                _alt ""
            }
          homeId = "home"
          navigation = navigation sections
          storageKey = "fsharp-viewengine-docs-navigation"
          defaultColorMode = DocsColorMode.System
          theme = DocsTheme.sky
          assets = assets
          search = search }

    let private inlineText content =
        let rec collect =
            function
            | Text value -> value
            | Strong children -> children |> List.map collect |> String.concat ""
            | InlineContent.Code value -> value
            | InlineContent.Link(label, _)
            | InlineContent.Download(label, _) -> label

        content |> List.map collect |> String.concat ""

    let private integration = function
        | "svg" -> Some ("svg.svg", "https://www.w3.org/Graphics/SVG/", "https://www.w3.org/TR/SVG2/")
        | "datastar" -> Some ("datastar.png", "https://data-star.dev/", "https://data-star.dev/guide/getting_started")
        | "datastar-pro" -> Some ("datastar.png", "https://data-star.dev/pro", "https://data-star.dev/pro#pro-features")
        | "htmx" -> Some ("htmx.svg", "https://htmx.org/", "https://htmx.org/docs/")
        | "alpine" -> Some ("alpine.svg", "https://alpinejs.dev/", "https://alpinejs.dev/start-here")
        | "tailwind-elements" -> Some ("tailwind.svg", "https://tailwindcss.com/plus", "https://tailwindcss.com/plus/ui-blocks/documentation")
        | _ -> None

    let private legacyPage (page: DocPage) =
        let subtitle, nodes =
            match page.nodes with
            | DocNode.Paragraph content :: remaining -> Some content, remaining
            | _ -> None, page.nodes

        let description =
            subtitle |> Option.map inlineText |> Option.defaultValue page.title

        let rendered =
            DocumentationPage.create page.id page.title
            |> DocumentationPage.withDescription description
            |> DocumentationPage.withSections (sections nodes)
            |> DocumentationPage.withMetadata
                { DocsPageMetadata.defaults with
                    browserTitle = Some page.browserTitle
                    socialImage = Some "https://fve.meiermade.com/social-card.png" }

        let brand = integration page.id
        let rendered =
            match subtitle with
            | Some content ->
                rendered |> DocumentationPage.withDescriptionContent (fragment {
                    for item in content do renderInline item
                    match brand with
                    | Some (_, _, docs) ->
                        span {
                            _class "mt-3 block text-sm font-medium"
                            fveLink {
                                _href docs
                                _target "_blank"
                                _rel "noopener"
                                "Official documentation"
                                fveIcon { _name IconName.ArrowTopRightOnSquare; _variant IconVariant.Micro }
                            }
                        }
                    | None -> ()
                })
            | None -> rendered

        match brand with
        | Some (logo, site, _) ->
            rendered |> DocumentationPage.withHeadingAdornment (
                fveLink {
                    _variant LinkVariant.Plain
                    _class "size-10 shrink-0"
                    _href site
                    _target "_blank"
                    _rel "noopener"
                    img {
                        _class "size-full object-contain scheme-light dark:scheme-dark"
                        _src ("/images/integrations/" + logo)
                        _alt (page.title + " website")
                    }
                }
            )
        | None when page.id = "home" ->
            rendered
            |> DocumentationPage.withHeadingAdornment (
                img { _class "size-10 shrink-0 object-contain"; _src "/logo.svg"; _alt "" }
            )
        | None -> rendered

    let private registeredPages (navigation: NavSection list) =
        let rec sectionPages section =
            section.pages @ (section.sections |> List.collect sectionPages)

        navigation |> List.collect sectionPages

    let private pager navigation activeId =
        let pages = registeredPages navigation

        let linkAt index =
            if index < 0 || index >= pages.Length then
                None
            else
                let page = pages[index]

                let label =
                    if page.navLabel = "Overview" then
                        page.title
                    else
                        page.navLabel

                Some(DocsPageLink.create label page.path)

        pages
        |> List.tryFindIndex (fun page -> page.id = activeId)
        |> Option.map (fun index -> DocsPager.create (linkAt (index - 1)) (linkAt (index + 1)))

    let private resolvePage (page: DocPage) =
        Catalog.tryPage page.path
        |> Option.orElseWith (fun () -> ComponentDocumentation.tryPage page.path)
        |> Option.orElseWith (fun () ->
            if page.path = Examples.registration.path then
                Some Examples.gallery
            else
                None)
        |> Option.orElseWith (fun () -> ComponentCatalog.tryPage page.path)
        |> Option.orElseWith (fun () -> Showcase.tryPage page.path)
        |> Option.defaultWith (fun () -> legacyPage page)

    let private searchIndex sections =
        let pageEntries =
            registeredPages sections
            |> List.map (fun (page: DocPage) ->
                let group =
                    if Catalog.componentRegistrations |> List.exists (fun item -> item.id = page.id) then "Components"
                    elif page.category = "Guides" then "Guides"
                    else "Pages"
                let searchPage = resolvePage page
                let searchPage =
                    match page.id with
                    | "installation" -> { searchPage with title = "Core installation" }
                    | "components-installation" -> { searchPage with title = "Component installation" }
                    | _ -> searchPage
                DocsSearchEntry.create page.path searchPage [ page.category; page.navLabel ]
                |> DocsSearchEntry.withGroup group)
        let exampleEntries =
            Examples.templates
            |> List.map (fun template ->
                let page =
                    DocumentationPage.create (template.path.Trim('/').Replace('/', '-')) template.name
                    |> DocumentationPage.withDescription template.description
                let brand = if template.template = Examples.Template.Ecommerce then "ACKMX" else "Geldos"
                DocsSearchEntry.create template.path page [ "example"; "examples"; brand ]
                |> DocsSearchEntry.withGroup "Examples"
                |> DocsSearchEntry.inNewTab)
        DocsSearch.index (pageEntries @ exampleEntries)

    // The registered pages and their search metadata are immutable for the life of the host.
    let private catalogSearch = lazy (searchIndex Registry.navigation)

    let private prepareResolvedPage
        (appMode: AppMode option)
        (sections: NavSection list)
        (registration: DocPage)
        (docsPage: DocumentationPageConfig)
        =
        let search = if obj.ReferenceEquals(sections, Registry.navigation) then catalogSearch.Value else searchIndex sections
        let site = site sections search

        let docsPage =
            docsPage
            |> DocumentationPage.withMetadata
                { docsPage.metadata with
                    canonicalUrl =
                        docsPage.metadata.canonicalUrl
                        |> Option.orElseWith (fun () ->
                            site.baseUrl
                            |> Option.map (fun baseUrl -> baseUrl.TrimEnd('/') + registration.path))
                    socialImage = Some "https://fve.meiermade.com/social-card.png" }

        let docsPage =
            pager sections registration.id
            |> Option.map (fun value -> DocumentationPage.withPager value docsPage)
            |> Option.defaultValue docsPage

        let sideNavItems = navigation sections
        let breadcrumbs = Navigation.breadcrumbs sideNavItems site.homeId docsPage.activeId
        let renderMode = appMode |> Option.map Fullscreen |> Option.defaultValue Embedded
        site, sideNavItems, breadcrumbs, renderMode, docsPage

    let pagePatch appMode sections registration docsPage =
        let site, nav, crumbs, mode, page =
            prepareResolvedPage appMode sections registration (docsPage |> Option.defaultWith (fun () -> resolvePage registration))
        fragment {
            DocsView.navigationRootWithNavigation site crumbs nav mode page
            DocsView.documentMetadata site page
        }

    let private renderResolvedPage nonce appMode sections registration docsPage =
        let site, sideNavItems, breadcrumbs, renderMode, docsPage =
            prepareResolvedPage appMode sections registration docsPage

        let assets = { site.assets with nonce = nonce }

        DocsView.documentWithNavigation { site with assets = assets } breadcrumbs sideNavItems renderMode docsPage

    let renderPage sections registration =
        renderResolvedPage None None sections registration (resolvePage registration)

    let documentWithContentAndNonce nonce sections registration page root =
        let site, _, _, _, page = prepareResolvedPage None sections registration page

        let site =
            { site with
                assets = { site.assets with nonce = nonce } }

        DocsView.documentWithContent site page root

    let documentWithContent sections registration page root =
        documentWithContentAndNonce None sections registration page root

    let document sections page = renderPage sections page

    let documentForWithNonce nonce appMode sections page =
        renderResolvedPage nonce appMode sections page (resolvePage page)

    let documentFor appMode sections page =
        documentForWithNonce None appMode sections page

    let documentWithPage sections registration docsPage =
        renderResolvedPage None None sections registration docsPage

    let documentWithPageForAndNonce nonce appMode sections registration docsPage =
        renderResolvedPage nonce appMode sections registration docsPage

    let documentWithPageFor appMode sections registration docsPage =
        documentWithPageForAndNonce None appMode sections registration docsPage

    let notFound nonce path =
        let registration =
            { id = "not-found"
              path = path
              aliases = []
              navLabel = "Page not found"
              category = ""
              title = "Page not found"
              browserTitle = "Page not found · FSharp.ViewEngine"
              nodes = [] }

        let page =
            DocumentationPage.create registration.id registration.title
            |> DocumentationPage.withDescription "The requested page could not be found."
            |> DocumentationPage.withLead [
                div {
                    _class "flex flex-wrap gap-4"
                    fveLink { _href "/components"; "Browse components" }
                    fveLink { _href "/"; "Go home" }
                }
            ]
            |> DocumentationPage.withMetadata
                { DocsPageMetadata.defaults with
                    browserTitle = Some registration.browserTitle
                    noIndex = true }

        let site, sideNavItems, _, renderMode, page =
            prepareResolvedPage None Registry.navigation registration page

        let site = { site with assets = { site.assets with nonce = nonce } }
        let breadcrumbs: Breadcrumb list =
            [ { label = "Home"; href = Some "/" }
              { label = registration.title; href = None } ]

        DocsView.documentWithNavigation site breadcrumbs sideNavItems renderMode page
