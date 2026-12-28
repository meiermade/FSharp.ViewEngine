namespace Example.Specification.SpecificationPages

open System
open FSharp.ViewEngine
open Example.Components
open Example.UI.Views
open Example.Specification.Web
open type Html
open Model
open Workflow

module internal ViewTransactions =
    let workflow: Workflow =
        { key = "transactions/view-transactions"
          label = "View transactions"
          description = "Find dated activity by account, verification status and search, then confirm deletion of selected transactions."
          states =
            [ state "default" "All transactions" ApplicationPage.Transactions []
              state "review" "Needs review" ApplicationPage.Transactions [ "status", "unverified" ]
              state
                  "account"
                  "Operating checking"
                  ApplicationPage.Transactions
                  [ "account", "101" ]
              state
                  "combined"
                  "Account and verification"
                  ApplicationPage.Transactions
                  [ "account", "101"; "status", "verified" ]
              state "sorted" "Date, then highest amount" ApplicationPage.Transactions [ "sort", "date-asc,amount-desc" ]
              state "selected" "Rows selected" ApplicationPage.Transactions [ "state", "selected" ]
              state "empty" "No matches" ApplicationPage.Transactions [ "search", "No matching transaction" ] ]
          sequence =
            selectionSequence
                "/examples/application/transactions"
                "matching transactions or empty state"
                "Transactions"
                "transactionIds"
          requirements = [] }
