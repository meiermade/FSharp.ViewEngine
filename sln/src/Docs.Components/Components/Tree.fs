namespace FSharp.ViewEngine.Components

open System
open FSharp.ViewEngine
open type Html
open type Datastar

module internal Tree =
    type Kind = Label | Link | Button | Choice | Section

    type Node(kind:Kind, label:string, attrs:HtmlAttribute list, parts:Map<string,HtmlElement>, body:HtmlElement list,
              children:Node list, ?branch:HtmlAttribute list, ?content:HtmlAttribute list) =
        inherit HtmlElement()
        member _.Kind = kind
        member _.Label = label
        member _.Attributes = attrs
        member _.Parts = parts
        member _.Body = body
        member _.Children = children
        member _.Branch = branch
        member _.Content = defaultArg content []
        member _.Disabled =
            ["disabled";"aria-disabled"] |> List.exists (fun key -> ComponentElement.attribute key attrs |> Option.exists (fun a -> a.Value <> ValueSome "false"))
        member this.Destination = if kind = Link && not this.Disabled then ComponentElement.value "href" attrs else None
        override _.Render _ = invalidOp "Tree items belong inside a tree."

    let nodes (children:HtmlElement list) =
        children |> List.choose (function
            | :? Node as node -> Some node
            | :? NoopElement -> None
            | _ -> invalidArg "children" "Use tree items, branches or sections.")

    let item kind attrs children =
        let parts, body = ComponentParts.split "TreeItem" children
        let label =
            match ComponentElement.value "label" attrs with
            | None -> ComponentContent.plainText "Rich tree items without _label" body
            | Some label -> label
        if String.IsNullOrWhiteSpace label then invalidArg "label" "A tree item requires a label."
        if kind = Link then ComponentElement.required "href" attrs |> ignore
        elif ComponentElement.attribute "href" attrs |> Option.isSome then invalidArg "href" "Use fveTreeLinkItem for navigation."
        if kind = Choice then ComponentElement.required "value" attrs |> ignore
        if kind = Label && ComponentElement.attribute "data-on:click" attrs |> Option.isSome then
            invalidArg "children" "Use fveTreeButtonItem for actions."
        Node(kind,label,attrs,parts,body,[]) :> HtmlElement

    let section attrs children =
        let items = nodes children
        if items.IsEmpty then invalidArg "children" "A tree section requires children."
        Node(Section, ComponentElement.required "label" attrs, attrs, Map.empty, [], items) :> HtmlElement

    type BranchContent(attrs:HtmlAttribute list, items:Node list, render:unit -> HtmlElement) =
        inherit HtmlElement()
        member _.Attributes = attrs
        member _.Items = items
        override _.Render writer = (render ()).Render writer

    let branch attrs children =
        let parts, body = ComponentParts.split "TreeBranch" children
        if parts.ContainsKey "collapsed" <> parts.ContainsKey "expanded" then
            invalidArg "children" "Supply both collapsed and expanded icons."
        match ComponentElement.value "expanded-signal" attrs with
        | Some signal when not (Text.RegularExpressions.Regex.IsMatch(signal, "^[a-zA-Z_][a-zA-Z0-9_]*$")) ->
            invalidArg "signal" "An expansion signal must be a valid Datastar identifier."
        | _ -> ()
        match body with
        | [ (:? Node as row); (:? BranchContent as content) ] when row.Kind <> Section && row.Branch.IsNone ->
            let decorations = Map.fold (fun state key value -> Map.add key value state) row.Parts parts
            Node(row.Kind,row.Label,row.Attributes,decorations,row.Body,content.Items,branch=attrs,content=content.Attributes) :> HtmlElement
        | _ -> invalidArg "children" "A branch requires one tree item followed by fveTreeBranchContent."

    let decoration owner key attrs children =
        let body = if List.isEmpty attrs then ComponentContent.fragment children else ComponentElement.render "span" [] attrs children
        ComponentPart(owner,key,body) :> HtmlElement

    let rec hasIcons (items:Node list) = items |> List.exists (fun item -> item.Parts.ContainsKey "icon" || hasIcons item.Children)

    let private rowClasses =
        "flex min-h-[var(--fve-navigation-min-height,2rem)] min-w-0 flex-1 items-center rounded-[var(--fve-radius-control)] py-[var(--fve-navigation-padding-block,0.375rem)] text-left text-sm leading-5 font-semibold no-underline text-[var(--fve-muted-text)] aria-pressed:bg-[var(--fve-brand-subtle)] aria-pressed:text-[var(--fve-brand-text)] aria-[current=page]:bg-[var(--fve-brand-subtle)] aria-[current=page]:text-[var(--fve-brand-text)]"

    let private interactive =
        "cursor-pointer outline-none transition-colors focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-[var(--fve-brand-ring)] hover:bg-[var(--fve-hover-wash)] hover:text-[var(--fve-text)]"

    let private guide = "ml-[calc(1rem-0.5px)] mt-0.5 grid min-w-0 gap-px border-l border-[var(--fve-border)] pl-1"
    let private chevron = raw """<svg viewBox="0 0 20 20" fill="currentColor"><path fill-rule="evenodd" d="M7.21 4.96a.75.75 0 0 1 1.06 0l4.51 4.51a.75.75 0 0 1 0 1.06l-4.51 4.51a.75.75 0 1 1-1.06-1.06L11.19 10 7.21 6.02a.75.75 0 0 1 0-1.06Z" clip-rule="evenodd"/></svg>"""

    let private rows owner current selected (hidden:HtmlAttribute list) (items:Node list) =
        let icons = hasIcons items
        let navigation = Option.isSome owner
        let groupPrefix =
            match owner with
            | Some (_, index) when index > 0 -> $"tree-{index}:"
            | _ -> ""
        let isCurrent (item:Node) =
            match current with
            | Some href -> item.Destination = Some href
            | None -> ComponentElement.value "aria-current" item.Attributes = Some "page"
        let rec containsCurrent (item:Node) = isCurrent item || List.exists containsCurrent item.Children
        let rec renderItem path (item:Node) : HtmlElement =
            let branchAttrs = defaultArg item.Branch []
            let attr key = ComponentElement.value key branchAttrs
            let parent = item.Branch.IsSome
            let id =
                ComponentElement.value "id" (if parent then branchAttrs else item.Attributes)
                |> Option.orElseWith (fun () -> owner |> Option.map (fun (name, _) -> name + "-item-" + path))
            let contentId = ComponentElement.value "id" item.Content |> Option.orElseWith (fun () -> id |> Option.map (fun key -> key + "-children"))
            let customToggle = item.Parts.ContainsKey "collapsed"
            let expanded = attr "expanded" = Some "true" || containsCurrent item
            let attrs = ComponentHtml.safeAttributes ["id";"label";"href";"value";"type";"disabled";"aria-disabled";"aria-current";"aria-label";"title";"class"] item.Attributes
            let classes = ComponentHtml.classes [
                rowClasses
                if item.Disabled then "cursor-default opacity-50"
                elif item.Kind = Label then "cursor-default"
                else interactive
                if customToggle then "ps-10 pe-2 gap-3"
                elif parent then "ps-8 pe-2.5 gap-2"
                elif icons then "px-2 gap-3"
                else "pl-3 pr-2.5 gap-1"
                ComponentContent.classes item.Attributes ]
            let row = [
                match ComponentElement.value "id" item.Attributes, id with
                | Some key, _ -> _id key
                | None, Some key -> _id (if parent then key + "-destination" else key)
                | _ -> ()
                if item.Kind <> Label then _ariaLabel item.Label
                _data ("fve-hint", item.Label); _data ("tree-control", "")
                if isCurrent item then _ariaCurrent "page"
                _class classes
                yield! attrs ]
            let label = fragment {
                match Map.tryFind "icon" item.Parts with
                | Some icon -> span { _ariaHidden true; _class "flex size-5 shrink-0 items-center justify-center [&>svg]:size-5"; icon }
                | None when icons && not customToggle ->
                    span {
                        for a in hidden do a
                        _ariaHidden true; _class "size-5 shrink-0"
                    }
                | None -> ()
                span {
                    for a in hidden do a
                    _data ("fve-hint-label", ""); _class "min-w-0 flex-1 whitespace-normal [overflow-wrap:anywhere]"
                    if not item.Body.IsEmpty then yield! item.Body else text item.Label
                }
                for badge in Map.tryFind "badge" item.Parts |> Option.toList do
                    span {
                        for a in hidden do a
                        _class "shrink-0"; badge
                    }
            }
            let children () = item.Children |> List.mapi (fun i -> renderItem (path + "-" + string i))
            li {
                if item.Kind = Section then
                    _class "mt-5 first:mt-0"
                    Html.section {
                        for key in Option.toList id do _id (key + "-section")
                        for a in attrs do a
                        h2 {
                            for key in Option.toList id do _id key
                            for a in hidden do a
                            _class (ComponentHtml.classes ["pr-2.5 pb-2 text-xs font-medium text-[var(--fve-muted-text)]"; if icons then "pl-2" else "pl-3"])
                            item.Label
                        }
                        ul {
                            for key in Option.toList id do _id (key + "-children")
                            _role "list"; _ariaLabel item.Label; _class "grid min-w-0 gap-px"
                            yield! children ()
                        }
                    }
                else
                    _class "relative min-w-0"; _data ("tree-node", item.Label)
                    div {
                        _class "flex min-w-0 items-center gap-1"
                        match item.Kind with
                        | Link when not item.Disabled ->
                            fveLink {
                                _variant LinkVariant.Plain; _href (ComponentElement.required "href" item.Attributes)
                                for a in row do a
                                label
                            }
                        | Button | Choice ->
                            button {
                                _type "button"; _disabled item.Disabled
                                for a in row do a
                                if item.Kind = Button then
                                    for value in ComponentElement.value "value" item.Attributes |> Option.toList do _value value
                                else
                                    let key = ComponentElement.required "value" item.Attributes
                                    _data ("tree-value",key); _ariaPressed (Some key = selected)
                                label
                            }
                        | _ ->
                            span {
                                for a in row do a
                                if item.Kind = Link then _role "link"
                                if item.Disabled then _ariaDisabled true
                                label
                            }
                        for action in Map.tryFind "action" item.Parts |> Option.toList do
                            span {
                                for a in hidden do a
                                _data ("fve-side-nav-action", ""); _class "shrink-0"; action
                            }
                    }
                    if parent then
                        fveCollapsible {
                            _expanded expanded; _ariaLabel item.Label; _class "[&:not([open])>ul]:hidden"
                            for key in Option.toList id do _id (key + "-group")
                            for a in ComponentHtml.safeAttributes ["id";"expanded";"expanded-signal";"aria-label"] branchAttrs do a
                            if navigation then
                                _data ("fve-side-nav-group", attr "id" |> Option.defaultValue (groupPrefix + path + ":" + item.Label))
                                _data ("fve-side-nav-default-open", if expanded then "true" else "false")
                            for signal in attr "expanded-signal" |> Option.toList do
                                _data ("fve-side-nav-external", "")
                                _attr ("data-signals__ifmissing", $"{{{signal}: {string expanded |> _.ToLowerInvariant()}}}")
                                _dataAttr ("open", $"${signal}")
                                _dataOn ("fve-side-nav-toggle", $"${signal} = evt.detail.open")
                            fveCollapsibleTrigger {
                                for key in Option.toList id do _id key
                                for key in Option.toList contentId do _ariaControls key
                                _ariaLabel ("Toggle " + item.Label + (if navigation then " section" else ""))
                                if navigation then _ariaExpanded expanded
                                _class "absolute start-1 top-[calc(var(--fve-navigation-min-height,2rem)/2)] grid size-6 -translate-y-1/2 cursor-pointer list-none place-items-center rounded-md outline-none hover:bg-[var(--fve-hover-wash)] active:bg-[var(--fve-pressed-wash)] focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-[var(--fve-brand-ring)] [&::-webkit-details-marker]:hidden [li:has(>div>:is([aria-pressed=true],[aria-current=page]))>details>&]:text-[var(--fve-brand-text)]"
                                for a in hidden do a
                                if customToggle then
                                    span { _ariaHidden true; _class "grid size-5 place-items-center [[open]>summary>&]:hidden [&>svg]:size-5"; item.Parts["collapsed"] }
                                    span { _ariaHidden true; _class "hidden size-5 place-items-center [[open]>summary>&]:grid [&>svg]:size-5"; item.Parts["expanded"] }
                                else
                                    span { _ariaHidden true; _class "size-4 shrink-0 [[open]>summary>&]:rotate-90 [&>svg]:size-4"; chevron }
                            }
                            Collapsible.part "content" "ul" [
                                for key in Option.toList contentId do _id key
                                _role "list"; _class guide; yield! hidden
                                yield! ComponentHtml.safeAttributes ["id"] item.Content ] (children ())
                        }
            }
        items |> List.mapi (fun i -> renderItem (string i))

    let content attrs children =
        let items = nodes children
        if items.IsEmpty then invalidArg "children" "A tree branch requires children."
        BranchContent(attrs,items,fun () -> ComponentElement.render "ul" [_class guide; _role "list"] attrs (rows None None None [] items)) :> HtmlElement

    let render (owner:(string * int) option) current hidden (name:string) attrs items =
        let search = ComponentElement.value "searchable" attrs = Some "true"
        ComponentElement.render "fve-tree" [_class "block min-w-0"] (ComponentHtml.safeAttributes ["searchable";"aria-label"] attrs) [
            if search then
                input {
                    _type "search"; _ariaLabel ("Search " + name); _placeholder ("Search " + name)
                    _class "mb-2 w-full rounded-[var(--fve-radius-control)] border border-[var(--fve-border)] bg-[var(--fve-surface)] px-3 py-1.5 text-sm"
                }
            ul {
                _role "list"; _class "grid min-w-0 gap-px"
                if owner.IsNone then _ariaLabel name
                yield! rows owner current (ComponentElement.value "value" attrs) hidden items
            }
            if search then p { _hidden true; _role "status"; _class "p-2 text-sm text-[var(--fve-muted-text)]"; "No matching items" }
        ]

    type Element(attrs, items) =
        inherit HtmlElement()
        member _.Attributes = attrs
        member _.Items = items
        override _.Render writer =
            (render None None [] (ComponentElement.required "aria-label" attrs) attrs items).Render writer

