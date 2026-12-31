namespace FSharp.ViewEngine.Components

open System
open FSharp.ViewEngine
open type Html
open type Datastar

/// <category>side-nav</category>
[<RequireQualifiedAccess>]
type SideNavWidth =
    | Narrow
    | Standard
    | Wide

type internal SideNavPartElement(kind: string, attributes: HtmlAttribute list, children: HtmlElement list) =
    inherit HtmlElement()
    member _.Kind = kind
    member _.Attributes = attributes
    member _.Children = children

    override _.Render _ =
        invalidOp "Side-navigation parts belong inside fveSideNav."

type internal SideNavConfig =
    { id: string
      label: string
      persistenceKey: string
      width: SideNavWidth
      current: string option
      destinations: string list
      topBar: SideNavPartElement option
      header: HtmlElement option
      body: SideNavPartElement
      footer: HtmlElement option
      attributes: HtmlAttribute list }

module internal SideNavView =
    let id (config: SideNavConfig) = config.id
    let label (config: SideNavConfig) = config.label
    let headerLabel (config: SideNavConfig) =
        config.topBar |> Option.bind (fun bar -> ComponentElement.value "label" bar.Attributes) |> Option.defaultValue config.label

    let current (config: SideNavConfig) = config.current
    let destinations (config: SideNavConfig) = config.destinations
    let width (config: SideNavConfig) = config.width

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

        let renderBody (part: SideNavPartElement) =
            let hasIcons = part.Children |> List.exists (function :? Tree.Element as tree -> Tree.hasIcons tree.Items | _ -> false)
            nav {
                _ariaLabel config.label
                _attr ("data-fve-side-nav-body", "true")
                _class (ComponentHtml.classes [
                    Panel.body
                    "flex-1 overflow-x-hidden"
                    if hasIcons then "px-2 py-3" else "p-3"
                    ComponentContent.classes part.Attributes ])
                for attribute in ComponentHtml.safeAttributes ["class"; "aria-label"] part.Attributes do attribute
                // Only count trees: desktop and mobile may have different surrounding content.
                let mutable treeIndex = 0
                for child in part.Children do
                    match child with
                    | :? Tree.Element as tree ->
                        let index = treeIndex
                        treeIndex <- treeIndex + 1
                        let owner = if index = 0 then config.id else $"{config.id}-tree-{index}"
                        Tree.render (Some (owner, index)) config.current hiddenWhenCollapsed config.label tree.Attributes tree.Items
                    | _ -> child
            }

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

            match config.topBar with
            | Some bar ->
                div {
                    _attr ("data-fve-side-nav-top-bar", "true")
                    _class ("flex min-h-[var(--fve-shell-bar-min-height)] shrink-0 items-center gap-3 border-b border-[var(--fve-border)] px-4 " + ComponentContent.classes bar.Attributes)
                    for attr in ComponentHtml.safeAttributes ["class"; "label"] bar.Attributes do attr
                    div {
                        _class "min-w-0 flex-1"
                        if bar.Children.IsEmpty then
                            strong { _class "truncate text-sm font-semibold"; headerLabel config }
                        else
                            yield! bar.Children
                    }
                    closeControl |> Option.defaultValue empty
                }
            | None -> ()

            yield! Option.toList config.header
            renderBody config.body
            yield! Option.toList config.footer
        }

type internal SideNavElement(config: SideNavConfig) =
    inherit HtmlElement()
    member _.Config = config

    override _.Render output =
        (SideNavView.render
            (ComponentHtml.classes
                [ "flex h-full min-h-0 flex-col border-r border-[var(--fve-border)] bg-[var(--fve-background)] text-[var(--fve-text)] in-[fve-drawer]:border-r-0 in-[fve-drawer]:bg-transparent"
                  SideNavView.standaloneWidthClass config ])
            [] None None config).Render output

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
        if kind = "top-bar" && (List.isEmpty children || (ComponentElement.value "label" attributes).IsSome) then
            ComponentElement.required "label" attributes |> ignore
        SideNavPartElement(kind, attributes, children) :> HtmlElement

    let render attributes (children: HtmlElement list) =
        let id = ComponentElement.required "id" attributes

        if id |> Seq.exists Char.IsWhiteSpace then
            invalidArg "id" "A stable side-navigation ID without whitespace is required."

        let parts =
            children |> List.fold (fun parts child ->
                match child with
                | :? NoopElement -> parts
                | :? SideNavPartElement as part ->
                    if Map.containsKey part.Kind parts then
                        invalidArg "children" $"Side navigation accepts only one {part.Kind}."
                    Map.add part.Kind part parts
                | _ -> invalidArg "children" "Place content inside fveSideNavTopBar, fveSideNavHeader, fveSideNavBody or fveSideNavFooter.") Map.empty

        let body =
            match Map.tryFind "body" parts with
            | Some part -> part
            | None -> invalidArg "children" "Side navigation requires fveSideNavBody."

        let fixedRegion kind (classes: string) =
            Map.tryFind kind parts
            |> Option.map (fun part ->
                ComponentElement.render "div" [ _data ("fve-side-nav-" + kind, "true"); _class classes ] part.Attributes part.Children)

        let rec links (item: Tree.Node) =
            [ yield! item.Destination |> Option.toList
              for child in item.Children do yield! links child ]

        let destinations =
            body.Children |> List.collect (function :? Tree.Element as tree -> List.collect links tree.Items | _ -> [])
        if destinations.Length <> (List.distinct destinations).Length then
            invalidArg "children" "Side-navigation destinations must be unique."
        let current = ComponentElement.value "value" attributes
        if current |> Option.exists (fun href -> not (List.contains href destinations)) then
            invalidArg "value" "The current destination must exist in the navigation tree."

        let config =
            { id = id
              label = ComponentElement.required "aria-label" attributes
              current = current
              destinations = destinations
              topBar = Map.tryFind "top-bar" parts
              header = fixedRegion "header" Panel.header
              body = body
              footer = fixedRegion "footer" Panel.footer
              persistenceKey = ComponentElement.value "persistence-key" attributes |> Option.defaultValue id
              width =
                  match ComponentElement.choice "width" "wide" [ "narrow"; "standard"; "wide" ] attributes with
                  | "narrow" -> SideNavWidth.Narrow
                  | "standard" -> SideNavWidth.Standard
                  | _ -> SideNavWidth.Wide
              attributes = ComponentHtml.safeAttributes [ "id"; "aria-label"; "value"; "width"; "persistence-key" ] attributes }

        SideNavElement(config) :> HtmlElement

/// <category>side-nav</category>
[<AutoOpen>]
module SideNavDsl =
    let fveSideNav = ComponentElementBuilder(SideNavElements.render)
    /// Optional fixed bar aligned with fvePageTopBar. Supply content or a short _label.
    let fveSideNavTopBar = ComponentElementBuilder(SideNavElements.part "top-bar")
    /// Optional fixed content below the top bar, such as a workspace picker.
    let fveSideNavHeader = ComponentElementBuilder(SideNavElements.part "header")
    /// Required scrolling region. Direct fveTree children inherit the navigation's current destination.
    let fveSideNavBody = ComponentElementBuilder(SideNavElements.part "body")
    /// Optional fixed content below the scrolling body, such as a profile link.
    let fveSideNavFooter = ComponentElementBuilder(SideNavElements.part "footer")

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
