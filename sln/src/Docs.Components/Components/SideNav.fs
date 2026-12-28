namespace FSharp.ViewEngine.Components

open System
open FSharp.ViewEngine
open type Html
open type Datastar

/// <category>side-nav</category>
[<NoEquality; NoComparison>]
type internal SideNavHeaderConfig =
    private
        { label: string
          content: HtmlElement
          compactContent: HtmlElement option
          attributes: HtmlAttribute list }

/// <category>side-nav</category>
[<RequireQualifiedAccess>]
module internal SideNavHeader =
    let create label =
        if String.IsNullOrWhiteSpace label then
            invalidArg (nameof label) "An accessible side-navigation header label is required."

        { label = label
          content =
            strong {
                _class "truncate text-sm font-semibold text-[var(--fve-text)]"
                label
            }
          compactContent = None
          attributes = [] }

[<NoEquality; NoComparison>]
type private SideNavRowDestination =
    | Link of string
    | Menu of HtmlElement

/// <category>side-nav</category>
[<NoEquality; NoComparison>]
type internal SideNavRowConfig =
    private
        { label: string
          body: HtmlElement option
          destination: SideNavRowDestination
          leading: HtmlElement option
          description: string option
          trailing: HtmlElement option
          current: bool
          attributes: HtmlAttribute list }

/// <summary>A full-width link or menu row for the navigation context.</summary>
/// <category>side-nav</category>
[<RequireQualifiedAccess>]
module internal SideNavRow =
    let private create label destination =
        if String.IsNullOrWhiteSpace label then
            invalidArg (nameof label) "A side-navigation row label is required."

        { label = label
          body = None
          destination = destination
          leading = None
          description = None
          trailing = None
          current = false
          attributes = [] }

    let link destination label = create label (Link destination)
    let menu menu label = create label (Menu menu)

    let render (row: SideNavRowConfig) =
        let body menu =
            span {
                _class "flex min-w-0 w-full items-center gap-3"

                match row.leading with
                | Some leading ->
                    span {
                        _ariaHidden true
                        _class "flex min-w-5 shrink-0 items-center justify-center [&>svg]:size-5"
                        leading
                    }
                | None -> ()

                span {
                    _class "min-w-0 flex-1 text-left"

                    span {
                        _class "block truncate"
                        row.body |> Option.defaultWith (fun () -> Html.text row.label)
                    }

                    match row.description with
                    | Some description ->
                        span {
                            _class "block truncate text-xs leading-4 font-normal text-[var(--fve-muted-text)]"
                            description
                        }
                    | None -> ()
                }

                match row.trailing with
                | Some trailing ->
                    span {
                        _class "flex shrink-0 items-center"
                        trailing
                    }
                | None -> ()

                if menu then
                    span {
                        _ariaHidden true
                        _class "size-4 shrink-0"

                        raw
                            """<svg viewBox="0 0 20 20" fill="currentColor"><path fill-rule="evenodd" d="M5.22 7.22a.75.75 0 0 1 1.06 0L10 10.94l3.72-3.72a.75.75 0 1 1 1.06 1.06l-4.25 4.25a.75.75 0 0 1-1.06 0L5.22 8.28a.75.75 0 0 1 0-1.06Z" clip-rule="evenodd"/></svg>"""
                    }
            }

        match row.destination with
        | Link destination ->
            a {
                _href destination

                if row.current then
                    _ariaCurrent "page"

                _class (
                    ComponentHtml.classes
                        [ ComponentHtml.popupControlClasses
                          "flex min-h-10 w-full shrink-0 items-center px-4 py-2 text-sm leading-5 font-semibold no-underline [&:not([readonly])]:not-disabled:not-aria-disabled:not-aria-busy:hover:bg-[linear-gradient(var(--fve-hover-wash),var(--fve-hover-wash))] [&:not([readonly])]:not-disabled:not-aria-disabled:not-aria-busy:active:bg-[linear-gradient(var(--fve-pressed-wash),var(--fve-pressed-wash))] "
                          if row.current then
                              "bg-[var(--fve-brand-subtle)] text-[var(--fve-brand-text)]"
                          else
                              "text-[var(--fve-text)]"
                          ComponentContent.classes row.attributes ]
                )

                for attribute in ComponentHtml.safeAttributes [ "href"; "aria-current"; "class" ] row.attributes do
                    attribute

                body false
            }
        | Menu menu ->
            match menu with
            | :? DropdownMenuElement as menu ->
                menu.Config
                |> DropdownMenu.withRowTrigger (
                    DropdownMenuTrigger.create
                        row.attributes
                        [ ComponentControlElement(
                              [],
                              (fun attributes ->
                                  ComponentElement.render
                                      "button"
                                      [ _class
                                            "flex min-h-10 w-full items-center rounded-none px-4 py-2 text-left text-sm leading-5 font-semibold text-[var(--fve-text)] [&:not([readonly])]:not-disabled:not-aria-disabled:not-aria-busy:hover:bg-[linear-gradient(var(--fve-hover-wash),var(--fve-hover-wash))] [&:not([readonly])]:not-disabled:not-aria-disabled:not-aria-busy:active:bg-[linear-gradient(var(--fve-pressed-wash),var(--fve-pressed-wash))] " ]
                                      attributes
                                      [ body true ]),
                              NoopElement()
                          ) ]
                )
                |> DropdownMenu.render
            | _ -> invalidArg "menu" "A navigation menu row requires fveDropdownMenu content."

