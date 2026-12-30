namespace Docs.ComponentPages.Filter

open System
open Giraffe
open Docs.Common
open FSharp.ViewEngine
open FSharp.ViewEngine.Components
open type Html
open type Datastar
open Docs.Common.SamplesExamples
open Docs.Common.Gallery
open Docs.Common.Registration

module View =
    let filterRegistration = registration "components-filter" "/components/filter" "Filter" "Filter"

    let projectCategories types owner =
        fveFilterContent {
            _id "project-categories"
            fveFilterField {
                _name "type"; _label "Status"; _multiple true; _values types
                for name in [ "Planned"; "Active"; "Paused"; "Completed" ] do
                    fveFilterItem { _value name; Html.text name }
            }
            fveFilterField {
                _name "owner"; _label "Owner"; _value owner
                for name in [ "Alex"; "Cameron"; "Drew"; "Harper"; "Jamie"; "Jordan"; "Morgan"; "Riley"; "Sam" ] do
                    fveFilterItem { _value name; Html.text name }
            }
        }

    let projectFilter types owner =
        fveFilter {
            _id "project-filters"
            projectCategories types owner
        }

    let projectFilterForm types owner =
        form {
            _dataOn ("fve-filter-change", "@get('/components/filter/patch', {contentType:'form'})")
            projectFilter types owner
        }

    let scheduleCategories (date:string) (budget:string) =
        let limits = budget.Split(',')
        fveFilterContent {
            _id "schedule-categories"
            fveFilterField {
                _name "due"; _label "Due before"; _value date
                label {
                    _class "grid gap-2 text-sm"; "Due before"
                    fveInput { _type InputType.Date; _value date }
                }
            }
            fveFilterField {
                _name "budget"; _label "Budget"; _value budget
                div {
                    _id "budget-range"
                    _class "grid grid-cols-2 gap-2"
                    for index,caption in [0,"Minimum"; 1,"Maximum"] do
                        label {
                            _class "grid gap-1"; caption
                            fveInput {
                                _type InputType.Number; _min "0"; _class "min-w-0"
                                _value (limits |> Array.tryItem index |> Option.defaultValue "")
                                _dataOn ("input", "const [low,high] = document.querySelectorAll('#budget-range input'); high.setCustomValidity(low.valueAsNumber > high.valueAsNumber ? 'Maximum must be at least the minimum' : '')")
                            }
                        }
                }
            }
        }

    let scheduleFilter date budget =
        fveFilter {
            _id "deadline-filters"
            scheduleCategories date budget
        }

    let scheduleFilterForm date budget =
        form {
            _dataOn ("fve-filter-change", "@get('/components/filter/patch', {contentType:'form', headers:{'X-Filter':'schedule'}})")
            scheduleFilter date budget
        }

    let teamCategories loaded (team:string) =
        let team = if List.contains team ["product";"design";"engineering"] then team else ""
        fveFilterContent {
            _id "team-categories"
            fveFilterField {
                _name "team"; _label "Team"; _value team
                if loaded then
                    fveFilterParentItem {
                        _value "product"; _label "Product"; _expanded true
                        fveFilterItem { _value "design"; _label "Design" }
                        fveFilterItem { _value "engineering"; _label "Engineering" }
                    }
                else
                    p { _id "team-loading"; _role "status"; _dataShow "$_loading_teams"; "Loading teams…" }
                    div {
                        _role "alert"; _class "flex items-center justify-between gap-2"
                        _style "display:none"; _dataShow "!$_loading_teams"
                        "Could not load teams."
                        fveButton {
                            _type "button"; _variant ButtonVariant.Ghost
                            _dataOn ("click", "document.getElementById('team-filters').dispatchEvent(new CustomEvent('fve-filter-edit'))")
                            "Retry"
                        }
                    }
            }
        }

    let teamFilter team =
        fveFilter {
            _id "team-filters"
            _dataIndicator ("_loading_teams", ["root"])
            _dataOn ("fve-filter-edit", "if (!$_loading_teams && document.getElementById('team-loading')) @get('/components/filter/teams', {contentType:'form', retry:'never'})")
            teamCategories false team
        }

    let teamFilterForm team =
        form {
            _dataOn ("fve-filter-change", "@get('/components/filter/patch', {contentType:'form', headers:{'X-Filter':'team'}})")
            teamFilter team
        }

    let teamsRoute : HttpHandler =
        Giraffe.Core.GET >=> route "/components/filter/teams"
        >=> fun next context -> htmlString (teamCategories true (context.Request.Query["team"].ToString()) |> Render.toString) next context

    let private statuses (query:string -> string) =
        (query "type").Split(',', StringSplitOptions.RemoveEmptyEntries) |> Array.toList

    let categories query =
        projectCategories (statuses query) (query "owner"), scheduleCategories (query "due") (query "budget"), teamCategories true (query "team")

    let private samples query =
        let preview name keys (filter:HtmlElement) =
            connectedCentered (form { Docs.Web.PreviewUpdate.filterKeeping name keys; filter })
        [ sample "filter" "Single and multiple selection" [ "projectCategories"; "projectFilter"; "projectFilterForm" ]
              (preview "project" ["due";"budget";"team"] (projectFilter (statuses query) (query "owner")))
          |> note (p { "The form listens for fve-filter-change and sends the current values. Return projectCategories with the same ID to refresh the open panel." })
          sample "filter-date" "Dates and ranges" [ "scheduleCategories"; "scheduleFilter"; "scheduleFilterForm" ]
              (preview "schedule" ["type";"owner";"team"] (scheduleFilter (query "due") (query "budget")))
          |> note (p { "Use unnamed inputs. The field submits valid values in order, separated by commas. The X-Filter header tells the server which panel to update when several share an endpoint." })
          serverSample "filter-remote" "Load nested choices on demand" [ "teamCategories"; "teamFilter"; "teamFilterForm"; "teamsRoute" ]
              (preview "team" ["type";"owner";"due";"budget"] (teamFilter (query "team"))) ]

    let examples () = samples (fun _ -> "")
    let filterPageFor query =
        gallery filterRegistration
            { description = "Refine a collection in an anchored popover. The button counts applied categories, not individual choices."
              usage =
                  [ p {
                        "Set "; Html.code { "_value" }; " for one choice or "; Html.code { "_multiple true" }; " and "; Html.code { "_values" }; " for several. Filter updates the form without submitting it."
                    }
                    p {
                        "Listen for "; Html.code { "fve-filter-change" }; " on the form. "
                        Html.code { "evt.detail.name" }; " identifies the changed field (null for Clear all). "
                        Html.code { "evt.detail.values" }; " maps active field names to their comma-separated form values."
                    } ]
              sections = []; apiCategory = Some "filter" }
            (samples query)
    let filterPage = filterPageFor (fun _ -> "")
