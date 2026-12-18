namespace FSharp.ViewEngine.Components

open System
open FSharp.ViewEngine
open type Html

/// <category>table</category>
[<RequireQualifiedAccess>]
type Surface = Panel | Plain

/// <category>table</category>
[<RequireQualifiedAccess>]
type MobileLayout = Scroll | Records

/// <category>table</category>
[<RequireQualifiedAccess>]
type Mobile = Field | Primary | Summary | Actions

/// <summary>Typed attributes for Table presentation.</summary>
/// <category>table</category>
[<AutoOpen>]
module TableAttributes =
    type Html with
        static member _surface(value:Surface) =
            Html._attr("surface", match value with Surface.Panel -> "panel" | Surface.Plain -> "plain")
        static member _mobileLayout(value:MobileLayout) =
            Html._attr("mobile-layout", match value with MobileLayout.Scroll -> "scroll" | MobileLayout.Records -> "records")
        static member _mobile(value:Mobile) =
            Html._attr("data-mobile-cell", match value with Mobile.Field -> "field" | Mobile.Primary -> "primary" | Mobile.Summary -> "summary" | Mobile.Actions -> "actions")
        static member _scrollRows(value:bool) = Html._attr("scroll-rows", if value then "true" else "false")
        static member _hoverRows(value:bool) = Html._attr("hover-rows", if value then "true" else "false")

