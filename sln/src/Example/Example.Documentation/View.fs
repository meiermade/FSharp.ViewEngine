namespace Example.Documentation

open System.Text.Json
open FSharp.ViewEngine
open Example.Components
open Example.UI.Views
open System.Globalization
open type Html
open Model
open Ledger.Domain

/// Consumer-authored API reference: resource navigation, readable contracts and cURL alongside JSON.
module View =
    let private jsonOptions = JsonSerializerOptions(WriteIndented = true)

    let private accountPayload (account: Account) =
        JsonSerializer.Serialize(
            {| id = account.id; name = account.name; accountType = string account.accountType
               parentId = Option.toNullable account.parentId; currency = account.currency
               balance = balance initialRecords account; totalBalance = totalBalance initialRecords account |}, jsonOptions)

    let private transactionPayload (transaction: Transaction) =
        JsonSerializer.Serialize(
            {| id = transaction.id; date = transaction.date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
               description = transaction.description; fromAccountId = transaction.fromAccountId; toAccountId = transaction.toAccountId
               amount = transaction.amount; status = string transaction.status |}, jsonOptions)
    let home = "/examples/documentation"
    let private href page = home + "/" + page

    let private accountsNav =
        [ href "list-accounts", "List accounts"
          href "create-account", "Create account"
          href "update-account", "Update account"
          href "delete-account", "Delete account" ]

    let private transactionsNav =
        [ href "list-transactions", "List transactions"
          href "get-transaction", "Get transaction"
          href "delete-transaction", "Delete transaction" ]

    let private resources = [ "Accounts", href "accounts", accountsNav; "Transactions", href "transactions", transactionsNav ]
    let private groups =
        [ "", [ home, "Overview" ]
          for label, landing, links in resources do label, (landing,label) :: links ]
    let navigation = groups |> List.collect snd

    let title =
        function
        | "accounts" -> "Accounts overview"
        | "transactions" -> "Transactions overview"
        | "list-accounts" -> "List accounts"
        | "create-account" -> "Create account"
        | "update-account" -> "Update account"
        | "delete-account" -> "Delete account"
        | "list-transactions" -> "List transactions"
        | "get-transaction" -> "Get transaction"
        | "delete-transaction" -> "Delete transaction"
        | _ -> "Geldos Docs"

    let private pretty (source: string) =
        use document = JsonDocument.Parse source
        JsonSerializer.Serialize(document.RootElement, JsonSerializerOptions(WriteIndented = true))

    let private parameters (rows: (string * string * string) list) =
        dl {
            _class "divide-y divide-[var(--fve-border)]"

            for name, kind, description in rows do
                div {
                    _class "py-5 first:pt-0"

                    dt {
                        _class "flex flex-wrap items-baseline gap-2"

                        code {
                            _class "font-mono text-sm font-semibold"
                            name
                        }

                        span {
                            _class "text-xs text-[var(--fve-muted-text)]"
                            kind
                        }
                    }

                    dd {
                        _class "mt-2 text-base leading-7 text-[var(--fve-muted-text)]"
                        description
                    }
                }
        }

    let private methodPath (method': string) (path: string) =
        div {
            _class "flex min-w-0 flex-wrap items-center gap-3"

            fveBadge {
                _color (
                    if method' = "DELETE" then Color.Error
                    elif method' = "GET" then Color.Success
                    else Color.Info
                )

                _variant BadgeVariant.Soft
                method'
            }

            code {
                _class "break-all font-mono text-sm"
                path
            }
        }

    let private pageHeading page =
        h1 {
            _class "m-0 text-2xl leading-8 font-semibold tracking-tight [overflow-wrap:anywhere]"
            title page
        }

    let private split (narrative: HtmlElement) (examples: HtmlElement) =
        div {
            _class "grid min-w-0 xl:grid-cols-2"

            article {
                _class "min-w-0 px-4 py-4 sm:px-6 lg:px-8"

                div {
                    _class "mx-auto grid max-w-2xl gap-8"
                    narrative
                }
            }

            aside {
                _ariaLabel "Request and response examples"

                _class (
                    (Layout.theme
                     |> ComponentsTheme.withDensity Density.Compact
                     |> ComponentsTheme.withControlSize Size.Small
                     |> ComponentsTheme.className)
                    + " min-w-0 border-t border-[var(--fve-border)] bg-[var(--fve-background)] px-4 py-8 text-[var(--fve-text)] [--fve-docs-code-surface:var(--fve-surface-subtle)] sm:px-6 lg:px-8 xl:border-t-0 xl:border-l xl:py-10"
                )

                div {
                    _class "mx-auto grid max-w-2xl gap-8"
                    examples
                }
            }
        }

    let private operation
        page
        method'
        path
        (description: string)
        (request: string)
        requestFields
        (returns: string)
        (responses: (string * string * string) list)
        =
        let narrative =
            div {
                _class "grid gap-8"

                header {
                    _class "grid gap-4"

                    div {
                        _class "grid gap-2"
                        pageHeading page
                        methodPath method' path
                    }

                    p {
                        _class "text-base leading-7 text-[var(--fve-muted-text)]"
                        description
                    }
                }

                Layout.section
                    "Parameters"
                    (if List.isEmpty requestFields then
                         p {
                             _class "text-base text-[var(--fve-muted-text)]"
                             "No parameters."
                         }
                     else
                         parameters requestFields)

                Layout.section
                    "Returns"
                    (p {
                        _class "text-base leading-7 text-[var(--fve-muted-text)]"
                        returns
                    })

                Layout.section
                    "Response codes"
                    (dl {
                        _class "grid gap-4"

                        for status, description, _ in responses do
                            div {
                                _class "grid grid-cols-[3rem_1fr] gap-3"

                                dt {
                                    _class "font-mono text-sm font-semibold"
                                    status
                                }

                                dd {
                                    _class "text-base leading-6 text-[var(--fve-muted-text)]"
                                    description
                                }
                            }
                    })

                p {
                    _class "border-t border-[var(--fve-border)] pt-5 text-sm leading-6 text-[var(--fve-muted-text)]"
                    "Set "
                    code { "$API_ORIGIN" }
                    " to your backend's origin before using the requests."
                }
            }

        let examples =
            div {
                _class "grid gap-8"

                section {
                    _ariaLabel "cURL request"
                    _class "grid gap-4"

                    div {
                        _class "flex items-center justify-between gap-3"

                        h2 {
                            _class "text-sm font-semibold"
                            "Request"
                        }

                        span {
                            _class "rounded-md bg-[var(--fve-surface-subtle)] px-2 py-1 font-mono text-xs"
                            "cURL"
                        }
                    }

                    fveCodeBlock {
                        _language "shell"
                        request
                    }
                }

                section {
                    _ariaLabel "JSON response"
                    _class "grid gap-4"

                    h2 {
                        _class "text-sm font-semibold"
                        "Response"
                    }

                    fveTabs {
                        _id "template-api-responses"
                        _ariaLabel "Response status"

                        yield!
                            (responses
                             |> List.map (fun (status, description, body) ->
                                 fveTabsItem {
                                     _value status
                                     fveTabsTrigger { status }

                                     div {
                                         _class "grid gap-4"

                                         p {
                                             _class "text-sm leading-6 text-[var(--fve-muted-text)]"
                                             description
                                         }

                                         if body <> "" then
                                             fveCodeBlock {
                                                 _language "json"
                                                 pretty body
                                             }
                                         else
                                             p {
                                                 _class
                                                     "rounded-xl border border-[var(--fve-border)] p-4 font-mono text-sm"

                                                 "No response body."
                                             }
                                     }
                                 }))
                    }
                }
            }

        split narrative examples

    let private resourceOverview page (description: string list) relatedName relatedPage links objectName (payload: string) =
        split
            (div {
                _class "grid gap-8"

                header {
                    _class "grid gap-4"
                    pageHeading page

                    for paragraph in description do
                        p {
                            _class "text-base leading-7 text-[var(--fve-muted-text)]"
                            paragraph
                        }
                }

                Layout.section "Endpoints" (ul {
                    _class "grid gap-2"
                    for url, label in links do
                        li { Layout.inlineLink url label }
                })

                Layout.section "Related resources" (Layout.inlineLink (href relatedPage) relatedName)
            })
            (Layout.section objectName (fveCodeBlock { _language "json"; payload }))

    let renderWithActions (actions: HtmlElement list) page =
        let account = accounts.Head
        let transaction = transactions.Head

        let nameFields =
            [ "name", "string · required", "Unique without regard to case. Must contain 1–80 characters."
              "parentId", "integer · required", "An existing account outside the account’s own branch. The account inherits its parent’s type." ]

        let validation =
            "{\"error\":\"validation_failed\",\"fields\":{\"name\":\"Enter a unique account name of 1–80 characters.\"}}"

        let missing =
            "{\"error\":\"not_found\",\"message\":\"The resource does not exist.\"}"

        let collection payload records =
            "[" + (records |> List.map payload |> String.concat ",") + "]"

        let content =
            match page with
            | "accounts" ->
                resourceOverview page
                    [ "Accounts classify financial activity in a ledger. Each account has a type, a currency, and an optional parent account. A parent groups related accounts for reporting."
                      "The balance is the activity recorded directly against the account. The total balance includes its own balance and the balances of all its descendants." ]
                    "Transactions" "transactions" accountsNav "Example account" (accountPayload account)
            | "transactions" ->
                resourceOverview page
                    [ "A transaction records a dated movement of money from one account to another. The source and destination account IDs identify the two sides, and the amount is a positive value in USD."
                      "The verification status tells you whether the transaction has been confirmed. Use the account filter on the list endpoint to find transactions involving an account on either side." ]
                    "Accounts" "accounts" transactionsNav "Example transaction" (transactionPayload transaction)
            | "list-accounts" ->
                operation
                    page
                    "GET"
                    "/api/accounts"
                    "Returns the account collection. Filter by account type to inspect one part of the ledger's financial classification."
                    "curl \"$API_ORIGIN/api/accounts?accountType=Asset\""
                    [ "accountType",
                      "enum · query · optional",
                      "Restricts results to Asset, Liability, Equity, Revenue or Expense. Equity includes Placeholder. Omit to return all accounts." ]
                    "An array of account objects. Each includes its identity, parent (null for roots), type, currency, direct balance and subtree total."
                    [ "200",
                      "Account collection",
                      collection
                          accountPayload
                          (accounts |> List.filter (fun row -> row.accountType = AccountType.Asset)) ]
            | "create-account" ->
                let created =
                    { id = 106
                      name = "Reserve fund"
                      parentId = Some 1
                      accountType = AccountType.Asset
                      currency = "USD"
                      openingBalance = 0M }

                operation
                    page
                    "POST"
                    "/api/accounts"
                    "Creates an account with a unique name and its parent’s type. The new account starts with a zero balance in USD."
                    "curl -X POST \"$API_ORIGIN/api/accounts\" \\\n  -H 'Content-Type: application/json' \\\n  -d '{\"name\":\"Reserve fund\",\"parentId\":1}'"
                    nameFields
                    "The created account object. The Location response header identifies /api/accounts/106. Invalid fields and duplicate names do not create a record."
                    [ "201", "Created account · Location: /api/accounts/106", accountPayload created
                      "400", "Invalid account fields", validation
                      "409", "Duplicate account name", "{\"error\":\"account_name_exists\"}" ]
            | "update-account" ->
                operation
                    page
                    "PATCH"
                    "/api/accounts/101"
                    "Updates a non-root account’s name and parent. Its type follows the parent. Its ID and direct balance remain unchanged."
                    "curl -X PATCH \"$API_ORIGIN/api/accounts/101\" \\\n  -H 'Content-Type: application/json' \\\n  -d '{\"name\":\"Main operating account\",\"parentId\":7}'"
                    (("id", "integer · path · required", "The identifier of an existing account.")
                     :: nameFields)
                    "The updated account object, or a field-validation, missing-resource or duplicate-name error."
                    [ "200",
                      "Updated account",
                      accountPayload
                          { account with
                              name = "Main operating account" }
                      "400", "Invalid fields", validation
                      "404", "Unknown account", missing
                      "409", "Duplicate name", "{\"error\":\"account_name_exists\"}" ]
            | "delete-account" ->
                operation
                    page
                    "DELETE"
                    "/api/accounts/105"
                    "Deletes an unused non-root account with no children, a zero balance and no transactions."
                    "curl -X DELETE \"$API_ORIGIN/api/accounts/105\""
                    [ "id",
                      "integer · path · required",
                      "The identifier of an existing account. Unassigned expense (105) is eligible for deletion." ]
                    "No response body on success. An unknown ID returns 404; an account with financial dependencies returns 409."
                    [ "204", "Account deleted. No response body.", ""
                      "404", "Unknown account", missing
                      "409",
                      "Account has transactions or a non-zero balance",
                      "{\"error\":\"account_has_dependencies\"}" ]
            | "list-transactions" ->
                operation
                    page
                    "GET"
                    "/api/transactions"
                    "Returns dated financial activity. Optionally narrow the collection to one account to reconcile its balance and inspect verification state."
                    "curl \"$API_ORIGIN/api/transactions?accountId=101\""
                    [ "accountId",
                      "integer · query · optional",
                      "Restricts results to transactions for an existing account. Omit to return all transactions." ]
                    "An array of transactions with a date, positive USD transfer amount, source and destination account IDs, and verification status."
                    [ "200",
                      "Transactions for the requested account",
                      collection transactionPayload (transactions |> List.filter (involves (Set.singleton 101))) ]
            | "delete-transaction" ->
                operation
                    page
                    "DELETE"
                    "/api/transactions/203"
                    "Deletes an existing transaction after confirmation, regardless of verification status."
                    "curl -X DELETE \"$API_ORIGIN/api/transactions/203\""
                    [ "id", "integer · path · required", "The identifier of the transaction to delete." ]
                    "No response body on success. An unknown transaction returns 404."
                    [ "204", "Transaction deleted. No response body.", ""
                      "404", "Unknown transaction", missing ]
            | "get-transaction" ->
                operation
                    page
                    "GET"
                    "/api/transactions/201"
                    "Retrieves one transaction by its stable identifier, including its associated account and verification state."
                    "curl \"$API_ORIGIN/api/transactions/201\""
                    [ "id", "integer · path · required", "The identifier of an existing transaction." ]
                    "The matching transaction object, or a not-found error. Dates use YYYY-MM-DD and transfer amounts are positive decimal USD values."
                    [ "200", "Transaction details", transactionPayload transaction
                      "404", "Unknown transaction", missing ]
            | _ ->
                split
                    (div {
                        _class "grid gap-8"

                        header {
                            _class "grid gap-4"
                            pageHeading page

                            p {
                                _class "text-base leading-7 text-[var(--fve-muted-text)]"
                                "Accounts and transactions over JSON. Explore resource definitions, request parameters and response states alongside copyable cURL examples."
                            }
                        }

                        Layout.section
                            "Getting started"
                            (div {
                                _class "grid gap-4 text-base leading-7 text-[var(--fve-muted-text)]"

                                p {
                                    "These pages describe an API you can implement using the same financial model as the Application and Specification."
                                }

                                p {
                                    "Set "
                                    code { "$API_ORIGIN" }
                                    " to your backend's origin before using the requests."
                                }
                            })

                        Layout.section
                            "Resources"
                            (div {
                                _class "grid gap-5"

                                for resource, description, url in
                                    [ "Accounts",
                                      "Financial classification, reporting currency and derived balances.",
                                      href "accounts"
                                      "Transactions",
                                      "Dated transfers, linked accounts and verification state.",
                                      href "transactions" ] do
                                    div {
                                        Layout.inlineLink url resource

                                        p {
                                            _class "px-3 text-base leading-7 text-[var(--fve-muted-text)]"
                                            description
                                        }
                                    }
                            })

                        Layout.section
                            "Conventions"
                            (parameters
                                [ "Content-Type",
                                  "application/json",
                                  "Requests and responses use JSON. Resource identifiers are integers."
                                  "Dates and amounts",
                                  "date-only · decimal",
                                  "Transaction dates use YYYY-MM-DD. All transfer amounts and account balances are USD."
                                  "Errors",
                                  "JSON object",
                                  "Field validation uses 400; unknown resources use 404; duplicate names and deletion dependencies use 409." ])
                    })
                    (div {
                        _class "grid gap-8"

                        Layout.section
                            "Your first request · cURL"
                            (div {
                                _class "grid gap-4"
                                methodPath "GET" "/api/accounts"

                                fveCodeBlock {
                                    _language "shell"
                                    "curl \"$API_ORIGIN/api/accounts\""
                                }
                            })

                        Layout.section
                            "Example response"
                            (fveCodeBlock {
                                _language "json"
                                pretty (collection accountPayload accounts)
                            })

                        Layout.section
                            "Account object"
                            (fveCodeBlock {
                                _language "json"
                                accountPayload account
                            })
                    })

        let current = if page = "" then home else href page
        let resource =
            resources |> List.tryPick (fun (label, landing, links) ->
                if current = landing || List.exists (fst >> (=) current) links then Some (landing,label) else None)
        let sections =
            [ fveTreeLinkItem { _href home; "Overview" }
              for label, landing, links in resources do
                  fveTreeBranch {
                      _expanded true
                      fveTreeLinkItem { _href landing; label }
                      fveTreeBranchContent {
                          for url, title in links do fveTreeLinkItem { _href url; title }
                      }
                  } ]

        Layout.shellWithNavigation
            "Geldos Docs"
            current
            sections
            home
            resource
            (title page)
            (fragment {
                Layout.documentationSearch "Search documentation" groups
                yield! actions
            })
            content

    let render page = renderWithActions [] page