/// <category>side-nav</category>
[<RequireQualifiedAccess>]
type SideNavWidth =
    | Narrow
    | Standard
    | Wide

/// <category>side-nav</category>
[<NoEquality; NoComparison>]
type internal SideNavContentConfig =
    private
        { items: Tree.Node list
          attributes: HtmlAttribute list }

/// <summary>Ordered links, sections, and groups for the independently scrolling content slot.</summary>
/// <category>side-nav</category>
[<RequireQualifiedAccess>]
module internal SideNavContent =
    let destinations items =
        let rec destinationsFor (item: Tree.Node) =
            [ yield! item.Destination |> Option.toList
              for child in item.Children do
                  yield! destinationsFor child ]

        items |> List.collect destinationsFor

    let create items =
        let destinations = destinations items

        if destinations.Length <> (destinations |> List.distinct |> List.length) then
            invalidArg (nameof items) "Side-navigation destinations must be unique."

        { items = items; attributes = [] }

/// <category>side-nav</category>
[<NoEquality; NoComparison>]
type internal SideNavConfig =
    private
        { id: string
          label: string
          persistenceKey: string
          header: SideNavHeaderConfig option
          current: string option
          content: SideNavContentConfig option
          width: SideNavWidth
          context: HtmlElement option
          mobileContext: HtmlElement option
          attributes: HtmlAttribute list }

