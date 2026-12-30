module Example.Application.Web.Demo.Actions.Transactions

open Microsoft.AspNetCore.Http
open Example.Application.Web
open Example.Application.Web.Common
open Example.Application.Web.Demo
open Example.UI.Views.Model
open Example.UI.Views.ViewData
open Ledger.Operations

let submit services context (query: Query) page (form: IFormCollection) =
    match page with
    | ApplicationPage.Transactions -> Collection.submit services context query SelectionResource.Transactions "transactionIds" form
    | ApplicationPage.EditTransaction id ->
        let value name = form[name].ToString()
        let draft: TransactionDraft =
            { date = value "date"; description = value "description"; fromAccountId = value "fromAccountId"
              toAccountId = value "toAccountId"; amount = value "amount"; verification = value "verification" }
        let invalid state = Some { Submission.result state with draft = Some(EditorDraft.Transaction draft) }
        match updateTransaction
            { records = Session.records services context query.workspaceSelection; id = id; date = draft.date
              description = draft.description; fromAccountId = draft.fromAccountId; toAccountId = draft.toAccountId
              amount = draft.amount; verification = draft.verification } with
        | Ok result when Session.trySaveEdit services context query.workspaceSelection result.records ->
            Some { Submission.result "validated" with updated = Some (Projection.records result.records, None) }
        | Ok _ -> invalid "session-full"
        | Error UpdateTransactionError.NotFound -> None
        | Error UpdateTransactionError.InvalidDescription -> invalid "invalid-description"
        | Error UpdateTransactionError.InvalidDate -> invalid "invalid-date"
        | Error UpdateTransactionError.InvalidFromAccount -> invalid "invalid-from-account"
        | Error UpdateTransactionError.InvalidToAccount -> invalid "invalid-to-account"
        | Error UpdateTransactionError.SameAccount -> invalid "same-account"
        | Error UpdateTransactionError.InvalidAmount -> invalid "invalid-amount"
        | Error UpdateTransactionError.InvalidVerification -> invalid "invalid-verification"
    | ApplicationPage.DeleteTransaction id when form["action"].ToString().Trim() = "delete" ->
        let result = Collection.delete services context query SelectionResource.Transactions [string id]
        Some { result with destination = if result.state = "selection-deleted" then Some ApplicationPage.Transactions else None }
    | _ -> None
