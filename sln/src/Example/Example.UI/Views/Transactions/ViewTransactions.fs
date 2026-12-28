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
open Collection
open TransactionTable

module internal ViewTransactions =
    let transactionsPage (query: Query) =
        let rules = sortRules "transactions" query.sort

        let filters = filterValues query.account
        let accountIds =
            query.records.accounts
            |> List.filter (fun account -> List.contains (string account.id) filters)
            |> List.collect (subtree query.records)
            |> List.map _.id |> Set.ofList
        let parseDate (value: string) =
            match DateOnly.TryParseExact(value, "yyyy-MM-dd", Globalization.CultureInfo.InvariantCulture, Globalization.DateTimeStyles.None) with
            | true, date -> Some date
            | _ -> None
        let startDate, endDate = parseDate query.startDate, parseDate query.endDate
        let rows =
            query.records.transactions
            |> List.filter (fun transaction ->
                transaction.description.Contains(query.search, StringComparison.OrdinalIgnoreCase)
                && filterMatches
                    query.status
                    (if transaction.status = TransactionStatus.Verified then
                         "verified"
                     else
                         "unverified")
                && (filters.IsEmpty || involves accountIds transaction)
                && (startDate |> Option.forall (fun date -> transaction.date >= date))
                && (endDate |> Option.forall (fun date -> transaction.date <= date)))
            |> ordered rules (fun key (a:Transaction) b ->
                match key with
                | "amount" -> compare a.amount b.amount
                | "description" -> compare a.description b.description
                | _ -> compare a.date b.date) (fun a b -> compare (b.date,b.id) (a.date,a.id))

        let filters =
            [ { name = "status"
                label = "Verification"
                value = query.status
                options = [ "verified", "Verified"; "unverified", "Unverified" ] }
              { name = "account"
                label = "Account"
                value = query.account
                options = query.records.accounts |> List.map (fun account -> string account.id, account.name) } ]

        let content =
            if rows.IsEmpty then
                fveEmptyState {
                    _label "No matching transactions"
                    _description "Adjust the search, account, or verification filter."
                }
            else
                transactionTable query "Transactions" rows None

        collection query "transactions" filters rows.Length content