module internal SideNavView =
    let id (config: SideNavConfig) = config.id
    let label (config: SideNavConfig) = config.label

    let headerLabel (config: SideNavConfig) =
        config.header |> Option.map _.label |> Option.defaultValue config.label

    let items (config: SideNavConfig) =
        config.content |> Option.map _.items |> Option.defaultValue []

    let current (config: SideNavConfig) = config.current

    let destinations config = items config |> SideNavContent.destinations

    let width (config: SideNavConfig) = config.width
    let mobileContext (config: SideNavConfig) = config.mobileContext

    let standaloneWidthClass (config: SideNavConfig) =
        match config.width with
        | SideNavWidth.Narrow -> "w-48"
        | SideNavWidth.Standard -> "w-60"
        | SideNavWidth.Wide -> "w-64"

    let render
        (className: string)
        (attributes: HtmlAttribute list)
        (closeControl: HtmlElement option)
        (collapsedExpression: string option)
        (config: SideNavConfig)
        =
        let hiddenWhenCollapsed =
            match collapsedExpression with
            | Some expression -> [ _dataClass ("hidden", expression) ]
            | None -> []

        let reserveLeading = Tree.hasIcons (items config)

        (Html.el "fve-side-nav") {
            _id config.id
            _role "complementary"
            if ComponentElement.value "aria-label" (config.attributes @ attributes) = None then
                _ariaLabel (config.label + " sidebar")
            _attr ("persistence-key", config.persistenceKey)

            _class (
                ComponentHtml.classes
                    [ className
                      ComponentContent.classes config.attributes
                      ComponentContent.classes attributes ]
            )

            match collapsedExpression with
            | Some expression -> _dataAttr ("data-fve-collapsed", $"{expression} ? 'true' : 'false'")
            | None -> ()

            for attribute in
                ComponentElement.attributes (config.attributes @ attributes)
                |> ComponentHtml.safeAttributes [ "id"; "class" ] do
                attribute

            match config.header with
            | Some header ->
                div {
                    _attr ("data-fve-side-nav-header", "true")

                    _class (
                        "shrink-0 border-b border-[var(--fve-border)] "
                        + ComponentContent.classes header.attributes
                    )

                    for attribute in
                        ComponentHtml.safeAttributes [ "class"; "data-fve-side-nav-header" ] header.attributes do
                        attribute

                    div {
                        _class "flex min-h-[calc(var(--fve-shell-bar-min-height)-1px)] items-center gap-3 px-4"

                        div {
                            _class "min-w-0 flex-1"

                            div {
                                for attribute in hiddenWhenCollapsed do
                                    attribute

                                header.content
                            }

                            match header.compactContent, collapsedExpression with
                            | Some content, Some expression ->
                                div {
                                    _dataClass ("hidden", $"!({expression})")
                                    _class "hidden"
                                    content
                                }
                            | _ -> ()
                        }

                        closeControl |> Option.defaultValue empty
                    }
                }
            | None -> ()

            match config.context with
            | Some context ->
                div {
                    for attribute in hiddenWhenCollapsed do
                        attribute

                    _attr ("data-fve-side-nav-context", "true")
                    _class "shrink-0 border-b border-[var(--fve-border)]"
                    context
                }
            | None -> ()

            nav {
                _ariaLabel config.label
                _attr ("data-fve-side-nav-content", "true")
                _class (
                    ComponentHtml.classes
                        [ "min-h-0 min-w-0 flex-1 overflow-x-hidden overflow-y-auto"
                          if config.content.IsSome then
                              if reserveLeading then "px-2 py-3" else "p-3"
                          config.content
                          |> Option.map (fun content -> ComponentContent.classes content.attributes)
                          |> Option.defaultValue "" ]
                )

                match config.content with
                | Some content ->
                    for attribute in
                        ComponentHtml.safeAttributes
                            [ "class"; "aria-label" ]
                            content.attributes do
                        attribute
                | None -> ()

                Tree.render (Some config.id) config.current hiddenWhenCollapsed config.label [] (items config)
            }
        }

/// <category>side-nav</category>
[<RequireQualifiedAccess>]
module internal SideNav =
    let create id label =
        if String.IsNullOrWhiteSpace id then
            invalidArg (nameof id) "A stable side-navigation ID is required."

        if String.IsNullOrWhiteSpace label then
            invalidArg (nameof label) "An accessible side-navigation label is required."

        { id = id
          label = label
          persistenceKey = id
          header = None
          current = None
          content = None
          width = SideNavWidth.Wide
          context = None
          mobileContext = None
          attributes = [] }

    let withCurrent current (config: SideNavConfig) =
        if not (SideNavView.destinations config |> List.contains current) then
            invalidArg (nameof current) "The current destination must exist in the side navigation."

        { config with current = Some current }

    let render config =
        SideNavView.render
            (ComponentHtml.classes
                [ "flex h-full min-h-0 flex-col border-r border-[var(--fve-border)] bg-[var(--fve-background)] text-[var(--fve-text)] in-[fve-drawer]:border-r-0 in-[fve-drawer]:bg-transparent"
                  SideNavView.standaloneWidthClass config ])
            []
            None
            None
            config

type internal SideNavPartElement(kind: string, attributes: HtmlAttribute list, children: HtmlElement list) =
    inherit HtmlElement()
    member _.Kind = kind
    member _.Attributes = attributes
    member _.Children = children

    override _.Render _ =
        invalidOp "Side-navigation parts belong inside fveSideNav."

type internal SideNavElement(config: SideNavConfig) =
    inherit HtmlElement()
    member _.Config = config

    override _.Render output =
        (SideNav.render config).Render output

