namespace Docs.ComponentPages.ChoiceList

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
    let choiceListRegistration = registration "components-choice-list" "/components/choice-list" "Choice list" "Choice list"

    let deliveryChoices =
        div {
            _class "w-80 max-w-full"
            fveChoiceList {
                _name "delivery"; _ariaLabel "Delivery method"; _value "standard"
                fveChoiceListContent {
                    fveChoiceGroup {
                        _label "Ship to address"
                        fveChoiceItem { _value "standard"; _label "Standard"; span { "Standard · Free" } }
                        fveChoiceItem { _value "express"; _label "Express"; span { "Express · $12" } }
                    }
                    fveChoiceItem { _value "pickup"; _label "Store pickup"; _disabled true }
                }
            }
        }

    let territoryChoices =
        div {
            _class "w-80 max-w-full"
            fveChoiceList {
                _name "territory"; _ariaLabel "Sales territories"; _multiple true; _values ["or"]
                _searchable true; _placeholder "Search territories"
                fveChoiceListContent {
                    fveChoiceParentItem {
                        _label "West"; _value "west"; _expanded true
                        fveChoiceItem { _value "or"; _label "Oregon" }
                        fveChoiceItem { _value "wa"; _label "Washington" }
                    }
                    fveChoiceParentItem {
                        _label "East"; _value "east"; _disabled true
                        fveChoiceItem { _value "ny"; _label "New York" }
                        fveChoiceItem { _value "ma"; _label "Massachusetts" }
                    }
                }
            }
        }

    let officeResults (query:string) =
        fveChoiceListContent {
            _id "fve-select-offices-popup"; _query query
            for city in ["Berkeley"; "Chicago"; "Portland"; "Seattle"] do
                if city.Contains(query, System.StringComparison.OrdinalIgnoreCase) then
                    fveChoiceItem { _value city; _label city }
        }

    let officeChoices =
        div {
            _class "w-80 max-w-full"
            fveChoiceList {
                _name "offices"; _ariaLabel "Offices"; _multiple true; _values ["Portland"]
                _searchable true; _filter false; _placeholder "Find offices"
                _dataOn ("input", "el.lookup?.abort(); el.lookup = new AbortController()")
                _dataOn ("input", ["debounce.200ms"], "if (el.isConnected) @get('/components/choice-list/offices?q=' + encodeURIComponent(el.value), {filterSignals:{exclude:/.*/}, requestCancellation:el.lookup, retry:'never'})")
                officeResults ""
            }
        }

    let officesRoute : HttpHandler =
        Giraffe.Core.GET >=> route "/components/choice-list/offices"
        >=> fun next context -> htmlString (officeResults (context.Request.Query["q"].ToString()) |> Render.toString) next context

    let examples () =
        [ sample "choice-list" "Single selection" ["deliveryChoices"] (centered deliveryChoices)
          |> note (p { Html.code { "fveChoiceGroup" }; " adds a static heading. Use "; Html.code { "fveChoiceParentItem" }; " when the parent is itself a choice." })
          sample "choice-list-nested" "Search and multiple selection" ["territoryChoices"] (centered territoryChoices)
          |> note (p { "Each selection submits a separate value under the same field name. Selecting a parent leaves its children unchanged." })
          serverSample "choice-list-remote" "Server search" ["officeResults";"officeChoices";"officesRoute"] (connectedCentered officeChoices)
          |> note (p { "Replace only the results. Selected offices stay in the form even when they are absent from the current results." }) ]
    let choiceListPage = gallery choiceListRegistration { description = "Keep choices visible in a form instead of opening a Select popup."; usage = [ p { "Listen for fve-choice-list-change to read evt.detail.value for a single choice or evt.detail.values for multiple choices. The list does not submit the form." } ]; sections = []; apiCategory = Some "choice-list" } (examples ())
