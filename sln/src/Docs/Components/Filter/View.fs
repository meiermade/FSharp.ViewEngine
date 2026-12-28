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
                    fveChoiceItem { _value name; Html.text name }
            }
            fveFilterField {
                _name "owner"; _label "Owner"; _value owner
                for name in [ "Alex"; "Cameron"; "Drew"; "Harper"; "Jamie"; "Jordan"; "Morgan"; "Riley"; "Sam" ] do
                    fveChoiceItem { _value name; Html.text name }
            }
        }

    let projectFilters (submit:HtmlAttribute) (categories:HtmlElement) =
        form {
            _id "project-filter-preview"; _method "get"; _action "/components/filter"; submit
            fveFilter { _id "project-filters"; categories }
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
                    _class "grid grid-cols-2 gap-2"
                    for index,caption in [0,"Minimum"; 1,"Maximum"] do
                        label {
                            _class "grid gap-1"; caption
                            fveInput {
                                _type InputType.Number; _min "0"; _class "min-w-0"
                                _value (limits |> Array.tryItem index |> Option.defaultValue "")
                                _dataOn ("input", "const [low,high] = el.closest('[data-editor]').querySelectorAll('input'); high.setCustomValidity(low.valueAsNumber > high.valueAsNumber ? 'Maximum must be at least the minimum' : '')")
                            }
                        }
                }
            }
        }

    let scheduleFilters (submit:HtmlAttribute) (categories:HtmlElement) =
        form {
            _id "deadline-filter-preview"; _method "get"; _action "/components/filter"; submit
            fveFilter { _id "deadline-filters"; categories }
        }

    let teamCategories loaded (team:string) =
        let team = if List.contains team ["product";"design";"engineering"] then team else ""
        fveFilterContent {
            _id "team-categories"
            fveFilterField {
                _name "team"; _label "Team"; _value team
                if loaded then
                    fveChoiceParentItem {
                        _value "product"; _label "Product"; _expanded true
                        fveChoiceItem { _value "design"; _label "Design" }
                        fveChoiceItem { _value "engineering"; _label "Engineering" }
                    }
                else
                    p { _role "status"; _dataShow "$_loading_teams"; "Loading teams…" }
                    div {
                        _role "alert"; _class "flex items-center justify-between gap-2"
                        _style "display:none"; _dataShow "!$_loading_teams"
                        "Could not load teams."
                        fveButton {
                            _type "button"; _variant ButtonVariant.Ghost
                            _dataOn ("click", "el.closest('fve-filter').dispatchEvent(new CustomEvent('fve-filter-edit'))")
                            "Retry"
                        }
                    }
            }
        }

    let teamFilters (submit:HtmlAttribute) (categories:HtmlElement) =
        form {
            _id "team-filter-preview"; _method "get"; _action "/components/filter"; submit
            fveFilter {
                _id "team-filters"
                _dataIndicator ("_loading_teams", ["root"])
                _dataOn ("fve-filter-edit", "if (!$_loading_teams && !el.querySelector('fve-choice-list')) @get('/components/filter/teams', {contentType:'form', retry:'never'})")
                categories
            }
        }

    let teamsRoute : HttpHandler =
        Giraffe.Core.GET >=> route "/components/filter/teams"
        >=> fun next context -> htmlString (teamCategories true (context.Request.Query["team"].ToString()) |> Render.toString) next context

    let categories (query:string -> string) =
        let types = (query "type").Split(',', StringSplitOptions.RemoveEmptyEntries) |> Array.toList
        projectCategories types (query "owner"), scheduleCategories (query "due") (query "budget"), teamCategories true (query "team")

    let private samples query =
        let projects, schedule, _ = categories query
        let keep = Docs.Web.PreviewUpdate.formKeeping
        [ sample "filter" "Single and multiple selection" [ "projectCategories"; "projectFilters" ] (connectedCentered (projectFilters (keep ["due";"budget";"team"]) projects))
          |> note (p { "Each choice updates the results immediately. Back returns to the categories without undoing your changes." })
          sample "filter-date" "Dates and ranges" [ "scheduleCategories"; "scheduleFilters" ] (connectedCentered (scheduleFilters (keep ["type";"owner";"team"]) schedule))
          |> note (p { "Use unnamed inputs. The field submits valid values in order, separated by commas." })
          serverSample "filter-remote" "Load nested choices on demand" [ "teamCategories"; "teamFilters"; "teamsRoute" ] (connectedCentered (teamFilters (keep ["type";"owner";"due";"budget"]) (teamCategories false (query "team")))) ]

    let examples () = samples (fun _ -> "")
    let filterPageFor query =
        gallery filterRegistration
            { description = "Refine a collection in a popover or a bottom drawer. The button counts applied categories, not individual choices."
              usage = []; sections = []; apiCategory = Some "filter" }
            (samples query)
    let filterPage = filterPageFor (fun _ -> "")