/// <category>side-nav</category>
[<AutoOpen>]
module SideNavAttributes =
    type Html with
        static member _width(value: SideNavWidth) =
            Html._attr (
                "width",
                match value with
                | SideNavWidth.Narrow -> "narrow"
                | SideNavWidth.Standard -> "standard"
                | SideNavWidth.Wide -> "wide"
            )

        static member _expandedSignal(value: string) = Html._attr ("expanded-signal", value)

module internal SideNavElements =
    let configuration (element: HtmlElement) =
        match element with
        | :? SideNavElement as element -> element.Config
        | _ -> invalidArg "navigation" "Use fveSideNav."

    let part kind attributes children =
        if kind = "header" then
            ComponentElement.required "label" attributes |> ignore

        SideNavPartElement(kind, attributes, children) :> HtmlElement

    let private slot attributes children =
        if List.isEmpty attributes then
            ComponentContent.fragment children
        else
            ComponentElement.render "div" [] attributes children

    let decoration role attributes children =
        ComponentPart("SideNavDecoration", role, slot attributes children) :> HtmlElement

    let row attributes children =
        let parts, body = ComponentParts.split "SideNavDecoration" children

        let menus, contents =
            body
            |> List.partition (fun child ->
                match child with
                | :? DropdownMenuElement -> true
                | _ -> false)

        let label =
            ComponentElement.value "label" attributes
            |> Option.defaultWith (fun () ->
                ComponentContent.plainText "Rich side-navigation rows without _label" contents)

        let row =
            match ComponentElement.value "href" attributes, menus with
            | Some href, [] -> SideNavRow.link href label
            | None, [ menu ] -> SideNavRow.menu menu label
            | _ -> invalidArg "children" "A side-navigation row requires one native href or one fveDropdownMenu."

        { row with
            body =
                if contents.IsEmpty then
                    None
                else
                    Some(ComponentContent.fragment contents)
            leading = Map.tryFind "leading" parts
            trailing = Map.tryFind "trailing" parts
            description = ComponentElement.value "description" attributes
            current = ComponentElement.value "aria-current" attributes = Some "page"
            attributes = ComponentHtml.safeAttributes [ "label"; "description"; "href" ] attributes }
        |> SideNavRow.render

    let render attributes (children: HtmlElement list) =
        let id = ComponentElement.required "id" attributes

        if id |> Seq.exists Char.IsWhiteSpace then
            invalidArg "id" "A stable side-navigation ID without whitespace is required."

        let parts =
            children
            |> List.choose (function
                | :? SideNavPartElement as part -> Some part
                | :? NoopElement -> None
                | _ -> invalidArg "children" "Use side-navigation header, context and content parts.")

        let optional kind =
            match parts |> List.filter (fun part -> part.Kind = kind) with
            | [] -> None
            | [ part ] -> Some part
            | _ -> invalidArg "children" $"Side navigation accepts one {kind} part."

        let markup kind =
            optional kind |> Option.map (fun part -> slot part.Attributes part.Children)

        let content =
            optional "content"
            |> Option.map (fun part ->
                { SideNavContent.create (Tree.nodes part.Children) with
                    attributes = part.Attributes })

        let header =
            optional "header"
            |> Option.map (fun part ->
                let compact, body =
                    part.Children
                    |> List.partition (fun child ->
                        match child with
                        | :? SideNavPartElement as part -> part.Kind = "header-compact"
                        | _ -> false)

                let compact =
                    match compact with
                    | [] -> None
                    | [ (:? SideNavPartElement as part) ] -> Some(slot part.Attributes part.Children)
                    | _ -> invalidArg "children" "A navigation header accepts one compact part."

                let label = ComponentElement.required "label" part.Attributes
                let defaults = SideNavHeader.create label

                { defaults with
                    content =
                        if body.IsEmpty then
                            defaults.content
                        else
                            ComponentContent.fragment body
                    compactContent = compact
                    attributes = ComponentHtml.safeAttributes [ "label" ] part.Attributes })

        let config =
            { SideNav.create id (ComponentElement.required "aria-label" attributes) with
                persistenceKey = ComponentElement.value "persistence-key" attributes |> Option.defaultValue id
                width =
                    match ComponentElement.choice "width" "wide" [ "narrow"; "standard"; "wide" ] attributes with
                    | "narrow" -> SideNavWidth.Narrow
                    | "standard" -> SideNavWidth.Standard
                    | _ -> SideNavWidth.Wide
                content = content
                header = header
                context = markup "context"
                mobileContext = markup "mobile-context"
                attributes =
                    ComponentHtml.safeAttributes [ "id"; "aria-label"; "value"; "width"; "persistence-key" ] attributes }

        let config =
            ComponentElement.value "value" attributes
            |> Option.map (fun current -> SideNav.withCurrent current config)
            |> Option.defaultValue config

        SideNavElement(config) :> HtmlElement