module internal TableElements =
    // Keep the same native headings (including sort links) at every width.
    let private layout =
        ComponentHtml.classes [
            "@container/fve-table block w-full min-w-0 max-w-full [--fve-internal-table-background:var(--fve-background)] [&[surface=panel]]:[--fve-internal-table-background:var(--fve-surface)] [&[scroll-rows=true]]:flex [&[scroll-rows=true]]:min-h-0 [&[scroll-rows=true]]:flex-1 [&[scroll-rows=true]]:flex-col"
            "[&_.fve-table-grid]:w-full [&_.fve-table-grid]:border-collapse [&_.fve-table-grid_thead]:bg-[var(--fve-internal-table-background)] [&_.fve-table-grid_tr]:border-b [&_.fve-table-grid_tr]:border-[var(--fve-border)]"
            "[&_.fve-table-cell]:whitespace-nowrap [&_.fve-table-cell]:px-[var(--fve-table-padding-inline,0.75rem)] [&_.fve-table-cell]:py-[var(--fve-table-padding-block-compact,0.25rem)] [&[density=comfortable]_.fve-table-cell]:py-[var(--fve-table-padding-block-comfortable,0.75rem)]"
            "[&_.fve-table-row]:[--fve-internal-row-background:var(--fve-internal-table-background)] [&_.fve-table-row]:bg-[var(--fve-internal-row-background)] [&[hover-rows=true]>.fve-table-scroll>.fve-table-grid>tbody>.fve-table-row:not([data-selected=true]):hover]:[--fve-internal-row-background:var(--fve-table-row-hover,light-dark(color-mix(in_srgb,var(--fve-internal-table-background)_95%,black),color-mix(in_srgb,var(--fve-internal-table-background)_90%,white)))] [&_.fve-table-row[data-selected=true]]:[--fve-internal-row-background:var(--fve-brand-subtle)]"
            "[&_.fve-table-sort-control]:inline-flex [&_.fve-table-sort-control]:items-center [&_.fve-table-sort-control]:gap-1 [&_.fve-table-sort-control]:rounded-[var(--fve-radius-control)] [&_.fve-table-sort-control]:text-inherit [&_.fve-table-sort-control]:no-underline [&_.fve-table-sort-control:hover]:underline [&_.fve-table-sort-control:focus-visible]:outline-2 [&_.fve-table-sort-control:focus-visible]:outline-offset-2 [&_.fve-table-sort-control:focus-visible]:outline-[var(--fve-brand-ring)]"
            "[&_[data-fve-sticky-cell=true]]:sticky [&_[data-fve-sticky-cell=true]]:right-0 [&_[data-fve-sticky-cell=true]]:z-10 [&_[data-fve-sticky-cell=true]]:bg-[var(--fve-internal-row-background,var(--fve-internal-table-background))]"
            "[&_.fve-table-checkbox]:size-4 [&_.fve-table-checkbox]:accent-[var(--fve-brand-solid)] [&_.fve-table-checkbox]:align-middle [&_.fve-table-checkbox]:focus-visible:outline-2 [&_.fve-table-checkbox]:focus-visible:outline-offset-2 [&_.fve-table-checkbox]:focus-visible:outline-[var(--fve-brand-ring)]"
        ]

    let private mobileLayout =
        ComponentHtml.classes [
            "fve-table-records"
            "@max-[40rem]/fve-table:[&.fve-table-records_.fve-table-scroll]:overflow-x-visible"
            "@max-[40rem]/fve-table:[&.fve-table-records_.fve-table-grid]:block @max-[40rem]/fve-table:[&.fve-table-records_tbody]:block @max-[40rem]/fve-table:[&.fve-table-records_thead]:block @max-[40rem]/fve-table:[&.fve-table-records_thead_tr]:flex @max-[40rem]/fve-table:[&.fve-table-records_thead_tr]:flex-wrap @max-[40rem]/fve-table:[&.fve-table-records_thead_tr]:items-center"
            "@max-[40rem]/fve-table:[&.fve-table-records_thead_th:not(.fve-table-selection):not(:has(a[href]))]:absolute @max-[40rem]/fve-table:[&.fve-table-records_thead_th:not(.fve-table-selection):not(:has(a[href]))]:size-px @max-[40rem]/fve-table:[&.fve-table-records_thead_th:not(.fve-table-selection):not(:has(a[href]))]:overflow-hidden @max-[40rem]/fve-table:[&.fve-table-records_thead_th:not(.fve-table-selection):not(:has(a[href]))]:p-0 @max-[40rem]/fve-table:[&.fve-table-records_thead_th:not(.fve-table-selection):not(:has(a[href]))]:[clip-path:inset(50%)]"
            "@max-[40rem]/fve-table:[&.fve-table-records_thead_.fve-table-selection]:flex @max-[40rem]/fve-table:[&.fve-table-records_thead_.fve-table-selection]:w-auto @max-[40rem]/fve-table:[&.fve-table-records_thead_.fve-table-selection]:items-center @max-[40rem]/fve-table:[&.fve-table-records_thead_.fve-table-selection]:gap-2 @max-[40rem]/fve-table:[&.fve-table-records_thead_.fve-table-selection]:px-3"
            "@max-[40rem]/fve-table:[&.fve-table-records_tbody_.fve-table-row]:grid @max-[40rem]/fve-table:[&.fve-table-records_tbody_.fve-table-row]:grid-cols-[auto_minmax(0,1fr)_auto] @max-[40rem]/fve-table:[&.fve-table-records_tbody_.fve-table-row]:gap-x-2 @max-[40rem]/fve-table:[&.fve-table-records_tbody_.fve-table-row]:gap-y-1 @max-[40rem]/fve-table:[&.fve-table-records_tbody_.fve-table-row]:p-3"
            "@max-[40rem]/fve-table:[&.fve-table-records_tbody_.fve-table-cell]:min-w-0 @max-[40rem]/fve-table:[&.fve-table-records_tbody_.fve-table-cell]:p-0 @max-[40rem]/fve-table:[&.fve-table-records_tbody_.fve-table-cell]:text-left @max-[40rem]/fve-table:[&.fve-table-records_tbody_.fve-table-cell]:whitespace-normal @max-[40rem]/fve-table:[&.fve-table-records_tbody_.fve-table-cell]:[overflow-wrap:anywhere]"
            "@max-[40rem]/fve-table:[&.fve-table-records_tbody_.fve-table-selection]:col-start-1 @max-[40rem]/fve-table:[&.fve-table-records_tbody_.fve-table-selection]:row-start-1 @max-[40rem]/fve-table:[&.fve-table-records_tbody_.fve-table-selection]:col-span-1 @max-[40rem]/fve-table:[&.fve-table-records_tbody_.fve-table-selection]:w-auto @max-[40rem]/fve-table:[&.fve-table-records_tbody_.fve-table-selection]:self-center @max-[40rem]/fve-table:[&.fve-table-records_tbody_.fve-table-selection]:block"
            "@max-[40rem]/fve-table:[&.fve-table-records_[data-mobile-cell=primary]]:col-start-2 @max-[40rem]/fve-table:[&.fve-table-records_[data-mobile-cell=primary]]:row-start-1 @max-[40rem]/fve-table:[&.fve-table-records_[data-mobile-cell=primary]]:self-center @max-[40rem]/fve-table:[&.fve-table-records_[data-mobile-cell=summary]]:col-start-2 @max-[40rem]/fve-table:[&.fve-table-records_[data-mobile-cell=summary]]:row-start-2"
            "@max-[40rem]/fve-table:[&.fve-table-records_.fve-table-row:not(:has(.fve-table-selection))_[data-mobile-cell=primary]]:col-span-2 @max-[40rem]/fve-table:[&.fve-table-records_.fve-table-row:not(:has(.fve-table-selection))_[data-mobile-cell=primary]]:col-start-1 @max-[40rem]/fve-table:[&.fve-table-records_.fve-table-row:not(:has(.fve-table-selection))_[data-mobile-cell=summary]]:col-span-2 @max-[40rem]/fve-table:[&.fve-table-records_.fve-table-row:not(:has(.fve-table-selection))_[data-mobile-cell=summary]]:col-start-1"
            "@max-[40rem]/fve-table:[&.fve-table-records_[data-mobile-cell=actions]]:col-start-3 @max-[40rem]/fve-table:[&.fve-table-records_[data-mobile-cell=actions]]:row-start-1 @max-[40rem]/fve-table:[&.fve-table-records_[data-mobile-cell=actions]]:static"
            "@max-[40rem]/fve-table:[&.fve-table-records_[data-mobile-cell=field]]:col-span-full @max-[40rem]/fve-table:[&.fve-table-records_[data-mobile-cell=field]]:grid @max-[40rem]/fve-table:[&.fve-table-records_[data-mobile-cell=field]]:grid-cols-[minmax(6rem,35%)_minmax(0,1fr)] @max-[40rem]/fve-table:[&.fve-table-records_[data-mobile-cell=field]]:gap-2"
            "@max-[40rem]/fve-table:[&.fve-table-records_.fve-table-mobile-label]:inline @max-[40rem]/fve-table:[&.fve-table-records_.fve-table-mobile-label]:font-normal @max-[40rem]/fve-table:[&.fve-table-records_.fve-table-mobile-label]:text-[var(--fve-muted-text)]"
            "@max-[16rem]/fve-table:[&.fve-table-records_[data-mobile-cell=field]]:grid-cols-1"
        ]

    let render attributes children =
        let attributes = ComponentElement.attributes attributes |> ComponentHtml.outerSignals
        let label = ComponentElement.required "aria-label" attributes
        if String.IsNullOrWhiteSpace label then invalidArg "attributes" "An accessible Table label is required."
        if ComponentElement.attribute "role" attributes |> Option.isSome then
            invalidArg "attributes" "Table supplies native table semantics; do not assign a role to its host."
        let choice name fallback options = ComponentElement.choice name fallback options attributes
        choice "density" "compact" ["compact"; "comfortable"] |> ignore
        let surface = choice "surface" "plain" ["plain"; "panel"]
        let records = choice "mobile-layout" "scroll" ["scroll"; "records"] = "records"
        choice "hover-rows" "false" ["true"; "false"] |> ignore
        let scroll = choice "scroll-rows" "false" ["true"; "false"]
        (Html.el "fve-table") {
            _data ("fve-table", "true")
            _class (ComponentHtml.classes [
                layout
                if records then mobileLayout
                if scroll = "true" then "[&_.fve-table-grid_thead]:sticky [&_.fve-table-grid_thead]:top-0 [&_.fve-table-grid_thead]:z-20"
                ComponentContent.classes attributes ])
            for attribute in ComponentHtml.safeAttributes ["class"; "data-fve-table"] attributes do attribute
            div {
                _role "region"; _tabindex 0; _ariaLabel label
                _class (ComponentHtml.classes [
                    "fve-table-scroll relative bg-[var(--fve-internal-table-background)]"
                    if scroll = "true" then "min-h-0 flex-1 overflow-auto" else "overflow-x-auto"
                    if surface = "panel" then "rounded-[var(--fve-radius-panel)] ring-1 ring-[var(--fve-border)]" ])
                table {
                    _role "table"; _ariaLabel label
                    _class "fve-table-grid min-w-full border-collapse text-left text-sm text-[var(--fve-text)]"
                    for name in ["aria-labelledby"; "aria-describedby"] do
                        for attr in ComponentElement.attribute name attributes |> Option.toList do attr
                    yield! children
                }
            }
        }

    let section tag attributes children =
        ComponentElement.render tag
            [ if tag <> "caption" then _role "rowgroup"
              if tag = "thead" then _class "text-xs font-semibold text-[var(--fve-muted-text)]" ]
            (ComponentHtml.safeAttributes ["role"] attributes |> ComponentHtml.outerSignals) children

    let native tag marker attributes children =
        let attributes = ComponentElement.attributes attributes |> ComponentHtml.outerSignals
        let scope = ComponentElement.value "scope" attributes |> Option.defaultValue "col"
        let classes = ComponentContent.classes attributes
        (Html.el tag) {
            _class (ComponentHtml.classes [marker; classes])
            if tag = "th" then _scope scope
            _role (match tag with "tr" -> "row" | "td" -> "cell" | _ when scope = "row" -> "rowheader" | _ -> "columnheader")
            if (tag = "td" || scope = "row") && not (classes.Contains "fve-table-selection") && (ComponentElement.attribute "data-mobile-cell" attributes).IsNone then
                _data ("mobile-cell", "field")
            for attribute in ComponentHtml.safeAttributes ["class"; "label"; "scope"; "role"] attributes do attribute
            match ComponentElement.value "label" attributes with
            | Some label when tag = "td" || tag = "th" -> span { _ariaHidden true; _class "fve-table-mobile-label hidden"; label }
            | _ -> ()
            yield! children
        }

/// <summary>Ordinary attributes and native table parts. The application owns records, selection, hierarchy, sorting and loading policy.</summary>
/// <category>table</category>
type TableBuilder internal () =
    inherit ComponentElementBuilder(TableElements.render)

/// <summary>Render a native table section.</summary>
/// <category>table</category>
type TableSectionBuilder internal (part:string) =
    inherit ComponentElementBuilder(TableElements.section part)

/// <summary>A native tr, th or td, also usable in an ordinary Datastar row replacement.</summary>
/// <category>table</category>
type TablePartBuilder internal (tag:string, marker:string) =
    inherit ComponentElementBuilder(TableElements.native tag marker)

/// <category>table</category>
[<AutoOpen>]
module TableDsl =
    let fveTable = TableBuilder()
    let fveTableHeader = TableSectionBuilder("thead")
    let fveTableBody = TableSectionBuilder("tbody")
    let fveTableFooter = TableSectionBuilder("tfoot")
    let fveTableCaption = TableSectionBuilder("caption")
    let fveTableRow = TablePartBuilder("tr", "fve-table-row")
    let fveTableHead = TablePartBuilder("th", "fve-table-cell")
    let fveTableCell = TablePartBuilder("td", "fve-table-cell")
