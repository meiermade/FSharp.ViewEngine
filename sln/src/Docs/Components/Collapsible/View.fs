namespace Docs.ComponentPages.Collapsible

open Giraffe
open Docs.Common
open Docs.Common.SamplesExamples
open Docs.Common.Gallery
open Docs.Common.Registration
open FSharp.ViewEngine
open FSharp.ViewEngine.Components
open type Html
open type Datastar

module View =
    let collapsibleRegistration = registration "components-collapsible" "/components/collapsible" "Collapsible" "Collapsible"

    let nestedDetails =
        fveCollapsible {
            _expanded true; _class "w-72 text-sm"
            fveCollapsibleTrigger { _class "cursor-pointer font-medium"; "Shipping details" }
            fveCollapsibleContent {
                _class "grid gap-3 ps-4 pt-2"
                "Standard delivery takes 3–5 business days."
                fveCollapsible {
                    fveCollapsibleTrigger { _class "cursor-pointer font-medium"; "International delivery" }
                    fveCollapsibleContent { _class "pt-2"; "Allow up to 12 business days for customs clearance." }
                }
            }
        }

    let controlledDetails =
        div {
            _class "grid w-72 gap-3 text-sm"; _dataSignals ("_order_fees", ["root"], "false")
            label { input { _type "checkbox"; _dataBind ("_order_fees", ["root"]) }; " Show fees" }
            fveCollapsible {
                _dataAttr ("open", "$_order_fees ? 'open' : null")
                fveCollapsibleTrigger {
                    _class "cursor-pointer font-medium"
                    _dataOn ("click", ["prevent"], "$_order_fees = !$_order_fees")
                    "Order fees"
                }
                fveCollapsibleContent { _class "pt-2"; "Packaging $3.00 · Delivery $5.00" }
            }
        }

    let shippingHistory loaded =
        fveCollapsibleContent {
            _id "shipping-history"; _class "pt-2"
            if loaded then "Dec 12 · Collected by the carrier" else "Loading history…"
        }

    let lazyDetails =
        fveCollapsible {
            _class "w-72 text-sm"
            _dataOn ("toggle", "if (el.open) @get('/components/collapsible/history', {filterSignals:{exclude:/.*/}})")
            fveCollapsibleTrigger { _class "cursor-pointer font-medium"; "Shipment history" }
            shippingHistory false
        }

    let historyRoute : HttpHandler =
        Giraffe.Core.GET >=> route "/components/collapsible/history"
        >=> fun next context -> htmlString (shippingHistory true |> Render.toString) next context

    let examples () =
        [ sample "collapsible" "Nested content" ["nestedDetails"] (centered nestedDetails)
          sample "collapsible-controlled" "Controlled expansion" ["controlledDetails"] (centered controlledDetails)
          serverSample "collapsible-lazy" "Load on expansion" ["shippingHistory";"lazyDetails";"historyRoute"] (connectedCentered lazyDetails)
          |> note (p { "Return just the content with the same ID. Closing the section while the response is in flight keeps it closed." }) ]

    let collapsiblePage = gallery collapsibleRegistration { description = "Show or hide content with a native disclosure. Supply your own layout and typography."; usage = []; sections = []; apiCategory = Some "collapsible" } (examples ())
