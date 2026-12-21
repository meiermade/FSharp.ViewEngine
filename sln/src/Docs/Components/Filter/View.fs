namespace Docs.ComponentPages.Filter

open System
open Docs.Common
open FSharp.ViewEngine
open FSharp.ViewEngine.Components
open type Html
open Docs.Common.SamplesExamples
open Docs.Common.Gallery
open Docs.Common.Registration

module View =
    let filterRegistration = registration "components-filter" "/components/filter" "Filter" "Filter"

    let projectFilters types owner =
        form {
            _method "get"
            _action "/components/filter"
            fveFilter {
                _id "project-filters"
                fveFilterGroup {
                    _name "type"
                    _label "Status"
                    _multiple true
                    _values types
                    for name in [ "Planned"; "Active"; "Paused"; "Completed" ] do
                        fveFilterOption { _value name; Html.text name }
                }
                fveFilterGroup {
                    _name "owner"
                    _label "Owner"
                    _value owner
                    for name in [ "Alex"; "Cameron"; "Drew"; "Harper"; "Jamie"; "Jordan"; "Morgan"; "Riley"; "Sam" ] do
                        fveFilterOption { _value name; Html.text name }
                }
            }
        }

    let dueDate (date:string) =
        form {
            _method "get"
            _action "/components/filter"
            fveFilter {
                _id "deadline-filters"
                fveFilterGroup {
                    _name "due"
                    _label "Due before"
                    _value date
                    label {
                        _class "grid gap-2 text-sm"
                        "Due before"
                        input { _type "date"; _value date; _class "rounded-md border p-2" }
                    }
                }
            }
        }

    let private samples (query:string -> string) =
        let types = (query "type").Split(',', StringSplitOptions.RemoveEmptyEntries) |> Array.toList
        [ sample "filter" "Project filters" [ "projectFilters" ] (centered (projectFilters types (query "owner")))
          |> note (p { "Choose several statuses or one owner. Apply submits the form. Back discards edits. Lists with more than eight choices include search." })
          sample "filter-date" "Custom date input" [ "dueDate" ] (centered (dueDate (query "due")))
          |> note (p { "Use an unnamed input for a custom value. The group supplies the submitted field name." }) ]

    let examples () = samples (fun _ -> "")
    let filterPageFor query =
        gallery filterRegistration
            { description = "Refine a collection in a popover or a bottom drawer. The button counts applied categories, not individual choices."
              usage = []; sections = []; apiCategory = Some "filter" }
            (samples query)
    let filterPage = filterPageFor (fun _ -> "")
