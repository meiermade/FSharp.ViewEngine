namespace Example.UI.Views

open System
open FSharp.ViewEngine
open Example.Components
open Example.UI.Views
open type Html
open type Svg
open type Datastar
open Model
open ViewData
open Controls

module internal Collection =
    let private pending = "_example_collection_pending"
    let private submissionAttributes (query: Query) =
        [ _dataIndicator (pending, ["root"]); _dataOn ("submit", query.submitAction pending) ]
    let private pendingButtonAttributes blocked =
        [ _dataAttr ("disabled", if blocked then "true" else "$" + pending)
          _dataAttr ("aria-busy", "$" + pending + " ? 'true' : null") ]

    let restoreAction (query: Query) page =
        let pristine = query.records.unchanged
        form {
            _id (elementId query "template-restore-records-form")
            _method "post"
            _action (collectionHref query page)
            _class "inline-flex max-w-full"
            for attribute in submissionAttributes query do attribute
            editorContextFields query
            fveButton {
                _type "submit"; _name "action"; _value "reset-records"
                _disabled pristine
                for attribute in pendingButtonAttributes pristine do attribute
                _class "max-w-full"
                "Restore records"
            }
        }

    let notifications (query: Query) =
        fveNotificationRegion {
            _id (elementId query "template-collection-notifications")
            _ariaLabel "Collection notifications"
            match query.notification with
            | None -> ()
            | Some result ->
                let title, message, color =
                    match result.state with
                    | "selection-deleted" ->
                        let noun = if result.count = 1 then result.resource.Substring(0, result.resource.Length - 1) else result.resource
                        $"{result.count} {noun} deleted", "The selected records were removed.", Color.Success
                    | "selection-reset" -> "Records restored", "You can select and delete records again.", Color.Success
                    | _ -> "Choose available records", "The selection is empty or contains records that are no longer available. Nothing was deleted.", Color.Error
                let id = elementId query ("template-result-" + result.id)
                let announcement = if color = Color.Error then LiveAnnouncement.Assertive else LiveAnnouncement.Polite
                fveNotification {
                    _id id; _label title; _color color; _announcement announcement
                    if color = Color.Error then _persistent true
                    else _ttl 5000
                    p { message }
                }
        }

    let private deletionConfirmation (query: Query) (kind: string) page =
        let id = elementId query ("template-" + kind + "-delete-selection")
        let formId, cancelId = id + "-form", id + "-cancel"
        let triggerId = elementId query ("template-" + kind + "-delete-selected")
        let noun = if query.selection.Length = 1 then kind.Substring(0, kind.Length - 1) else kind
        let label = $"Delete {query.selection.Length} {noun}?"
        let blocked = query.state = "delete-blocked"
        let body = fragment {
            if blocked then
                notice query (id + "-blocked") "Nothing was deleted"
                    "Root accounts and accounts with children, a balance, or transactions cannot be deleted. Cancel and change the selection." Color.Error
            fveDescriptionList {
                for key in query.selection do
                    if kind = "accounts" then
                        let account = query.records.accounts |> List.find (fun row -> string row.id = key)
                        fveDescriptionListItem {
                            _label account.name
                            $"{string account.accountType} · {money (account.balance)}"
                        }
                    else
                        let transaction = query.records.transactions |> List.find (fun row -> string row.id = key)
                        fveDescriptionListItem {
                            _label transaction.description
                            $"{date transaction.date} · {money transaction.amount}"
                        }
            }
            form {
                _id formId
                _method "post"
                _action (collectionHref query page)
                for attribute in submissionAttributes query do attribute
                editorContextFields query
                for key in query.selection do hidden (if kind = "accounts" then "accountIds" else "transactionIds") key
            }
        }
        let actions = fragment {
            fveButton {
                _id cancelId
                _type "button"
                _variant ButtonVariant.Outline
                _dataOn ("click", $"document.getElementById('{id}').close()")
                "Cancel"
            }
            formSubmit Color.Error
                ([ _form formId; _name "action"; _value "delete-selected"; _disabled blocked ] @ pendingButtonAttributes blocked)
                "Delete"
        }
        fveDialog {
            _id id
            _label label
            _initialFocus cancelId
            _dismissOnBackdrop true
            _class "max-sm:w-[calc(100%-1rem)] max-sm:max-w-[calc(100%-1rem)] max-sm:[&>div]:p-3 [&_h2]:break-words"
            _dataPreserveAttr "open"
            _dataInit $"queueMicrotask(() => {{ if (el.isConnected && !el.open) el.showModal(); document.getElementById('{cancelId}')?.focus() }})"
            _dataOn ("close", $"document.getElementById('{triggerId}')?.focus(); el.remove()")
            body
            fveDialogFooter { _class "flex-wrap"; actions }
        }
    // This collection composition belongs to Ledger, not the installed Components library.

    type CollectionFilter =
        { name: string
          label: string
          value: string
          options: (string * string) list }

    let private sortFields kind =
        if kind = "accounts" then [ "name", "Name", "text"; "balance", "Balance", "number"; "total", "Total balance", "number" ]
        else [ "date", "Date", "date"; "amount", "Amount", "number"; "description", "Description", "text" ]

    let sortRules kind (value:string) =
        let fields = sortFields kind
        value.Split(',')
        |> Array.choose (fun token ->
            let token = if token = "balance" then "balance-desc" else token
            fields |> List.tryPick (fun (key,_,_) ->
                if token = key + "-asc" then Some(key, false)
                elif token = key + "-desc" then Some(key, true)
                else None))
        |> Array.distinctBy fst |> Array.toList

    let ordered rules compareField fallback =
        List.sortWith (fun a b ->
            rules |> List.tryPick (fun (key,desc) ->
                let result = if desc then compareField key b a else compareField key a b
                if result = 0 then None else Some result)
            |> Option.defaultWith (fun () -> fallback a b))

    let collection (query: Query) kind (filters: CollectionFilter list) matchCount (rows: HtmlElement) =
        let page =
            if kind = "accounts" then
                ApplicationPage.Accounts
            else
                ApplicationPage.Transactions

        let selectionId = elementId query ("template-" + kind + "-selection")
        let formId = elementId query ("template-" + kind + "-batch-form")

        let countSignal =
            (elementId query ("template-" + kind + "-selection-count")).Replace('-', '_')

        let deleteSelected =
            formSubmit Color.Error
                ([ _id (elementId query ("template-" + kind + "-delete-selected")); _form formId; _name "action"; _value "prepare-delete" ] @ pendingButtonAttributes false)
                "Delete selected"

        div {
            _attr ("data-ledger-collection", kind)
            _class "flex min-h-0 flex-1 flex-col"
            _dataSignals (countSignal, ["root"; "ifmissing"], "0")
            _dataSignals (pending, ["root"; "ifmissing"], "false")
            _dataOn ("fve-table-selection-change", $"${countSignal} = evt.detail.keys.length")

            if query.state = "selection-deleted" || query.state = "selection-reset" then
                _dataOn ("fve-interaction-complete", [ "window" ], $"document.getElementById('{selectionId}')?.dispatchEvent(new CustomEvent('fve-selection-clear')); ${countSignal} = 0;")
            div {
                _id (elementId query ("template-" + kind + "-toolbar"))
                _attr ("data-ledger-collection-toolbar", "true")
                _class "shrink-0 bg-[var(--fve-background)] pb-4"
                if query.state = "delete-confirm" || query.state = "delete-blocked" then
                    deletionConfirmation query kind page
                let request =
                    """
el.searchPending = false;
const search = evt.type === 'submit';
const field = el.elements.namedItem('search');
if (!search || field.value !== field.defaultValue) {
    window.fveNavigationRequest?.abort();
    window.fveNavigationRequest = new AbortController();
    el.searchRequest = search ? window.fveNavigationRequest : null;
    const headers = search ? { 'X-FVE-Search': '1' } : {};
    @get(el.action, { contentType: 'form', headers, requestCancellation: window.fveNavigationRequest, retry: 'never' });
}
                    """
                form {
                    _id (elementId query ("template-" + kind + "-filters-form"))
                    _dataOn (
                        "input",
                        """
if (evt.target.name === 'search') {
    el.searchRequest?.abort();
    el.searchPending = !evt.isComposing;
}
                        """
                    )
                    _dataOn ("popstate", ["window"], "el.searchPending = false")
                    _dataOn ("input", ["debounce.200ms"], "if (evt.target.name === 'search' && el.searchPending) el.requestSubmit()")
                    _dataOn ("compositionend", "if (evt.target.name === 'search') evt.target.dispatchEvent(new Event('input', { bubbles: true }))")
                    _dataOn (
                        "datastar-fetch",
                        """
if (evt.detail.type === 'started' && evt.detail.el !== el) {
    el.searchPending = false;
    el.searchRequest?.abort();
}
                        """
                    )
                    _dataOn ("submit", request)
                    _dataOn ("fve-filter-change", request)
                    _dataOn ("fve-sort-change", request)
                    _action (getFormPath query page)

                    _ariaLabel (
                        if kind = "accounts" then
                            "Account filters"
                        else
                            "Transaction filters"
                    )

                    _class "flex min-w-0 items-center gap-2"

                    _dataShow $"${countSignal} == 0"

                    contextFields
                        { query with
                            specState = "default"
                            resource = "" }

                    for name, value in collectionQueryPairs query do
                        if name <> "search" && name <> "sort" && not (filters |> List.exists (fun f -> f.name = name)) then
                            hidden name value

                    div {
                        _class "min-w-0 flex-1"

                        fveField {
                            fveLabel {
                                _for (
                                    elementId
                                        query
                                        ("template-"
                                         + (if kind = "accounts" then "account" else "transaction")
                                         + "-search")
                                )

                                _class "sr-only"
                                Html.text ("Search " + kind)
                            }

                            fveInputGroup {
                                _attr ("data-collection-search", "")
                                _class "flex-nowrap! [&>input]:flex-1! has-[input:placeholder-shown]:[&_[data-search-clear]]:invisible has-[input:disabled]:[&_[data-search-clear]]:invisible has-[input:read-only]:[&_[data-search-clear]]:invisible"
                                fveInput {
                                    _id (elementId query ("template-" + (if kind = "accounts" then "account" else "transaction") + "-search"))
                                    _name "search"
                                    _type InputType.Search
                                    _class "[&::-webkit-search-cancel-button]:appearance-none"
                                    _value query.search
                                    _placeholder ("Search " + kind)
                                }
                                fveInputGroupAddon {
                                    _ariaHidden true
                                    fveIcon { _name IconName.MagnifyingGlass; _size Size.Small }
                                }
                                fveInputGroupAddon {
                                    _position InputGroupPosition.InlineEnd
                                    fveButton {
                                        _type "button"
                                        _attr ("data-search-clear", "")
                                        _ariaLabel ("Clear Search " + kind)
                                        _variant ButtonVariant.Ghost
                                        _size Size.ExtraSmall
                                        _padding Padding.Uniform
                                        _dataOn ("click", "const field = el.closest('[data-collection-search]').querySelector('input'); if (!field.disabled && !field.readOnly) { field.value = ''; field.focus(); field.dispatchEvent(new Event('input', {bubbles: true})); field.dispatchEvent(new Event('change', {bubbles: true})); }")
                                        fveIcon { _name IconName.XMark; _variant IconVariant.Micro }
                                    }
                                }
                            }
                        }
                    }

                    fveFilter {
                        _id (elementId query ("template-" + kind + "-filter"))
                        for filter in filters do
                            fveFilterField {
                                _name filter.name
                                _label filter.label
                                _multiple true
                                _values (filterValues filter.value)
                                if filter.name = "account" then
                                    _searchable true; _placeholder "Search accounts"
                                    yield! accountChoices query.records.accounts
                                else
                                    for value, label in filter.options do
                                        fveFilterItem { _value value; Html.text label }
                            }
                    }
                    fveSort {
                        _id (elementId query ("template-" + kind + "-sort"))
                        fveSortContent {
                            _id (elementId query ("template-" + kind + "-rules"))
                            _value (sortRules kind query.sort |> List.map (fun (key,desc) -> key + (if desc then "-desc" else "-asc")) |> String.concat ",")
                            for key,label,fieldType in sortFields kind do
                                fveSortField { _name key; _label label; _type fieldType }
                        }
                    }
                }

                div {
                    _id (elementId query ("template-" + kind + "-selection-toolbar"))
                    _attr ("data-ledger-selection-toolbar", "true")
                    _class "flex min-w-0 flex-wrap items-center gap-3"
                    _dataShow $"${countSignal} > 0"
                    _style "display:none"

                    span {
                        _class "text-sm font-medium"
                        _dataText $"${countSignal} + ' selected'"
                    }

                    deleteSelected

                    fveButton {
                        _variant ButtonVariant.Ghost

                        _dataOn (
                            "click",
                            $"document.getElementById('{selectionId}').dispatchEvent(new CustomEvent('fve-selection-clear')); requestAnimationFrame(() => el.closest('[data-ledger-collection]').querySelector('input[type=search]').focus())"
                        )

                        "Clear all"
                    }
                }

            }

            p {
                _id (elementId query ("template-" + kind + "-result-count"))
                _class "sr-only"
                _role "status"
                Html.text ($"Matching {kind}: {matchCount}")
            }

            form {
                _id formId
                _method "post"
                _action (collectionHref query page)
                for attribute in submissionAttributes query do attribute
                _ariaLabel ("Selected " + kind + " actions")
                _class "flex min-h-0 flex-1 flex-col"
                contextFields query

                for name, value in collectionQueryPairs query do
                    hidden name value

                rows
            }
        }
