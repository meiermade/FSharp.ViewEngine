namespace FSharp.ViewEngine.Components

open System
open System.Globalization
open FSharp.ViewEngine
open type Html

module private DayRange =
    type Selection =
        { start:int; minutes:int; durations:int list; available:(int * int) list; step:int; name:string }

    let private clock value = if value = 1440 then "24:00" else TimeOnly(value / 60, value % 60).ToString("HH:mm", CultureInfo.InvariantCulture)

    // Calendar starts use a midnight-based lattice, including steps that do not divide an hour.
    let private firstRangeStart minimum step = ((minimum + step - 1) / step) * step
    let private lastRangeStart maximum length step = ((maximum - length) / step) * step

    let private rangeOverlay (range:Selection) =
        li {
            _class "pointer-events-none relative z-20 col-start-1 row-[var(--fve-internal-selection-start)/span_var(--fve-internal-selection-duration)] mx-0.5 my-px min-h-8 rounded-[var(--fve-radius-control)] border border-[var(--fve-brand-solid)] bg-[var(--fve-brand-subtle)] text-[var(--fve-brand-text)] data-[valid=false]:border-dashed data-[valid=false]:border-[var(--fve-critical-text)] data-[valid=false]:bg-[var(--fve-critical-subtle)] data-[valid=false]:text-[var(--fve-critical-text)]"
            _data("range-selection", "true")
            _data("valid", string (List.contains (range.start, range.minutes) range.available) |> _.ToLowerInvariant())
            span { _data("range-part", "start"); _ariaHidden true; _class "pointer-events-auto absolute inset-x-0 -top-1 z-10 flex h-3 cursor-ns-resize touch-none justify-center"; span { _class "mt-1 h-1 w-7 rounded-full bg-current" } }
            button {
                _type "button"
                _data("range-part", "move")
                _class "pointer-events-auto h-full min-h-8 w-full cursor-grab touch-none rounded-[var(--fve-radius-control)] p-2 text-left text-sm font-medium focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-[var(--fve-brand-ring)]"
                _ariaLabel "Move selected time range"
                span { _data("range-label", ""); clock range.start + "–" + clock (range.start + range.minutes) }
            }
            span { _data("range-part", "end"); _ariaHidden true; _class "pointer-events-auto absolute inset-x-0 -bottom-1 z-10 flex h-3 cursor-ns-resize touch-none justify-center"; span { _class "mt-1 h-1 w-7 rounded-full bg-current" } }
        }

    let private overlay (range:Selection) startHour endHour =
        fragment {
            li {
                _class "col-start-1 row-[1/-1] min-h-0"
                _data("range-background", "")
                let first = firstRangeStart (startHour * 60) range.step
                _style $"padding-top:calc(var(--fve-internal-calendar-minute-height)*{first - startHour * 60})"
                for start in first .. range.step .. endHour * 60 - 1 do
                    button { _type "button"; _tabindex -1; _ariaLabel ("Choose " + clock start); _data("range-start", string start); _class "relative block w-full after:pointer-events-none after:absolute after:inset-x-0.5 after:inset-y-px after:rounded-[var(--fve-radius-control)] hover:after:bg-[color-mix(in_srgb,var(--fve-brand-subtle)_60%,var(--fve-background))]"; _style $"height:calc(var(--fve-internal-calendar-minute-height)*{min range.step (endHour * 60 - start)})" }
            }
            rangeOverlay range
        }

    let private surface (range:Selection) id (date:DateOnly) startHour endHour (grid:HtmlElement) =
        let first = firstRangeStart (startHour * 60) range.step
        let last = lastRangeStart (endHour * 60) range.minutes range.step
        let settings =
            {| date = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture); start = range.start; minutes = range.minutes
               durations = List.toArray range.durations; available = range.available |> List.map (fun (start, minutes) -> [|start; minutes|]) |> List.toArray
               step = range.step; minimum = startHour * 60; maximum = endHour * 60 |}
        (Html.el "fve-calendar-range") {
            _id (id + "-range")
            _class "block min-w-0"
            _attr("settings", System.Text.Json.JsonSerializer.Serialize settings)
            _style $"--fve-internal-selection-start:{range.start - startHour * 60 + 1};--fve-internal-selection-duration:{range.minutes}"
            grid
            div {
                _class "grid min-w-0 grid-cols-1 items-end gap-3 pt-3 @min-[28rem]/fve-calendar:grid-cols-2"
                div {
                    _class "grid min-w-0 gap-1 text-sm"
                    label { _for (id + "-range-start"); "Start time" }
                    fveTimePicker {
                        _id (id + "-range-start")
                        _name (range.name + ".start")
                        _ariaLabel "Start time"
                        _value (TimeOnly(range.start / 60, range.start % 60))
                        _min (TimeOnly(first / 60, first % 60))
                        _max (TimeOnly(last / 60, last % 60))
                        _interval range.step
                        _format TimeFormat.TwentyFourHour
                        _size Size.Small
                        _required true
                        _data("range-field", "start")
                    }
                }
                div {
                    _class "grid min-w-0 gap-1 text-sm"
                    label { _for (id + "-range-duration"); "Duration" }
                    fveSelect {
                        _id (id + "-range-duration")
                        _name (range.name + ".minutes")
                        _ariaLabel "Duration"
                        _class "[&_[data-fve-select-label]]:whitespace-normal"
                        _value (string range.minutes)
                        _size Size.Small
                        _data("range-field", "duration")
                        fveSelectContent {
                            for minutes in range.durations do
                                fveSelectItem {
                                    _value (string minutes)
                                    string minutes + " minutes"
                                }
                        }
                    }
                }
            }
            p { _id (id + "-range-help"); _class "sr-only"; "Arrow keys move the selected time. Shift and an arrow changes its duration. Escape cancels a pointer adjustment." }
            p {
                _id (id + "-range-status"); _role "status"; _ariaLive "polite"; _class "mt-2 text-sm text-[var(--fve-muted-text)]"; _data("range-status", "")
                if List.contains (range.start, range.minutes) range.available then "Selected time is available."
                else "This time is unavailable. Choose another start time or duration."
            }
        }

    let private parseTime attributes =
        let value = ComponentElement.required "start-time" attributes
        match TimeOnly.TryParseExact(value, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None) with
        | true, time -> time.Hour * 60 + time.Minute
        | _ -> invalidArg "start-time" "Start time must use HH:mm."

    let create attributes children =
        ComponentContent.noChildren "fveCalendarRange" children
        let start = parseTime attributes
        let minutes = CalendarElements.integer "minutes" 60 1 1440 attributes
        let step = CalendarElements.integer "minute-step" 30 1 60 attributes
        let durations = System.Text.Json.JsonSerializer.Deserialize<int array>(ComponentElement.required "durations" attributes) |> Array.toList |> List.distinct |> List.sort
        if durations.IsEmpty || durations |> List.exists (fun value -> value <= 0 || value > 1440) || not (List.contains minutes durations) || start + minutes > 1440 || start % step <> 0 then
            invalidArg "durations" "The selection must use an allowed positive same-day duration and a step-aligned start."
        let available =
            System.Text.Json.JsonSerializer.Deserialize<string array array>(ComponentElement.required "available-ranges" attributes)
            |> Array.map (function
                | [|time; duration|] ->
                    let startAttributes = [Html._attr("start-time", time)]
                    let at = parseTime startAttributes
                    match Int32.TryParse duration with
                    | true, length when List.contains length durations && at + length <= 1440 && at % step = 0 -> at, length
                    | _ -> invalidArg "available-ranges" "Available ranges must use step-aligned starts and allowed same-day durations."
                | _ -> invalidArg "available-ranges" "Each available range requires a start and duration.") |> Array.toList
        let name = ComponentElement.required "name" attributes
        let selection = { start = start; minutes = minutes; durations = durations; available = available; step = step; name = name }
        let intervals = [ yield start, start + minutes; for at, length in available do yield at, at + length ]
        let validate startHour endHour =
            if durations |> List.exists (fun length -> firstRangeStart (startHour * 60) step + length > endHour * 60) then
                invalidArg "durations" "Every duration must fit a step-aligned start within the visible hours."
        CalendarRangeElement(intervals, validate, overlay selection, surface selection) :> HtmlElement

