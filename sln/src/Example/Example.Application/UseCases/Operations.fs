namespace Ledger

open System
open Domain

/// Application operations validate submissions and return immutable, browser-session record snapshots.
module Operations =
    type ValidateAccountRequest =
        { existingAccountId:int option; name:string; accountType:string; parentId:string
          currency:string; subtype:string; observedBalance:string }
    type ValidateAccountResponse = { existingAccountId:int option }
    [<RequireQualifiedAccess>]
    type ValidateAccountError = InvalidName | DuplicateName | InvalidType | InvalidDetails
    let validateAccount (records:Records) (request:ValidateAccountRequest) : Result<ValidateAccountResponse,ValidateAccountError> =
        let name = request.name.Trim()
        if name.Length<1 || name.Length>80 then Error ValidateAccountError.InvalidName
        elif records.accounts |> List.exists (fun account -> Some account.id<>request.existingAccountId && account.name.Equals(name,StringComparison.OrdinalIgnoreCase)) then Error ValidateAccountError.DuplicateName
        elif not (accountTypes |> List.exists (fun kind -> string kind=request.accountType)) then Error ValidateAccountError.InvalidType
        else
            let existing = records.accounts |> List.tryFind (fun row -> Some row.id = request.existingAccountId)
            let validAccount = request.existingAccountId.IsNone || (existing |> Option.exists (isRoot >> not))
            let excluded = existing |> Option.map (subtree records) |> Option.defaultValue []
            let validParent =
                records.accounts |> List.exists (fun parent ->
                    string parent.id = request.parentId && string parent.accountType = request.accountType
                    && not (excluded |> List.exists (fun row -> row.id = parent.id)))
            if validAccount && validParent && request.currency="USD" && request.subtype="Generic" && request.observedBalance="not-required" then
                Ok {existingAccountId=request.existingAccountId}
            else Error ValidateAccountError.InvalidDetails

    type UpdateTransactionRequest =
        { records:Records; id:int; date:string; description:string; fromAccountId:string; toAccountId:string
          amount:string; verification:string }
    type UpdateTransactionResponse = { records:Records }
    [<RequireQualifiedAccess>]
    type UpdateTransactionError = NotFound | InvalidDescription | InvalidDate | InvalidFromAccount | InvalidToAccount | SameAccount | InvalidAmount | InvalidVerification
    let updateTransaction (request:UpdateTransactionRequest) : Result<UpdateTransactionResponse,UpdateTransactionError> =
        let culture = Globalization.CultureInfo.InvariantCulture
        let findAccount value = request.records.accounts |> List.tryFind (fun account -> string account.id = value)
        let description = request.description.Trim()
        let date = DateOnly.TryParseExact(request.date, "yyyy-MM-dd", culture, Globalization.DateTimeStyles.None)
        let amount = Decimal.TryParse(request.amount, Globalization.NumberStyles.AllowDecimalPoint, culture)
        let verification =
            match request.verification with
            | "verified" -> Some TransactionStatus.Verified
            | "unverified" -> Some TransactionStatus.NeedsReview
            | _ -> None
        match request.records.transactions |> List.tryFind (fun row -> row.id = request.id) with
        | None -> Error UpdateTransactionError.NotFound
        | Some _ when description.Length < 1 || description.Length > 80 -> Error UpdateTransactionError.InvalidDescription
        | Some row ->
            match date, findAccount request.fromAccountId, findAccount request.toAccountId, amount, verification with
            | (false, _), _, _, _, _ -> Error UpdateTransactionError.InvalidDate
            | _, None, _, _, _ -> Error UpdateTransactionError.InvalidFromAccount
            | _, _, None, _, _ -> Error UpdateTransactionError.InvalidToAccount
            | _, Some source, Some destination, _, _ when source.id = destination.id -> Error UpdateTransactionError.SameAccount
            | _, _, _, (false, _), _ -> Error UpdateTransactionError.InvalidAmount
            | _, _, _, (_, amount), _ when amount <= 0M || amount > 999_999_999.99M || Decimal.Round(amount, 2) <> amount ->
                Error UpdateTransactionError.InvalidAmount
            | _, _, _, _, None -> Error UpdateTransactionError.InvalidVerification
            | (_, date), Some source, Some destination, (_, amount), Some status ->
                let edited = { row with date = date; description = description; fromAccountId = source.id
                                        toAccountId = destination.id; amount = amount; status = status }
                Ok { records = { request.records with transactions = request.records.transactions |> List.map (fun item -> if item.id = row.id then edited else item) } }

    [<RequireQualifiedAccess>]
    type SelectionResource = Accounts | Transactions
    type PrepareDeletionRequest = { records:Records; resource:SelectionResource; keys:string list }
    type PrepareDeletionResponse = { ids:int list; blockedIds:int list }
    [<RequireQualifiedAccess>]
    type PrepareDeletionError = EmptySelection | UnknownRecord
    let prepareDeletion (request:PrepareDeletionRequest) : Result<PrepareDeletionResponse,PrepareDeletionError> =
        let available =
            match request.resource with
            | SelectionResource.Accounts -> request.records.accounts |> List.map _.id
            | SelectionResource.Transactions -> request.records.transactions |> List.map _.id
        let keys = request.keys |> List.distinct
        let ids = keys |> List.choose (fun key -> available |> List.tryFind (fun id -> string id=key))
        if keys.IsEmpty then Error PrepareDeletionError.EmptySelection
        elif ids.Length<>keys.Length then Error PrepareDeletionError.UnknownRecord
        else
            Ok { ids=ids
                 blockedIds=if request.resource=SelectionResource.Accounts then ids |> List.filter (canDeleteAccount request.records >> not) else [] }

    type DeleteSelectionRequest = { records:Records; resource:SelectionResource; keys:string list }
    type DeleteSelectionResponse = { records:Records; count:int }
    [<RequireQualifiedAccess>]
    type DeleteSelectionError = EmptySelection | UnknownRecord | HasActivity
    let deleteSelection (request:DeleteSelectionRequest) : Result<DeleteSelectionResponse,DeleteSelectionError> =
        match prepareDeletion { records=request.records; resource=request.resource; keys=request.keys } with
        | Error PrepareDeletionError.EmptySelection -> Error DeleteSelectionError.EmptySelection
        | Error PrepareDeletionError.UnknownRecord -> Error DeleteSelectionError.UnknownRecord
        | Ok selected when not selected.blockedIds.IsEmpty -> Error DeleteSelectionError.HasActivity
        | Ok selected ->
            let ids = Set.ofList selected.ids
            let records =
                match request.resource with
                | SelectionResource.Accounts -> { request.records with accounts=request.records.accounts |> List.filter (fun row -> not (ids.Contains row.id)) }
                | SelectionResource.Transactions -> { request.records with transactions=request.records.transactions |> List.filter (fun row -> not (ids.Contains row.id)) }
            Ok { records=records; count=ids.Count }

    type ValidateOrganizationRequest = { name:string; currency:string }
    type ValidateOrganizationResponse = { accepted:bool }
    [<RequireQualifiedAccess>]
    type ValidateOrganizationError = InvalidName | InvalidCurrency
    let validateOrganization (request:ValidateOrganizationRequest) : Result<ValidateOrganizationResponse,ValidateOrganizationError> =
        if request.name.Trim().Length<1 || request.name.Trim().Length>80 then Error ValidateOrganizationError.InvalidName
        elif request.currency<>"USD" then Error ValidateOrganizationError.InvalidCurrency
        else Ok {accepted=true}

    type ValidateEnvironmentRequest = { environmentId:string; name:string }
    type ValidateEnvironmentResponse = { environmentId:string }
    [<RequireQualifiedAccess>]
    type ValidateEnvironmentError = NotFound | InvalidName
    let validateEnvironment (request:ValidateEnvironmentRequest) : Result<ValidateEnvironmentResponse,ValidateEnvironmentError> =
        if tryEnvironment request.environmentId |> Option.isNone then Error ValidateEnvironmentError.NotFound
        elif request.name.Trim().Length<1 || request.name.Trim().Length>80 then Error ValidateEnvironmentError.InvalidName
        else Ok {environmentId=request.environmentId}

    type ValidateProfileRequest = { name:string; email:string; timeZone:string; dailySummaryTime:string }
    type ValidateProfileResponse = { accepted:bool }
    [<RequireQualifiedAccess>]
    type ValidateProfileError = InvalidName | InvalidEmail | InvalidTimeZone | InvalidDailySummaryTime
    let validateProfile (request:ValidateProfileRequest) : Result<ValidateProfileResponse,ValidateProfileError> =
        let validEmail =
            match System.Net.Mail.MailAddress.TryCreate(request.email) with
            | true,address -> address.Address=request.email && address.Address.Contains('@')
            | _ -> false
        let validTime =
            match TimeOnly.TryParseExact(request.dailySummaryTime, "HH:mm", Globalization.CultureInfo.InvariantCulture, Globalization.DateTimeStyles.None) with
            | true, time -> time.Minute % 15 = 0
            | _ -> false
        if request.name.Trim().Length<1 || request.name.Trim().Length>80 then Error ValidateProfileError.InvalidName
        elif not validEmail then Error ValidateProfileError.InvalidEmail
        elif not (List.contains request.timeZone ["America/Chicago";"America/New_York";"UTC"]) then Error ValidateProfileError.InvalidTimeZone
        elif not validTime then Error ValidateProfileError.InvalidDailySummaryTime
        else Ok {accepted=true}