/// <category>tree</category>
[<AutoOpen>]
module TreeDsl =
    let fveTree = ComponentElementBuilder(fun attrs children -> Tree.Element(attrs, Tree.nodes children) :> HtmlElement)
    let fveTreeSection = ComponentElementBuilder(Tree.section)
    let fveTreeBranch = ComponentElementBuilder(Tree.branch)
    let fveTreeBranchContent = ComponentElementBuilder(Tree.content)
    let fveTreeLabelItem = ComponentElementBuilder(Tree.item Tree.Label)
    let fveTreeLinkItem = ComponentElementBuilder(Tree.item Tree.Link)
    let fveTreeButtonItem = ComponentElementBuilder(Tree.item Tree.Button)
    let fveTreeChoiceItem = ComponentElementBuilder(Tree.item Tree.Choice)
    let fveTreeItemIcon = ComponentElementBuilder(Tree.decoration "TreeItem" "icon")
    let fveTreeItemBadge = ComponentElementBuilder(Tree.decoration "TreeItem" "badge")
    let fveTreeItemActions = ComponentElementBuilder(Tree.decoration "TreeItem" "action")
    let fveTreeBranchCollapsedIcon = ComponentElementBuilder(Tree.decoration "TreeBranch" "collapsed")
    let fveTreeBranchExpandedIcon = ComponentElementBuilder(Tree.decoration "TreeBranch" "expanded")
