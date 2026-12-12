namespace Docs.Pages

open System.Globalization
open FSharp.ViewEngine
open FSharp.ViewEngine.Components
open type Html
open type Datastar
open Ledger.Domain

module internal ComponentShowcase =
    let private culture = CultureInfo.GetCultureInfo "en-US"
    let private money (amount: decimal) = amount.ToString("C2", culture)
    let private icon (name: IconName) = fveIcon { _name name; _variant IconVariant.Micro }

    let private card (title: string) (body: HtmlElement) =
        fveCard {
            div {
                _class "grid min-w-0 gap-5"
                p { _class "text-base font-semibold"; title }
                body
            }
        }

    let private previewDialog id (title: string) (body: HtmlElement) =
        let closeId = id + "-close"
        fveDialog {
            _id id
            _label title
            _initialFocus closeId
            _dismissOnBackdrop true
            body
            fveDialogFooter { fveDialogClose { _id closeId; _ariaControls id; "Close" } }
        }

    let private controls =
        let dialogId = "overview-transaction-dialog"
        let row = findTransaction 203
        fveCard {
            form {
                _ariaLabel "Transaction review controls"
                _class "grid min-w-0 gap-5"
                _dataOn ("submit", "evt.preventDefault()")
                div {
                    _class "flex flex-wrap items-center gap-2"
                    fveDialogTrigger {
                        fveButton {
                            _ariaControls dialogId
                            _color Color.Primary
                            _variant ButtonVariant.Solid
                            _dataOn ("click", "const fields = el.closest('form').elements; $_overview_amount = fields.amount.value; $_overview_note = fields.notes.value")
                            "Review"
                            icon IconName.ArrowRight
                        }
                    }
                    fveButton { _type "reset"; _variant ButtonVariant.Soft; "Reset" }
                    fveToggleGroup {
                        _id "overview-flag"
                        _ariaLabel "Review flag"
                        _name "flag"
                        _allowEmpty true
                        _variant ToggleGroupVariant.Spaced
                        fveToggleGroupItem { _value "flag"; _label "Flag"; icon IconName.Flag; "Flag" }
                    }
                }
                div {
                    _class "flex min-w-0 flex-wrap items-center gap-2"
                    fveInputGroup {
                        _class "flex-[1_1_9rem] [&>input]:basis-12!"
                        fveInputGroupAddon { _ariaHidden true; "$" }
                        fveInput {
                            _type InputType.Number
                            _name "amount"
                            _ariaLabel "Amount in dollars"
                            _min "0"
                            _value (string row.amount)
                        }
                        fveInputGroupAddon { _position InputGroupPosition.InlineEnd; _ariaHidden true; "USD" }
                    }
                    fveButtonGroup {
                        _ariaLabel "Adjust amount"
                        fveButton { _ariaLabel "Decrease amount"; _dataOn ("click", "el.closest('form').elements.amount.stepDown()"); icon IconName.Minus }
                        fveButton { _ariaLabel "Increase amount"; _dataOn ("click", "el.closest('form').elements.amount.stepUp()"); icon IconName.Plus }
                    }
                }
                fveTextarea { _name "notes"; _ariaLabel "Review notes"; _placeholder "Add a note…"; _rows 3 }
                div {
                    _class "flex flex-wrap items-center justify-between gap-3"
                    div {
                        _class "flex flex-wrap gap-2"
                        fveBadge { _color Color.Success; "Verified" }
                        fveBadge { _color Color.Warning; "Needs review" }
                    }
                    div {
                        _class "flex flex-wrap items-center gap-3"
                        fveRadio { _name "direction"; _ariaLabel "Incoming"; _value "in" }
                        fveRadio { _name "direction"; _ariaLabel "Outgoing"; _value "out"; _checked true }
                        fveCheckbox { _name "includeReceipt"; _ariaLabel "Include receipt"; _checked true }
                        fveSwitch { _name "followUp"; _ariaLabel "Follow up" }
                    }
                }
            }
            previewDialog dialogId row.description (fveDescriptionList {
                fveDescriptionListItem { _label "Date"; row.date.ToString("MMM d, yyyy", culture) }
                fveDescriptionListItem { _label "Amount (USD)"; span { _dataText "$_overview_amount || '—'" } }
                fveDescriptionListItem { _label "Note"; span { _dataText "$_overview_note || '—'" } }
            })
        }

    let private savingsGoals =
        card "Savings goals" (fragment {
            for id, target in [ 102, 10000M; 104, 15000M ] do
                let account = findAccount id
                let saved = balance initialRecords account
                fveProgress {
                    _ariaLabel account.name
                    _value (string saved)
                    _max (string target)
                    p {
                        _class "text-sm tabular-nums text-[var(--fve-muted-text)]"
                        saved.ToString("C0", culture) + " of " + target.ToString("C0", culture)
                    }
                }
        })

    let private accountAccess =
        let dialogId = "overview-access-dialog"
        card "Account access" (fragment {
            fveField {
                fveLabel { _for "overview-email"; "Email" }
                fveInput { _id "overview-email"; _type InputType.Email; _autocomplete "off"; _placeholder "Email address" }
            }
            fveField {
                fveLabel { _for "overview-password"; "Password" }
                fveInput { _id "overview-password"; _masked true; _autocomplete "off"; _value "demo-access" }
            }
            fveField {
                _layout FieldLayout.Horizontal
                fveCheckbox { _id "overview-remember" }
                fveLabel { _for "overview-remember"; "Remember me" }
            }
            fveDialogTrigger {
                fveButton {
                    _class "w-full"
                    _ariaControls dialogId
                    _variant ButtonVariant.Solid
                    icon IconName.LockClosed
                    "Sign in"
                }
            }
            previewDialog dialogId "Sign-in preview" (p { "This example stays on the page. No credentials were sent." })
        })

    let private balanceHistory =
        let checking = findAccount 101
        let scope = Set.singleton checking.id
        let checkingBalance = balance initialRecords checking
        let endDate = transactions |> List.maxBy _.date |> _.date
        let balanceOn date =
            checkingBalance - (transactions |> List.filter (fun row -> row.date > date) |> List.sumBy (change scope))
        let shortDate (date: System.DateOnly) = date.ToString("MMM d", culture)
        let history days =
            let dates = [| for day in days - 1 .. -1 .. 0 -> endDate.AddDays(-day) |]
            let values = dates |> Array.map balanceOn
            let options =
                {| grid = {| left = 4; right = 4; top = 8; bottom = 4 |}
                   tooltip = {| trigger = "axis" |}
                   xAxis = {| ``type`` = "category"; boundaryGap = false; show = false; data = dates |> Array.map shortDate |}
                   yAxis = {| ``type`` = "value"; show = false; scale = true |}
                   series =
                       [| {| name = "Balance (USD)"; ``type`` = "line"; data = values
                             showSymbol = false; lineStyle = {| width = 2.5 |}; areaStyle = {| opacity = 0.16 |} |} |] |}
            div {
                _class "grid min-w-0 gap-2"
                _dataShow $"$_overview_period == '{days}'"
                if days <> 90 then _style "display:none"
                fveChart {
                    _id $"overview-balance-{days}"
                    _style "--fve-chart-height:9rem"
                    _ariaLabel $"{checking.name} balance over {days} days, from {money values[0]} to {money checkingBalance}"
                    _options options
                }
                div {
                    _class "flex justify-between gap-2 text-xs text-[var(--fve-muted-text)]"
                    span { shortDate dates[0] }
                    span { shortDate endDate }
                }
            }
        fveCard {
            div {
                _class "grid min-w-0 grid-cols-1 gap-4"
                _attr ("data-signals__root", "{_overview_period: '90'}")
                div {
                    _class "flex min-w-0 flex-wrap items-center justify-between gap-3"
                    fveMetric { _label checking.name; money checkingBalance }
                    fveToggleGroup {
                        _id "overview-period"
                        _name "period"
                        _ariaLabel "Balance history period"
                        _value "90"
                        _dataOn ("change", "$_overview_period = el.querySelector('input').value")
                        fveToggleGroupItem { _value "30"; "30 days" }
                        fveToggleGroupItem { _value "90"; "90 days" }
                    }
                }
                history 90
                history 30
            }
        }

    let private recentTransactions =
        let recent = transactions |> List.sortByDescending (fun row -> row.date, row.id) |> List.take 4
        card "Recent transactions" (fveTable {
            _ariaLabel "Recent transactions"
            _density Density.Comfortable
            _surface Surface.Panel
            fveTableHeader {
                fveTableRow {
                    fveTableHead { "Transaction" }
                    fveTableHead { _class "text-right"; "Amount" }
                }
            }
            fveTableBody {
                for row in recent do
                    fveTableRow {
                        fveTableHead {
                            _scope "row"
                            div {
                                _class "grid items-center justify-items-start gap-1 whitespace-normal @min-[19.75rem]/fve-table:grid-cols-[1fr_6rem]"
                                span { _class "font-medium text-[var(--fve-brand-text)]"; row.description }
                                match row.status with
                                | TransactionStatus.Verified -> fveBadge { _color Color.Success; "Verified" }
                                | TransactionStatus.NeedsReview -> fveBadge { _color Color.Warning; "Needs review" }
                            }
                        }
                        fveTableCell { _class "w-px text-right tabular-nums"; money row.amount }
                    }
            }
        })

    let private preferences =
        let setting id (label: string) (description: string) enabled =
            fveField {
                _layout FieldLayout.Horizontal
                fveFieldContent {
                    fveLabel { _for id; label }
                    fveFieldDescription { _id (id + "-help"); description }
                }
                fveSwitch { _id id; _name id; _checked enabled; _ariaDescribedby (id + "-help") }
            }
        card "Notification preferences" (fragment {
            fveField {
                fveLabel { _for "overview-delivery"; "Delivery method" }
                fveSelect {
                    _id "overview-delivery"
                    _name "delivery"
                    _value "Email"
                    _nativeFallback true
                    fveSelectContent {
                        for channel in [ "Email"; "Text message"; "Push notification" ] do
                            fveSelectItem { _value channel; _label channel }
                    }
                }
            }
            setting "overview-transaction-alerts" "Transaction alerts" "Get notified when money moves." true
            setting "overview-weekly-summary" "Weekly summary" "Review your activity every Monday." false
        })

    let render =
        div {
            _class "flex min-w-0 flex-wrap items-start gap-6"
            _attr ("data-components-showcase", "")
            for column in [ [ controls; savingsGoals; accountAccess ]; [ balanceHistory; recentTransactions; preferences ] ] do
                div {
                    _class "flex min-w-0 flex-[1_1_20rem] flex-col gap-6"
                    yield! column
                }
        }
