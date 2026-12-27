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

    let projectFilters (submit:HtmlAttribute) types owner =
        form {
            _id "project-filter-preview"
            _method "get"
            _action "/components/filter"
            submit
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

    let dueDate (submit:HtmlAttribute) (date:string) =
        form {
            _id "deadline-filter-preview"
            _method "get"
            _action "/components/filter"
            submit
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

    let previews (query:string -> string) =
        let types = (query "type").Split(',', StringSplitOptions.RemoveEmptyEntries) |> Array.toList
        projectFilters (Docs.Web.PreviewUpdate.formKeeping ["due"]) types (query "owner"),
        dueDate (Docs.Web.PreviewUpdate.formKeeping ["type"; "owner"]) (query "due")

    let private samples query =
        let projects, deadline = previews query
        [ sample "filter" "Single and multiple selection" [ "projectFilters" ] (connectedCentered projects)
          |> note (p { "Each group allows one choice by default. Set "; Html.code { "_multiple true" }; " to allow several. Apply submits the form. Back discards edits. Lists with more than eight choices include search." })
          sample "filter-date" "Custom date input" [ "dueDate" ] (connectedCentered deadline)
          |> note (p { "Use an unnamed input for a custom value. The group supplies the submitted field name." }) ]

    let examples () = samples (fun _ -> "")
    let filterPageFor query =
        gallery filterRegistration
            { description = "Refine a collection in a popover or a bottom drawer. The button counts applied categories, not individual choices."
              usage = []; sections = []; apiCategory = Some "filter" }
            (samples query)
    let filterPage = filterPageFor (fun _ -> "")
