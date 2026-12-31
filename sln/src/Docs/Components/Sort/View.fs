namespace Docs.ComponentPages.Sort

open Docs.Common
open Docs.Common.SamplesExamples
open Docs.Common.Gallery
open Docs.Common.Registration
open FSharp.ViewEngine
open FSharp.ViewEngine.Components
open type Html
open type Datastar

module View =
    let sortRegistration = registration "components-sort" "/components/sort" "Sort" "Sort"

    let orderRules (rules:string) =
        fveSortContent {
            _id "order-rules"; _name "sort"; _value rules
            fveSortField { _name "customer"; _type "text"; _label "Customer" }
            fveSortField { _name "date"; _type "date"; _label "Order date" }
            fveSortField { _name "amount"; _type "number"; _label "Amount" }
        }

    let orderSorting rules =
        form {
            _dataOn ("fve-sort-change", "@get('/components/sort/patch', {contentType:'form', retry:'never'})")
            fveSort { _id "orders-sort"; orderRules rules }
        }

    let samples rules =
        [ sample "sort" "Ordered rules" ["orderRules";"orderSorting"] (connectedCentered (orderSorting rules))
          |> note (p { "Choose Add sort, then search for a field. Drag the handle or focus it and press Up or Down to change priority. The form listens for fve-sort-change and requests the updated rules. Return orderRules with the same ID to refresh the open panel." }) ]
    let examples () = samples ""
    let sortPageFor rules =
        gallery sortRegistration
            { description = "Sort by one or more fields, with the highest priority first."
              usage =
                  [ p {
                        "Set "; Html.code { "_value" }; " to the ordered rules, such as "; Html.code { "date-desc,amount-asc" }; ". Clearing all rules omits the sort field."
                    }
                    p {
                        "Listen for "; Html.code { "fve-sort-change" }; " on the form. "
                        Html.code { "evt.detail.rules" }; " is the ordered list and "; Html.code { "evt.detail.value" }; " is the comma-separated form value."
                    } ]
              sections = []; apiCategory = Some "sort" }
            (samples rules)
    let sortPage = sortPageFor ""
