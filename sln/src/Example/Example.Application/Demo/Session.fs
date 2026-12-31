namespace Example.Application.Web.Demo

open System
open System.Security.Cryptography
open System.Text
open System.Text.Json
open Microsoft.AspNetCore.DataProtection
open Microsoft.AspNetCore.Http
open Example.Application.Web
open Example.Application.Web.Common
open Ledger.Domain
open Ledger.Operations
open Example.UI.Views.Model

/// Protected workspace session state contains changes to fixture records and one consumable action result.
module internal Session =
    let private protector (services: ServerServices) workspace = services.sessionProtection.CreateProtector("fve-ledger-demo-v1:" + workspaceQuery workspace)
    let private cookieName (services: ServerServices) workspace =
        let scope = services.sessionPath + ":" + workspaceQuery workspace
        "fve-ledger-" + (SHA256.HashData(Encoding.UTF8.GetBytes scope) |> Convert.ToHexString).Substring(0, 20)
    let private options (services: ServerServices) (context: HttpContext) =
        CookieOptions(Path = string context.Request.PathBase + services.sessionPath, HttpOnly = true,
                      SameSite = SameSiteMode.Lax, Secure = context.Request.IsHttps, IsEssential = true)
    let private resourceName = function SelectionResource.Accounts -> "accounts" | SelectionResource.Transactions -> "transactions"
    let private notification resource state count =
        { id = Guid.NewGuid().ToString("N"); resource = resourceName resource; state = state; count = count }

    let private read services (context: HttpContext) workspace =
        let value = context.Request.Cookies[cookieName services workspace]
        if String.IsNullOrEmpty value || value.Length > 4096 then initialRecords, None
        else
            try
                use document = JsonDocument.Parse((protector services workspace).Unprotect value)
                let root = document.RootElement
                let ids name = root.GetProperty(name: string).EnumerateArray() |> Seq.map (fun item -> item.GetInt32()) |> Set.ofSeq
                let removedAccounts, removedTransactions = ids "accountIds", ids "transactionIds"
                let edits =
                    match root.TryGetProperty "edits" with
                    | true, edits ->
                        edits.EnumerateArray()
                        |> Seq.map (fun item ->
                            let row: Transaction =
                                { id = item.GetProperty("id").GetInt32()
                                  description = item.GetProperty("description").GetString()
                                  date = item.GetProperty("date").Deserialize<DateOnly>()
                                  fromAccountId = item.GetProperty("from").GetInt32()
                                  toAccountId = item.GetProperty("to").GetInt32()
                                  amount = item.GetProperty("amount").GetDecimal()
                                  status = if item.GetProperty("verified").GetBoolean() then TransactionStatus.Verified else TransactionStatus.NeedsReview }
                            row.id, row)
                        |> Map.ofSeq
                    | _ -> Map.empty
                let records =
                    { accounts = accounts |> List.filter (fun row -> not (removedAccounts.Contains row.id))
                      transactions =
                        transactions
                        |> List.filter (fun row -> not (removedTransactions.Contains row.id))
                        |> List.map (fun row -> Map.tryFind row.id edits |> Option.defaultValue row) }
                let id = root.GetProperty("eventId").GetString()
                let pending =
                    if String.IsNullOrEmpty id then None
                    else Some { id = id; resource = root.GetProperty("resource").GetString()
                                state = root.GetProperty("state").GetString(); count = root.GetProperty("count").GetInt32() }
                records, pending
            with
            | :? CryptographicException
            | :? FormatException
            | :? JsonException
            | :? InvalidOperationException
            | :? Collections.Generic.KeyNotFoundException -> initialRecords, None

    let private encode services workspace (records: Records) (pending: CollectionNotification option) =
        let stored =
            {| accountIds = accounts |> List.filter (fun row -> not (records.accounts |> List.exists (fun item -> item.id = row.id))) |> List.map _.id |> List.toArray
               transactionIds = transactions |> List.filter (fun row -> not (records.transactions |> List.exists (fun item -> item.id = row.id))) |> List.map _.id |> List.toArray
               edits =
                   [| for row in records.transactions do
                          if not (List.contains row transactions) then
                              yield
                                  {| id = row.id; date = row.date; description = row.description
                                     ``from`` = row.fromAccountId; ``to`` = row.toAccountId
                                     amount = row.amount; verified = (row.status = TransactionStatus.Verified) |} |]
               eventId = pending |> Option.map _.id |> Option.defaultValue ""
               resource = pending |> Option.map _.resource |> Option.defaultValue ""
               state = pending |> Option.map _.state |> Option.defaultValue ""
               count = pending |> Option.map _.count |> Option.defaultValue 0 |}
        (protector services workspace).Protect(JsonSerializer.Serialize stored)

    let private append services (context: HttpContext) workspace value =
        context.Response.Cookies.Append(cookieName services workspace, value, options services context)

    let private write services (context: HttpContext) workspace records (pending: CollectionNotification option) =
        if records = initialRecords && pending.IsNone then
            context.Response.Cookies.Delete(cookieName services workspace, options services context)
        else
            append services context workspace (encode services workspace records pending)

    let trySaveEdit services context workspace records =
        let _, pending = read services context workspace
        let value = encode services workspace records pending
        // Leave room for cookie attributes and any later deletion IDs or notification.
        if value.Length > 3500 then false
        else
            append services context workspace value
            true

    let records services context workspace = read services context workspace |> fst

    let apply services context (query: Query) =
        { query with records = records services context query.workspaceSelection |> Projection.records }

    // Consume only in the resulting product collection GET, not its surrounding Specification document.
    let takeNotification services context (query: Query) resource =
        let records, pending = read services context query.workspaceSelection
        match pending with
        | Some item when item.resource = resourceName resource ->
            write services context query.workspaceSelection records None
            { query with notification = Some item }
        | _ -> query

    let private finish services context workspace resource state count records =
        let item = notification resource state count
        write services context workspace records (if View.isDatastar context then None else Some item)
        Projection.records records, Some item

    let notify services context (query: Query) resource state =
        finish services context query.workspaceSelection resource state 0 (records services context query.workspaceSelection)

    let save services context workspace resource (result: DeleteSelectionResponse) =
        finish services context workspace resource "selection-deleted" result.count result.records

    let reset services context workspace resource =
        finish services context workspace resource "selection-reset" 0 initialRecords