/// <summary>A native daily event calendar. Event URLs and date navigation are application-owned.</summary>
/// <category>day-calendar</category>
[<AutoOpen>]
module DayCalendarDsl =
    type Html with
        static member _startTime(value:TimeOnly) =
            if value.Ticks % TimeSpan.TicksPerMinute <> 0L then invalidArg "value" "Calendar times must use whole minutes."
            Html._attr("start-time", value.ToString("HH:mm", CultureInfo.InvariantCulture))
        static member _minutes(value:int) = Html._attr("minutes", string value)
        static member _minuteStep(value:int) = Html._attr("minute-step", string value)
        static member _durations(values:int list) = Html._attr("durations", System.Text.Json.JsonSerializer.Serialize values)
        static member _availableRanges(values:(TimeOnly * int) list) =
            for time, _ in values do
                if time.Ticks % TimeSpan.TicksPerMinute <> 0L then invalidArg "values" "Calendar times must use whole minutes."
            Html._attr("available-ranges", System.Text.Json.JsonSerializer.Serialize (values |> List.map (fun (time, minutes) -> [|time.ToString("HH:mm", CultureInfo.InvariantCulture); string minutes|])))

    let fveCalendarRange = ComponentElementBuilder(DayRange.create)

    let fveDayCalendar =
        CalendarDisplayBuilder(CalendarView.Day, fun attributes config ->
            CalendarRendering.render id (fun _ _ -> Html.empty) (ComponentElement.value "id" attributes) config)
