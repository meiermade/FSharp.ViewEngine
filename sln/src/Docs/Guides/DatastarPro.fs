namespace Docs.Pages

open Docs.Common

module DatastarPro =
    let private section id title = Heading { id = id; title = title; level = 2 }

    let private example id title description source =
        [ Heading { id = id; title = title; level = 3 }
          Paragraph [ Text description ]
          CodeBlock("fsharp", source) ]

    let private attribute name = example name name

    let page =
        { id = "datastar-pro"
          path = "/extensions/datastar-pro"
          aliases = []
          navLabel = "Datastar Pro"
          category = "Extensions"
          title = "Datastar Pro"
          browserTitle = "Datastar Pro - FSharp.ViewEngine"
          nodes = [
              Paragraph [ Text "Use Datastar Pro to remember preferences, sync filters with the URL and format values in the browser. FSharp.ViewEngine renders the markup. You supply the licensed JavaScript. "; Link("Purchase Datastar Pro", "https://data-star.dev/pro#pricing"); Text "." ]
              section "installation" "Installation"
              Paragraph [ Text "Sign in with GitHub to "; Link("download your bundle", "https://data-star.dev/pro/download"); Text ". Choose a bundle with Rocket if your app uses Rocket components. Serve it in place of the free runtime, not alongside it. The examples use version 1.0.5 saved as "; InlineContent.Code "wwwroot/js/datastar-pro.js"; Text "." ]
              CodeBlock("fsharp", """open FSharp.ViewEngine
open type Html
open type Datastar

script { _type "module"; _src "/js/datastar-pro.js" }""")
              Paragraph [ Text "The Pro helpers belong to the same "; InlineContent.Code "Datastar"; Text " type as the free attributes. See the "; Link("Datastar guide", "/extensions/datastar"); Text " for signals, bindings and modifiers." ]

              section "attributes" "Attributes"
              yield! attribute "data-persist" "Remember a compact layout across visits. The filter saves only the compact signal under the preferences key. Add the session modifier to keep it only for the current tab." """label {
    _dataSignals "{compact: false}"
    _dataPersist ("preferences", "{include: /^compact$/}")
    input { _type "checkbox"; _dataBind "compact" }
    "Compact rows"
}"""
              yield! attribute "data-query-string" "Restore a search from the URL on load and update the query string as the reader types. The filter modifier leaves empty values out of the URL." """label {
    _dataSignals "{search: ''}"
    _dataQueryString ([ "filter" ], "{include: /^search$/}")
    "Search invoices"
    input { _type "search"; _dataBind "search" }
}"""
              yield! attribute "data-replace-url" "Update the URL when a reader opens or closes a disclosure without adding a history entry. Unlike data-query-string, this is a one-way update." """details {
    _id "fees"
    _dataSignals "{feesOpen: location.hash === '#fees'}"
    _dataAttr ("open", "$feesOpen")
    _dataOn ("toggle", "$feesOpen = el.open")
    _dataReplaceUrl "$feesOpen ? '#fees' : location.pathname + location.search"
    summary { "Account fees" }
    p { "No monthly fee." }
}"""
              yield! attribute "data-custom-validity" "Set a browser validation message for a transfer amount. Return an empty string to clear the error once the amount is within the limit." """label {
    "Transfer amount"
    input {
        _type "number"
        _min "1"
        _dataBind "amount"
        _dataCustomValidity "$amount > 5000 ? 'Daily limit: 5,000' : ''"
    }
}"""
              yield! attribute "data-match-media" "Keep the label in sync with the available screen width. The kebab-case key becomes a camelCase signal." """span {
    _dataMatchMedia ("is-narrow", "(max-width: 40rem)")
    _dataText "$isNarrow ? 'YTD' : 'Year to date'"
    "Year to date"
}"""
              yield! attribute "data-on-resize" "Measure the panel rather than the viewport. Debounce updates while the user drags a divider." """div {
    _dataSignals "{width: 0}"
    _dataOnResize ([ "debounce.100ms" ], "$width = el.clientWidth")
    output { _dataText "`${$width} px`" }
}"""
              yield! attribute "data-scroll-into-view" "When a server patch inserts this error summary, center it and move keyboard focus to it. A negative tabindex makes the heading programmatically focusable." """h2 {
    _tabindex -1
    _dataScrollIntoView [ "vcenter"; "focus" ]
    "Check the highlighted fields"
}"""
              yield! attribute "data-animate" "Animate the numeric value of a progress bar when the upload percentage changes." """progress {
    _dataSignals ("uploaded", [ "ifmissing" ], "0")
    _attr ("aria-label", "Upload progress")
    _max "100"
    _value "0"
    _dataAnimate ("value", "$uploaded")
}"""
              yield! attribute "data-on-raf" "Update an elapsed time counter on animation frames. Throttle the expression to refresh the display at most ten times a second." """output {
    _dataSignals "{started: performance.now()}"
    _dataOnRaf ([ "throttle.100ms" ], "el.textContent = ((performance.now() - $started) / 1000).toFixed(1) + ' s'")
}"""
              yield! attribute "data-view-transition" "Give a heading the same unique name in both views so the browser can pair them during a view transition. The attribute names the element; it does not start the transition." """h2 {
    _dataViewTransition "'account-title'"
    "Checking account"
}"""

              section "actions" "Actions"
              Paragraph [ Text "Write Pro actions as strings inside regular Datastar expressions, just like "; InlineContent.Code "@get()"; Text " and "; InlineContent.Code "@post()"; Text "." ]
              yield! example "clipboard" "@clipboard()" "Copy the current page address from a button click." """button {
    _type "button"
    _dataOn ("click", "@clipboard(location.href)")
    "Copy link"
}"""
              yield! example "fit" "@fit()" "Map a slider value from 0–100 to a rating from 1–5." """label {
    _dataSignals "{score: 50}"
    "Score"
    input { _type "range"; _dataBind "score" }
    output { _dataText "@fit($score, 0, 100, 1, 5).toFixed(1)" }
}"""
              yield! example "intl" "@intl()" "Display a US dollar balance using the reader’s locale for separators and currency placement." """span {
    _dataSignals "{balance: 1250.75}"
    _dataText "@intl('number', $balance, {style: 'currency', currency: 'USD'})"
}"""

              section "inspector" "Datastar Inspector"
              Paragraph [ Text "The "; Link("Inspector", "https://data-star.dev/pro#datastar-inspector"); Text " works with the free runtime too. Download the Inspector separately, save it as "; InlineContent.Code "wwwroot/js/datastar-inspector.js"; Text " in your local development environment and add these elements to the body of your development layout." ]
              CodeBlock("fsharp", """script { _type "module"; _src "/js/datastar-inspector.js" }
el "datastar-inspector" { }""")
              Paragraph [ Text "Try the search example above and filter the current signals by "; InlineContent.Code "search"; Text ". Type a query, then compare the signal patches with the URL. For server-driven updates, the SSE events tab shows what the server sent." ]
          ] }
