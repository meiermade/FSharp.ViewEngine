namespace Docs.ComponentPages.Sort

open Docs.Common
open Docs.Common.SamplesExamples
open Docs.Common.Gallery
open Docs.Common.Registration
open FSharp.ViewEngine
open FSharp.ViewEngine.Components
open type Html

module View =
    let sortRegistration = registration "components-sort" "/components/sort" "Sort" "Sort"

    let orderRules (rules:string) =
        fveSortContent {
            _id "order-rules"; _name "sort"; _value rules
            fveSortField { _name "customer"; _type "text"; _label "Customer" }
            fveSortField { _name "date"; _type "date"; _label "Order date" }
            fveSortField { _name "amount"; _type "number"; _label "Amount" }
        }

    let orderSorting (submit:HtmlAttribute) rules =
        form {
            _id "order-sorting"; _method "get"; _action "/components/sort"; submit
            fveSort { _id "orders-sort"; orderRules rules }
        }

    let samples rules =
        [ sample "sort" "Ordered rules" ["orderRules";"orderSorting"] (connectedCentered (orderSorting (Docs.Web.PreviewUpdate.formKeeping []) rules))
          |> note (p { "Choose Add sort, then search for a field. Drag the handle or focus it and press Up or Down to change priority. Each change submits the form immediately." }) ]
    let examples () = samples ""
    let sortPageFor rules = gallery sortRegistration { description = "Sort by one or more fields, with the highest priority first."; usage = []; sections = []; apiCategory = Some "sort" } (samples rules)
    let sortPage = sortPageFor ""