/// <category>side-nav</category>
[<AutoOpen>]
module SideNavDsl =
    let fveSideNav = ComponentElementBuilder(SideNavElements.render)
    let fveSideNavHeader = ComponentElementBuilder(SideNavElements.part "header")

    let fveSideNavHeaderCompact =
        ComponentElementBuilder(SideNavElements.part "header-compact")

    /// Renders a Tree with the navigation shell's current route, compact mode and saved expansion.
    let fveSideNavContent = ComponentElementBuilder(SideNavElements.part "content")
    let fveSideNavContext = ComponentElementBuilder(SideNavElements.part "context")

    let fveSideNavMobileContext =
        ComponentElementBuilder(SideNavElements.part "mobile-context")

    let fveSideNavRow = ComponentElementBuilder(SideNavElements.row)

    let fveSideNavLeading =
        ComponentElementBuilder(SideNavElements.decoration "leading")

    let fveSideNavTrailing =
        ComponentElementBuilder(SideNavElements.decoration "trailing")

/// <summary>Optional first-paint restoration for native SideNav disclosures.</summary>
/// <category>side-nav</category>
[<RequireQualifiedAccess>]
module SideNavPreferences =
    /// Include once in the head, before the application module. The host owns its CSP nonce.
    /// Saved choices are per-tab; native server defaults remain when storage is unavailable.
    let assetsWithNonce nonce =
        script {
            match nonce with Some value -> _attr("nonce", value) | None -> ()
            raw """
(() => {
  const selector = 'details[data-fve-side-nav-group]:not([data-fve-side-nav-external])';
  const initialized = new WeakSet();
  const key = (host, group) => 'fve-side-nav:' + host.getAttribute('persistence-key') + ':group:' + group.dataset.fveSideNavGroup;
  const synchronize = group => group.querySelector(':scope > summary')?.setAttribute('aria-expanded', String(group.open));
  const restore = group => {
    const host = group.closest('fve-side-nav');
    if (!host || !group.matches(selector)) return;
    if (!initialized.has(group)) {
      initialized.add(group);
      try {
        const saved = sessionStorage.getItem(key(host, group));
        if (saved === 'true' || saved === 'false') group.open = saved === 'true';
      } catch {}
      // The module adopts this native state, including interaction before it loads.
      group.dataset.fveSideNavPrepared = key(host, group);
    }
    synchronize(group);
  };
  const observer = new MutationObserver(records => {
    for (const record of records) for (const node of record.addedNodes) {
      if (!(node instanceof Element)) continue;
      if (node.matches(selector)) restore(node);
      node.querySelectorAll(selector).forEach(restore);
      const group = node.closest(selector);
      if (group) restore(group);
    }
  });
  const toggle = event => {
    const group = event.target;
    if (!group.matches?.(selector)) return;
    restore(group);
    const host = group.closest('fve-side-nav');
    if (host?.getClientRects().length) try { sessionStorage.setItem(key(host, group), String(group.open)); } catch {}
    synchronize(group);
  };
  observer.observe(document.documentElement, {childList: true, subtree: true});
  document.addEventListener('toggle', toggle, true);
  document.addEventListener('DOMContentLoaded', () => {
    observer.disconnect();
    document.removeEventListener('toggle', toggle, true);
  }, {once: true});
})();
"""
        }

    /// Initialize first-paint disclosure restoration when no nonce is required.
    let assets () = assetsWithNonce None
