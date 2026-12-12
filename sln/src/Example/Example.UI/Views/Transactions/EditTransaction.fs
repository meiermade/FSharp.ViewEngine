namespace Example.UI.Views

open System.Globalization
open FSharp.ViewEngine
open Example.Components
open type Html
open type Datastar
open Model
open ViewData
open Controls
open Overlay

module internal EditTransaction =
    let render (query: Query) id =
        let page = ApplicationPage.EditTransaction id
        let editorId = "template-transaction-editor"
        let fieldId name = editorId + "-" + name
        let formId = elementId query (editorId + "-form")
        let pending = "_example_transaction_pending"
        let draft =
            match query.editorDraft with
            | Some (EditorDraft.Transaction draft) -> draft
            | _ ->
                let row = findTransaction query.records id
                { date = row.date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                  description = row.description; fromAccountId = string row.fromAccountId; toAccountId = string row.toAccountId
                  amount = row.amount.ToString("0.00", CultureInfo.InvariantCulture)
                  verification = if row.status = TransactionStatus.Verified then "verified" else "unverified" }

        let validation =
            match query.state with
            | "invalid-description" -> Some ("description", "Enter a description between 1 and 80 characters.")
            | "invalid-date" -> Some ("date", "Enter a valid date.")
            | "invalid-from-account" -> Some ("fromAccountId", "Choose an available source account.")
            | "invalid-to-account" -> Some ("toAccountId", "Choose an available destination account.")
            | "same-account" -> Some ("toAccountId", "Choose a different destination account.")
            | "invalid-amount" -> Some ("amount", "Enter an amount from $0.01 through $999,999,999.99, with no more than two decimal places.")
            | "invalid-verification" -> Some ("verification", "Choose a verification status.")
            | _ -> None

        let field name (label: string) (control: HtmlAttribute list -> HtmlElement) =
            let id = elementId query (fieldId name)
            let error = validation |> Option.filter (fst >> (=) name) |> Option.map snd
            let attributes =
                [ _id id; _name name; _required true
                  if error.IsSome then
                      _ariaInvalid true
                      _ariaDescribedby (id + "-validation") ]
            fveField {
                fveLabel { _for id; label }
                control attributes
                for message in Option.toList error do
                    fveFieldError { _id (id + "-validation"); message }
            }

        let input name label (kind: InputType) value (attributes: HtmlAttribute list) =
            field name label (fun common ->
                fveInput { yield! common; _type kind; _value value; yield! attributes })

        let select name label selected options =
            field name label (fun common ->
                fveSelect {
                    yield! common
                    _value selected
                    _nativeFallback true
                    fveSelectContent {
                        if not (options |> List.exists (fst >> (=) selected)) then
                            fveSelectItem { _value selected; _label "Unavailable value" }
                        for value, label in options do
                            fveSelectItem { _value value; _label label }
                    }
                })

        let accounts = query.records.accounts |> List.sortBy _.name |> List.map (fun row -> string row.id, row.name)
        let body =
            form {
                _id formId
                _method "post"
                _action (collectionHref query page)
                _ariaLabel (title query page)
                _dataIndicator (pending, ["root"])
                _dataOn ("submit", query.submitAction pending)
                _class "grid gap-5 [--fve-control-min-height:2.5rem] [--fve-control-font-size:1rem]"
                editorContextFields query

                if query.state = "session-full" then
                    notice query "template-transaction-storage" "Transaction not saved"
                        "This demo workspace has reached its edit limit. Restore the demo records to make more changes." Color.Error

                input "description" "Description" InputType.Text draft.description [ _maxlength "80" ]
                input "date" "Date" InputType.Date draft.date []
                select "fromAccountId" "From account" draft.fromAccountId accounts
                select "toAccountId" "To account" draft.toAccountId accounts
                input "amount" "Amount (USD)" InputType.Number draft.amount
                    [ _attr ("min", "0.01"); _attr ("max", "999999999.99"); _attr ("step", "0.01") ]
                select "verification" "Verification status" draft.verification [ "unverified", "Unverified"; "verified", "Verified" ]
            }

        let actions =
            fragment {
                cancelLink query page (elementId query (editorId + "-cancel"))
                formSubmit Color.Primary
                    [ _form formId; _dataAttr ("disabled", "$" + pending); _dataAttr ("aria-busy", $"${pending} ? 'true' : null") ]
                    "Save"
            }

        let focus = validation |> Option.map fst |> Option.defaultValue "description"
        editorDrawer query editorId (title query page) (fieldId focus) body actions
