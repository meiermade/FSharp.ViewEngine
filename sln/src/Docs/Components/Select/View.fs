namespace Docs.ComponentPages.Select

open System
open Docs.Common
open Giraffe
open Microsoft.Extensions.DependencyInjection
open StarFederation.Datastar
open StarFederation.Datastar.DependencyInjection
open FSharp.ViewEngine
open FSharp.ViewEngine.Components
open FSharp.ViewEngine.Components.Templates
open type Html
open type Svg
open type Datastar
open Docs.Common.ChoicesExamples
open Docs.Common.SamplesExamples
open Docs.Common.SourceListsExamples
open Docs.Common.Gallery

open Docs.Common.Registration

module View =
    let selectRegistration =
        registration "components-select" "/components/select" "Select" "Select"

    let memberOptions =
        [ ("alex", "Alex Morgan", false)
          ("jamie", "Jamie Lee", false)
          ("riley", "Riley Chen", false)
          ("taylor", "Taylor Brooks", false)
          ("sam", "Sam Rivera", true) ]

    let multipleMembersSelect =
        fveField {
            fveLabel {
                _for "memberIds"
                "Team members"
            }

            fveSelect {
                _multiple true



                _placeholder "Choose members"
                _name "memberIds"

                fveSelectContent {
                    for choice in memberOptions do
                        fveSelectItem {
                            let value, label, disabled = choice
                            _value value
                            _label label
                            _disabled disabled
                        }
                }

                _id "memberIds"
            }
        }

    let selectedMembersSelect =
        fveField {
            fveLabel {
                _for "assignedIds"
                "Assigned members"
            }

            fveSelect {
                _multiple true



                _values ([ "alex"; "jamie"; "riley" ])
                _name "assignedIds"

                fveSelectContent {
                    for choice in memberOptions do
                        fveSelectItem {
                            let value, label, disabled = choice
                            _value value
                            _label label
                            _disabled disabled
                        }
                }

                _id "assignedIds"
            }
        }

    let disabledMembersSelect =
        fveField {
            fveLabel {
                _for "disabledMemberIds"
                "Disabled members"
            }

            fveSelect {
                _multiple true



                _values ([ "alex"; "jamie" ])
                _name "disabledMemberIds"
                _disabled true

                fveSelectContent {
                    for choice in memberOptions do
                        fveSelectItem {
                            let value, label, disabled = choice
                            _value value
                            _label label
                            _disabled disabled
                        }
                }

                _id "disabledMemberIds"
            }
        }

    let pendingMembersSelect =
        fveField {
            fveLabel {
                _for "pendingMemberIds"
                "Updating members"
            }

            fveSelect {
                _multiple true



                _values ([ "alex"; "jamie" ])
                _readonly true
                _ariaBusy true
                _name "pendingMemberIds"

                fveSelectContent {
                    for choice in memberOptions do
                        fveSelectItem {
                            let value, label, disabled = choice
                            _value value
                            _label label
                            _disabled disabled
                        }
                }

                _id "pendingMemberIds"
            }
        }

    let multipleSelectForm selection (validationMessage: string option) result =
        div {
            _id "components-multiple-select-form-region"
            _class "grid gap-3"

            form {
                _ariaLabel "Project reviewers"
                _novalidate true
                _dataOn ("submit", "@post('/components/choices/multiple-select', {contentType: 'form'})")
                _class "grid gap-3"

                fveField {
                    fveLabel {
                        _for "components-reviewers"
                        "Reviewers"
                    }

                    fveSelect {
                        _multiple true



                        _values selection


                        _name "reviewerIds"
                        _id "components-reviewers"
                        _required true

                        fveSelectContent {
                            for choice in memberOptions do
                                fveSelectItem {
                                    let value, label, disabled = choice
                                    _value value
                                    _label label
                                    _disabled disabled
                                }
                        }

                        _ariaInvalid (Option.isSome validationMessage)

                        _ariaDescribedby (
                            String.concat
                                " "
                                [ ("components-reviewers") + "-description"
                                  if Option.isSome (validationMessage) then
                                      ("components-reviewers") + "-validation" ]
                        )
                    }

                    fveFieldDescription {
                        _id ("components-reviewers" + "-description")
                        "Choose one to three reviewers."
                    }

                    match validationMessage with
                    | Some message ->
                        fveFieldError {
                            _id ("components-reviewers" + "-validation")
                            message
                        }
                    | None -> ()
                }

                choiceSubmitButton "components-reviewers-submit" "Validate reviewers"
            }

            choiceResult "components-reviewers-result" result
        }

    let multipleMembersCombobox =
        fveField {
            fveLabel {
                _for "searchMemberIds"
                "Search members"
            }

            fveSelect {
                _multiple true
                _id "searchMemberIds"
                _name "searchMemberIds"
                _searchable true
                _values [ "alex"; "jamie" ]

                fveSelectContent {
                    for choice in memberOptions do
                        fveSelectItem {
                            let value, label, disabled = choice
                            _value value
                            _label label
                            _disabled disabled
                        }
                }
            }
        }

    let disabledMembersCombobox =
        fveField {
            fveLabel {
                _for "disabledSearchIds"
                "Disabled search members"
            }

            fveSelect {
                _multiple true



                _searchable true
                _values ([ "alex"; "jamie" ])
                _name "disabledSearchIds"
                _disabled true

                fveSelectContent {
                    for choice in memberOptions do
                        fveSelectItem {
                            let value, label, disabled = choice
                            _value value
                            _label label
                            _disabled disabled
                        }
                }

                _id "disabledSearchIds"
            }
        }

    let pendingMembersCombobox =
        fveField {
            fveLabel {
                _for "pendingSearchIds"
                "Updating search members"
            }

            fveSelect {
                _multiple true



                _searchable true
                _values ([ "alex"; "jamie" ])
                _readonly true
                _ariaBusy true
                _name "pendingSearchIds"

                fveSelectContent {
                    for choice in memberOptions do
                        fveSelectItem {
                            let value, label, disabled = choice
                            _value value
                            _label label
                            _disabled disabled
                        }
                }

                _id "pendingSearchIds"
            }
        }

    let loadingMembersCombobox =
        fveField {
            fveLabel {
                _for "loadingSearchIds"
                "Loading members"
            }

            fveSelect {
                _multiple true



                _searchable true
                _values ([ "alex" ])
                _name "loadingSearchIds"

                fveSelectContent {
                    _loading true

                    for choice in memberOptions do
                        fveSelectItem {
                            let value, label, disabled = choice
                            _value value
                            _label label
                            _disabled disabled
                        }
                }

                _id "loadingSearchIds"
            }
        }

    let searchEvents endpoint key =
        let request = $"@get('{endpoint}', {{payload:{{{key}:field.value}}, requestCancellation:field.lookup, retry:'never'}})"
        [ _searchable true
          _filter false
          _dataOn ("input", "el.lookup?.abort(); el.lookup = new AbortController()")
          _dataOn ("input", ["debounce.250ms"], $"const field = el; if (field.isConnected && !field.lookup.signal.aborted) {{ {request} }}")
          _dataOn ("fve-select-close", "evt.detail.search.lookup?.abort()")
          _dataOn ("fve-select-open", $"""
const field = el.searchField = evt.detail.search;
if (field.lookup?.signal.aborted && field.getAttribute('aria-busy') === 'true') {{
    field.lookup = new AbortController();
    {request}
}}
          """)
          _dataOn ("retry-search", $"""
const field = el.searchField;
field.focus();
field.lookup?.abort();
field.lookup = new AbortController();
@get('{endpoint}?retry=true', {{payload:{{{key}:field.value}}, requestCancellation:field.lookup, retry:'never'}})
          """) ]

    let retrySearch =
        fveSelectFooter {
            fveButton {
                _type "button"; _variant ButtonVariant.Ghost
                _class "w-full"
                _dataOn ("click", "el.dispatchEvent(new CustomEvent('retry-search', {bubbles:true}))")
                "Retry"
            }
        }

    let remoteMembersContent searchText choices (failure: string option) =
        fveSelectContent {
            _id "fve-select-components_remote_members-popup"
            _query searchText
            _error failure
            if failure.IsSome then retrySearch

            for choice in choices do
                fveSelectItem {
                    let value, label, disabled = choice
                    _value value
                    _label label
                    _disabled disabled
                }
        }

    let remoteMembersView searchText choices failure =
        fveField {
            fveLabel {
                _for "components-remote-members"
                "Remote members"
            }

            fveSelect {
                _multiple true


                _values (([ ("alex", "Alex Morgan", false) ]) |> List.map (fun (value, _, _) -> value))

                for value, label, _ in
                    (([ ("alex", "Alex Morgan", false) ])
                     |> List.distinctBy (fun (value, _, _) -> value)) do
                    fveSelectSelectedItem {
                        _value value
                        label
                    }

                _placeholder "Choose members"

                yield! searchEvents "/components/members/search" "components_remote_members_query"

                _query searchText
                remoteMembersContent searchText choices failure
                _name "remoteMemberIds"
                _id "components-remote-members"

                _ariaDescribedby (String.concat " " [ ("components-remote-members") + "-description" ])
            }

            fveFieldDescription {
                _id ("components-remote-members" + "-description")
                "Try Jamie or Riley for matches, or error to test retry."
            }
        }

    let remoteMembersCombobox =
        div {
            _class "grid gap-3"
            remoteMembersView "" memberOptions None

            button {
                _type "button"
                _dataOn ("click", "@get('/components/members/field', {payload:{components_remote_members_query:document.getElementById('fve-select-components_remote_members-popup').dataset.fveSelectQuery},retry:'never'})")
                _class "min-h-8 text-sm text-[var(--fve-brand-text)] underline underline-offset-2"
                "Refresh members"
            }
        }

    let searchMemberOptions (query: string) =
        [ "alex", "Alex Morgan"
          "jamie", "Jamie Lee"
          "riley", "Riley Chen"
          "taylor", "Taylor Brooks" ]
        |> List.filter (fun (_, label) -> label.Contains(query, StringComparison.OrdinalIgnoreCase))
        |> List.map (fun (value, label) -> (value, label, false))

    let remoteMembersField searchText =
        remoteMembersView searchText (searchMemberOptions searchText) None

    let remoteMembersOptions searchText retry =
        let isError = String.Equals(searchText, "error", StringComparison.OrdinalIgnoreCase)

        let choices =
            if isError then
                memberOptions
            else
                searchMemberOptions searchText

        let failure =
            if isError && not retry then
                Some "Members could not be loaded."
            else
                None

        remoteMembersContent searchText choices failure

    let multipleComboboxForm selection (validationMessage: string option) result =
        div {
            _id "components-multiple-combobox-form-region"
            _class "grid gap-3"

            form {
                _ariaLabel "Project assignees"
                _novalidate true
                _dataOn ("submit", "@post('/components/choices/multiple-combobox', {contentType: 'form'})")
                _class "grid gap-3"

                fveField {
                    fveLabel {
                        _for "components-assignees"
                        "Assignees"
                    }

                    fveSelect {
                        _multiple true



                        _searchable true
                        _values selection


                        _name "assigneeIds"
                        _id "components-assignees"
                        _required true

                        fveSelectContent {
                            for choice in memberOptions do
                                fveSelectItem {
                                    let value, label, disabled = choice
                                    _value value
                                    _label label
                                    _disabled disabled
                                }
                        }

                        _ariaInvalid (Option.isSome validationMessage)

                        _ariaDescribedby (
                            String.concat
                                " "
                                [ ("components-assignees") + "-description"
                                  if Option.isSome (validationMessage) then
                                      ("components-assignees") + "-validation" ]
                        )
                    }

                    fveFieldDescription {
                        _id ("components-assignees" + "-description")
                        "Choose one to three assignees."
                    }

                    match validationMessage with
                    | Some message ->
                        fveFieldError {
                            _id ("components-assignees" + "-validation")
                            message
                        }
                    | None -> ()
                }

                choiceSubmitButton "components-assignees-submit" "Validate assignees"
            }

            choiceResult "components-assignees-result" result
        }

    let frequencyOptions =
        [ "daily", "Daily"; "weekly", "Weekly"; "monthly", "Monthly" ]

    let defaultSelect =
        fveField {
            fveLabel {
                _for "updateFrequencyDefault"
                "Update frequency"
            }

            fveSelect {
                _id "updateFrequencyDefault"
                _name "updateFrequencyDefault"
                _value "daily"

                fveSelectContent {
                    for value, label in frequencyOptions do
                        fveSelectItem {
                            _value value

                            if value = "monthly" then
                                _disabled true

                            label
                        }
                }
            }
        }

    let basicSelect =
        fveField {
            fveLabel {
                _for "updateFrequency"
                "Update frequency"
            }

            fveSelect {



                _value "weekly"
                _position SelectPosition.SelectedItem
                _name "updateFrequency"

                fveSelectContent {
                    for choice in
                        ([ ("daily", "Daily", false)
                           ("weekly", "Weekly", false)
                           ("monthly", "Monthly", false) ]) do
                        fveSelectItem {
                            let value, label, disabled = choice
                            _value value
                            _label label
                            _disabled disabled
                        }
                }

                _id "updateFrequency"
            }
        }

    let selectWithHelp =
        fveField {
            fveLabel {
                _for "digestFrequency"
                "Digest frequency"
            }

            fveSelect {




                _placeholder "Choose a frequency"
                _name "digestFrequency"

                fveSelectContent {
                    for choice in
                        ([ ("daily", "Daily", false)
                           ("weekly", "Weekly", false)
                           ("monthly", "Monthly", false) ]) do
                        fveSelectItem {
                            let value, label, disabled = choice
                            _value value
                            _label label
                            _disabled disabled
                        }
                }

                _id "digestFrequency"
                _ariaDescribedby (String.concat " " [ ("digestFrequency") + "-description" ])
            }

            fveFieldDescription {
                _id ("digestFrequency" + "-description")
                "Choose how often to receive a summary."
            }
        }

    let edgeAlignedSelect =
        fveField {
            fveLabel {
                _for "exportFormat"
                "Export format"
            }

            fveSelect {



                _value "json"
                _position SelectPosition.TriggerEnd
                _name "exportFormat"

                fveSelectContent {
                    for choice in ([ ("csv", "CSV", false); ("json", "JSON", false); ("pdf", "PDF", false) ]) do
                        fveSelectItem {
                            let value, label, disabled = choice
                            _value value
                            _label label
                            _disabled disabled
                        }
                }

                _id "exportFormat"
            }
        }

    let selectFormRegion (selection: string option) (validationMessage: string option) result =
        div {
            _id "components-select-form-region"
            _class "grid max-w-sm gap-3"

            form {
                _dataOn ("submit", "@post('/components/choices/select', {contentType:'form'})")
                _class "grid gap-3"

                fveField {
                    fveLabel {
                        _for "components-status"
                        "Status"
                    }

                    fveSelect {



                        match selection with
                        | Some value -> _value value
                        | None -> ()

                        _placeholder "Choose a status"

                        _name "status"
                        _id "components-status"
                        _required true

                        fveSelectContent {
                            for choice in selectStatusOptions do
                                fveSelectItem {
                                    let value, label, disabled = choice
                                    _value value
                                    _label label
                                    _disabled disabled
                                }
                        }

                        _ariaInvalid (Option.isSome validationMessage)

                        _ariaDescribedby (
                            String.concat
                                " "
                                [ ("components-status") + "-description"
                                  if Option.isSome (validationMessage) then
                                      ("components-status") + "-validation" ]
                        )
                    }

                    fveFieldDescription {
                        _id ("components-status" + "-description")
                        "Choose the availability of this item."
                    }

                    match validationMessage with
                    | Some message ->
                        fveFieldError {
                            _id ("components-status" + "-validation")
                            message
                        }
                    | None -> ()
                }

                choiceSubmitButton "components-select-submit" "Validate status"
            }

            choiceResult "components-select-result" result
        }

    let disabledStatusSelect =
        fveField {
            fveLabel {
                _for "components-disabled-status"
                "Disabled status"
            }

            fveSelect {



                _value "active"
                _name "status"
                _id "components-disabled-status"
                _disabled true

                fveSelectContent {
                    for choice in selectStatusOptions do
                        fveSelectItem {
                            let value, label, disabled = choice
                            _value value
                            _label label
                            _disabled disabled
                        }
                }
            }
        }

    let pendingStatusSelect =
        fveField {
            fveLabel {
                _for "components-pending-status"
                "Updating status"
            }

            fveSelect {



                _value "pending"
                _readonly true
                _ariaBusy true
                _name "status"
                _id "components-pending-status"

                fveSelectContent {
                    for choice in selectStatusOptions do
                        fveSelectItem {
                            let value, label, disabled = choice
                            _value value
                            _label label
                            _disabled disabled
                        }
                }
            }
        }

    let statusSelect = selectFormRegion None None None

    let private searchItems =
        [ "101", "Project notes"; "102", "Shared files"; "103", "Archived files" ]

    let private itemOptions values =
        values |> List.map (fun (value, label) -> (value, label, (value = "103")))

    let staticItemCombobox =
        fveField {
            fveLabel {
                _for "components-static-item"
                "Search items"
            }

            fveSelect {
                _searchable true
                _value "101"
                _name "staticItem"
                _id "components-static-item"

                fveSelectContent {
                    for choice in itemOptions searchItems do
                        fveSelectItem {
                            let value, label, disabled = choice
                            _value value
                            _label label
                            _disabled disabled
                        }
                }

                _ariaDescribedby (String.concat " " [ ("components-static-item") + "-description" ])
            }

            fveFieldDescription {
                _id ("components-static-item" + "-description")
                "Type to filter the items."
            }
        }

    let itemContent (contentId:string) searchText (failure: string option) (choices: (string * string * bool) list) =
        fveSelectContent {
            _id contentId
            _query searchText
            _error failure
            if failure.IsSome then retrySearch
            _emptyMessage "No matching items"
            _loadingMessage "Loading items"

            for choice in choices do
                fveSelectItem {
                    let value, label, disabled = choice
                    _value value
                    _label label
                    _disabled disabled
                }
        }

    let itemComboboxView fieldName (caption: string) (choices: (string * string * bool) list) =
        fveField {
            fveLabel {
                _for fieldName
                caption
            }

            fveSelect {


                _placeholder "Choose an item"

                yield! searchEvents "/components/items/search" (fieldName + "_query")
                itemContent ("fve-select-" + fieldName + "-popup") "" None choices
                _name fieldName

                _id fieldName
                _ariaDescribedby (String.concat " " [ (fieldName) + "-description" ])
            }

            fveFieldDescription {
                _id (fieldName + "-description")
                "Search for Project notes, or type error to try the retry action."
            }
        }

    let itemCombobox =
        let choices = itemOptions searchItems

        fveField {
            fveLabel {
                _for "item"
                "Choose an item"
            }

            fveSelect {
                _placeholder "Choose an item"
                yield! searchEvents "/components/items/search" "item_query"
                _name "item"
                itemContent "fve-select-item-popup" "" None choices

                _id "item"
                _ariaDescribedby (String.concat " " [ ("item") + "-description" ])
            }

            fveFieldDescription {
                _id ("item" + "-description")
                "Search by name or ID (try 102), or type error to try the retry action."
            }
        }

    let isolatedItemComboboxes =
        div {
            _class "grid gap-4 sm:grid-cols-2"
            itemComboboxView "firstitem" "First item" (itemOptions searchItems)
            itemComboboxView "seconditem" "Second item" (itemOptions searchItems)
        }

    let itemComboboxOptions contentId searchText retry =
        let failed =
            String.Equals(searchText, "error", StringComparison.OrdinalIgnoreCase)
            && not retry

        let choices =
            if failed then
                []
            else
                searchItems
                |> List.filter (fun (id, label) ->
                    String.IsNullOrWhiteSpace searchText
                    || id = searchText
                    || label.Contains(searchText, StringComparison.OrdinalIgnoreCase))
                |> itemOptions

        itemContent contentId searchText (if failed then Some "Items could not be loaded." else None) choices

    let itemSearchTargets =
        [ "item_query", "fve-select-item-popup"
          "firstitem_query", "fve-select-firstitem-popup"
          "seconditem_query", "fve-select-seconditem-popup"
          "components_loading_item_query", "fve-select-components_loading_item-popup" ]

    let accountOptions =
        fveSelectContent {
            fveSelectParentItem {
                _value "assets"
                _label "Assets"
                _expanded true
                fveSelectParentItem {
                    _value "current"
                    _label "Current assets"
                    _expanded true
                    fveSelectItem { _value "operating"; "Operating checking" }
                    fveSelectItem { _value "receivable"; "Accounts receivable" }
                }
                fveSelectParentItem {
                    _value "reserves"
                    _label "Reserves"
                    fveSelectItem { _value "reserve"; "Reserve checking" }
                    fveSelectItem { _value "savings"; "Savings" }
                }
            }
            fveSelectParentItem {
                _value "liabilities"
                _label "Liabilities"
                _disabled true
                fveSelectItem { _value "card"; "Business credit card" }
                fveSelectItem { _value "payable"; "Accounts payable" }
            }
            fveSelectItem { _value "revenue"; "Revenue" }
        }

    let accountSelect =
        fveSelect {
            _name "parentAccount"
            _ariaLabel "Parent account"
            _placeholder "Choose an account"
            _searchable true
            accountOptions
        }

    let multipleAccounts =
        fveSelect {
            _name "accounts"
            _ariaLabel "Accounts"
            _multiple true
            _values ["savings"]
            accountOptions
        }

    let composedStatusSelect =
        let icon (name: IconName) = fveIcon { _name name; _size Size.Small }

        let active = ("active", "Active", false)
        let pendingChoice = ("pending", "Pending", false)
        let scheduled = ("scheduled", "Scheduled", false)

        fveField {
            fveLabel {
                _for "components-composed-status"
                "Composed status"
            }

            fveSelect {


                _value "active"

                fveSelectContent {
                    _id "composed-status-content"

                    fveSelectGroup {
                        _label "Current"

                        fveSelectItem {
                            let value, label, disabled = active
                            _value value
                            _label label
                            _disabled disabled

                            span {
                                _class "flex flex-wrap items-center gap-x-2 gap-y-1 font-normal"
                                icon IconName.Bolt

                                span {
                                    _class "whitespace-nowrap"
                                    "Active"
                                }
                            }
                        }

                    }

                    fveSelectGroup {
                        _label "Upcoming"

                        fveSelectItem {
                            let value, label, disabled = pendingChoice
                            _value value
                            _label label
                            _disabled disabled

                            span {
                                _class "flex flex-wrap items-center gap-x-2 gap-y-1 font-normal"
                                icon IconName.Clock

                                span {
                                    _class "whitespace-nowrap"
                                    "Pending"
                                }
                            }
                        }

                        fveSelectItem {
                            let value, label, disabled = scheduled
                            _value value
                            _label label
                            _disabled disabled

                            span {
                                _class "flex flex-wrap items-center gap-x-2 gap-y-1 font-normal"

                                icon IconName.CalendarDays

                                span {
                                    _class "whitespace-nowrap"
                                    "Scheduled"
                                }
                            }
                        }

                    }
                }

                _name "composedStatus"
                _id "components-composed-status"
            }
        }

    let loadingItemCombobox =
        fveField {
            fveLabel {
                _for "components-loading-item"
                "Loading items"
            }

            fveSelect {



                _searchable true
                _filter false
                _name "loadingItem"
                _id "components-loading-item"

                fveSelectContent {
                    _loading true
                    _loadingMessage "Loading items"
                }
            }
        }

    let validationItemCombobox =
        fveField {
            fveLabel {
                _for "components-validated-item"
                "Item with validation"
            }

            fveSelect {



                _searchable true


                _name "validatedItem"
                _id "components-validated-item"

                fveSelectContent {
                    for choice in itemOptions searchItems do
                        fveSelectItem {
                            let value, label, disabled = choice
                            _value value
                            _label label
                            _disabled disabled
                        }
                }

                _ariaInvalid (Option.isSome (Some "Choose an available item."))

                _ariaDescribedby (
                    String.concat
                        " "
                        [ ("components-validated-item") + "-description"
                          if Option.isSome (Some("Choose an available item.")) then
                              ("components-validated-item") + "-validation" ]
                )
            }

            fveFieldDescription {
                _id ("components-validated-item" + "-description")
                "Choose an item before continuing."
            }

            match Some "Choose an available item." with
            | Some message ->
                fveFieldError {
                    _id ("components-validated-item" + "-validation")
                    message
                }
            | None -> ()
        }

    let disabledItemCombobox =
        fveField {
            fveLabel {
                _for "components-disabled-item"
                "Unavailable item"
            }

            fveSelect {



                _searchable true
                _value "101"
                _name "disabledItem"
                _id "components-disabled-item"
                _disabled true

                fveSelectContent {
                    for choice in itemOptions searchItems do
                        fveSelectItem {
                            let value, label, disabled = choice
                            _value value
                            _label label
                            _disabled disabled
                        }
                }
            }
        }

    let pendingItemCombobox =
        fveField {
            fveLabel {
                _for "components-pending-item"
                "Updating item"
            }

            fveSelect {



                _searchable true
                _value "102"
                _readonly true
                _ariaBusy true
                _name "pendingItem"
                _id "components-pending-item"

                fveSelectContent {
                    for choice in itemOptions searchItems do
                        fveSelectItem {
                            let value, label, disabled = choice
                            _value value
                            _label label
                            _disabled disabled
                        }
                }
            }
        }

    let private selectSource = [ "selectStatusOptions" ]
    let private comboboxSource = [ "searchItems"; "itemOptions" ]
    let private remoteSource = comboboxSource @ [ "searchEvents"; "retrySearch" ]

    let reviewerTrigger =
        div {
            _class "grid justify-items-start gap-2"
            fveSelect {
                _id "reviewer-picker"; _name "reviewer"; _ariaLabel "Assign reviewer"; _searchable true
                _dataOn ("fve-select-change", "document.getElementById('assigned-reviewer').textContent = evt.detail.value")
                fveSelectTrigger {
                    fveButton {
                        _variant ButtonVariant.Ghost
                        fveIcon { _name IconName.Plus; _variant IconVariant.Mini }
                        "Assign reviewer"
                    }
                }
                fveSelectContent {
                    fveSelectHeader { "Available for review today" }
                    for reviewer in ["Alex Morgan"; "Jamie Lee"; "Riley Chen"] do
                        fveSelectItem { _value reviewer; text reviewer }
                }
            }
            output { _id "assigned-reviewer"; _class "text-sm"; "Unassigned" }
        }

    let examples () =
            [ sample "select-default" "Basic" [ "frequencyOptions"; "defaultSelect" ] (fieldSurface defaultSelect)
              sample
                  "select-composed"
                  "Custom items and groups"
                  [ "composedStatusSelect" ]
                  (fieldSurface composedStatusSelect)
              sample "select-trigger" "Custom trigger" ["reviewerTrigger"] (fieldSurface reviewerTrigger)
              |> note (p { "Use a button when the trigger describes an action. Put context for the choices in a header so it stays visible during search." })
              sample "select-nested" "Nested items" [ "accountOptions"; "accountSelect" ] (fieldSurface accountSelect)
              |> note (p {
                  "Use "; Html.code { "fveSelectGroup" }; " for a static heading or "; Html.code { "fveSelectParentItem" }; " to nest selectable items. Select a parent by its label or expand it with the chevron. Search reveals matching items and their ancestors. During search, press Alt+Right to expand a parent or Alt+Left to collapse it, even when the parent is disabled."
              })
              sample
                  "select-multiple"
                  "Multiple selection"
                  [ "memberOptions"; "selectedMembersSelect" ]
                  (fieldSurface selectedMembersSelect)
              sample
                  "select-search"
                  "Local search"
                  (comboboxSource @ [ "staticItemCombobox" ])
                  (fieldSurface staticItemCombobox)
              |> note (p { "Set "; Html.code { "_searchable true" }; " to search inside the panel. You can also start typing while the trigger has focus." })
              sample
                  "select-search-multiple"
                  "Searchable multiple selection"
                  [ "memberOptions"; "multipleMembersCombobox" ]
                  (fieldSurface multipleMembersCombobox)
              serverSample
                  "select-search-remote"
                  "Remote search"
                  (remoteSource
                   @ [ "itemContent"
                       "itemCombobox"
                       "itemComboboxOptions"
                       "selectSearchQuery"
                       "itemSearchHandler"
                       "itemSearchRoutes" ])
                  (fieldSurface itemCombobox)
              |> note (p { "Set "; Html.code { "_filter false" }; " to show server results without filtering them again." })
              sample
                  "select-validation"
                  "Form validation"
                  (formSource @ selectSource @ [ "selectFormRegion"; "statusSelect" ])
                  (fieldSurface statusSelect)
              sample
                  "select-disabled"
                  "Disabled"
                  (selectSource @ [ "disabledStatusSelect" ])
                  (fieldSurface disabledStatusSelect)
              sample
                  "select-pending"
                  "Pending"
                  (selectSource @ [ "pendingStatusSelect" ])
                  (fieldSurface pendingStatusSelect) ]

    let fixtureExamples () =
            [ sample "select-default" "Default" [ "frequencyOptions"; "defaultSelect" ] (fieldSurface defaultSelect)
              sample "select-nested-multiple" "Multiple accounts" [ "accountOptions"; "multipleAccounts" ] (fieldSurface multipleAccounts)
              sample "select" "Selected-item alignment (default)" [ "basicSelect" ] (fieldSurface basicSelect)
              sample "select-help" "With help text" [ "selectWithHelp" ] (fieldSurface selectWithHelp)
              sample
                  "select-edge"
                  "Explicit trigger-edge position"
                  [ "edgeAlignedSelect" ]
                  (fieldSurface edgeAlignedSelect)
              sample
                  "select-validation"
                  "Required selection with validation"
                  (formSource @ selectSource @ [ "selectFormRegion"; "statusSelect" ])
                  (fieldSurface statusSelect)
              sample
                  "select-disabled"
                  "Disabled"
                  (selectSource @ [ "disabledStatusSelect" ])
                  (fieldSurface disabledStatusSelect)
              sample
                  "select-pending"
                  "Pending"
                  (selectSource @ [ "pendingStatusSelect" ])
                  (fieldSurface pendingStatusSelect)
              sample
                  "select-multiple"
                  "Multiple selection"
                  [ "memberOptions"; "multipleMembersSelect" ]
                  (fieldSurface multipleMembersSelect)
              sample
                  "select-multiple-selected"
                  "With several selected"
                  [ "memberOptions"; "selectedMembersSelect" ]
                  (fieldSurface selectedMembersSelect)
              sample
                  "select-multiple-validation"
                  "Multiple selection with validation"
                  (formSource @ [ "memberOptions"; "multipleSelectForm" ])
                  (fieldSurface (multipleSelectForm [] None None))
              sample
                  "select-multiple-disabled"
                  "Multiple selection, disabled"
                  [ "memberOptions"; "disabledMembersSelect" ]
                  (fieldSurface disabledMembersSelect)
              sample
                  "select-multiple-pending"
                  "Multiple selection, pending"
                  [ "memberOptions"; "pendingMembersSelect" ]
                  (fieldSurface pendingMembersSelect)
              sample
                  "select-search"
                  "Searchable"
                  (comboboxSource @ [ "staticItemCombobox" ])
                  (fieldSurface staticItemCombobox)
              sample
                  "select-composed"
                  "Composed groups and icon items"
                  [ "composedStatusSelect" ]
                  (fieldSurface composedStatusSelect)
              serverSample
                  "select-search-remote"
                  "Searchable with remote results"
                  (remoteSource
                   @ [ "itemContent"
                       "itemComboboxView"
                       "itemCombobox"
                       "itemComboboxOptions"
                       "selectSearchQuery"
                       "itemSearchTargets"
                       "itemSearchHandler"
                       "itemSearchRoutes" ])
                  (fieldSurface itemCombobox)
              serverSample
                  "select-search-isolation"
                  "Independent searches sharing one endpoint"
                  (remoteSource
                   @ [ "itemContent"
                       "itemComboboxView"
                       "isolatedItemComboboxes"
                       "itemComboboxOptions"
                       "selectSearchQuery"
                       "itemSearchTargets"
                       "itemSearchHandler"
                       "itemSearchRoutes"
                       "itemFixtureSearchRoutes" ])
                  (fieldSurface isolatedItemComboboxes)
              sample
                  "select-search-validation"
                  "Searchable with validation"
                  (comboboxSource @ [ "validationItemCombobox" ])
                  (fieldSurface validationItemCombobox)
              sample
                  "select-search-loading"
                  "Searchable, loading"
                  [ "loadingItemCombobox" ]
                  (fieldSurface loadingItemCombobox)
              sample
                  "select-search-disabled"
                  "Searchable, disabled"
                  (comboboxSource @ [ "disabledItemCombobox" ])
                  (fieldSurface disabledItemCombobox)
              sample
                  "select-search-pending"
                  "Searchable, pending"
                  (comboboxSource @ [ "pendingItemCombobox" ])
                  (fieldSurface pendingItemCombobox)
              sample
                  "select-search-multiple"
                  "Searchable multiple selection"
                  [ "memberOptions"; "multipleMembersCombobox" ]
                  (fieldSurface multipleMembersCombobox)
              serverSample
                  "select-search-multiple-remote"
                  "Searchable multiple selection with remote results"
                  [ "memberOptions"
                    "searchEvents"
                    "retrySearch"
                    "remoteMembersContent"
                    "remoteMembersView"
                    "remoteMembersCombobox"
                    "searchMemberOptions"
                    "remoteMembersField"
                    "remoteMembersOptions"
                    "selectSearchQuery"
                    "remoteMemberSearch"
                    "remoteMembersRoutes" ]
                  (fieldSurface remoteMembersCombobox)
              sample
                  "select-search-multiple-validation"
                  "Searchable multiple selection with validation"
                  (formSource @ [ "memberOptions"; "multipleComboboxForm" ])
                  (fieldSurface (multipleComboboxForm [] None None))
              sample
                  "select-search-multiple-loading"
                  "Searchable multiple selection, loading"
                  [ "memberOptions"; "loadingMembersCombobox" ]
                  (fieldSurface loadingMembersCombobox)
              sample
                  "select-search-multiple-disabled"
                  "Searchable multiple selection, disabled"
                  [ "memberOptions"; "disabledMembersCombobox" ]
                  (fieldSurface disabledMembersCombobox)
              sample
                  "select-search-multiple-pending"
                  "Searchable multiple selection, pending"
                  [ "memberOptions"; "pendingMembersCombobox" ]
                  (fieldSurface pendingMembersCombobox) ]


    let private galleryContent : Content =
        { description = "A list for selecting one or more values with built-in keyboard navigation. For actions and links, use Dropdown menu. For forms and other interactive content, use Popover."
          usage = [
              p { "On fve-select-change, read evt.detail.value or evt.detail.values. For searchable selects, fve-select-open and fve-select-close expose the search input as evt.detail.search." }
              p {
                  "Use "; Html.code { "fveSelect" }; " for one option or add "; Html.code { "_multiple true" }; " for several (replaces fveMultiSelect). For free-form text with suggestions, use "
                  fveLink { _href "/components/input#components-input-suggestions"; _underline LinkUnderline.Always; "Input" }
                  "."
              }
          ]
          sections = []
          apiCategory = Some "select" }

    let private page samples =
        gallery selectRegistration galleryContent samples
        |> withDescriptionLinks [ "Dropdown menu", "/components/dropdown-menu"; "Popover", "/components/popover" ]

    let selectPage = page (examples ())
    let selectFixturePage = page (fixtureExamples ())
