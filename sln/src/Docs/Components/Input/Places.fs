module Docs.ComponentPages.Input.Places

open System
open System.Net.Http
open System.Net.Http.Headers
open System.Net.Http.Json
open System.Text.Json.Nodes
open System.Threading
open System.Threading.RateLimiting
open Docs.Common
open Google.Apis.Auth.OAuth2

let private client = new HttpClient(BaseAddress = Uri "https://places.googleapis.com/v1/")
let private credentials = lazy (GoogleCredential.GetApplicationDefaultAsync())
let private limit count window =
    new FixedWindowRateLimiter(FixedWindowRateLimiterOptions(PermitLimit = count, Window = window, QueueLimit = 0))
let private minute = limit 30 (TimeSpan.FromMinutes 1.)
let private day = limit 500 (TimeSpan.FromDays 1.)

let private request method' (path:string) (mask:string) (payload:obj) parse (token:CancellationToken) = task {
    use burst = minute.AttemptAcquire()
    use budget = if burst.IsAcquired then day.AttemptAcquire() else null
    if not burst.IsAcquired || not budget.IsAcquired then return None
    else
        use deadline = CancellationTokenSource.CreateLinkedTokenSource token
        deadline.CancelAfter(TimeSpan.FromSeconds 5.)
        let ct = deadline.Token
        try
            let! adc = credentials.Value.WaitAsync(ct)
            let access = adc.CreateScoped("https://www.googleapis.com/auth/cloud-platform") :> ITokenAccess
            let! bearer = access.GetAccessTokenForRequestAsync(null, ct)
            use message = new HttpRequestMessage(method', path)
            message.Headers.Authorization <- AuthenticationHeaderValue("Bearer", bearer)
            message.Headers.Add("X-Goog-User-Project", Env.variableOrDefault "GOOGLE_MAPS_QUOTA_PROJECT" "meiermade-fsharpviewengine")
            message.Headers.Add("X-Goog-FieldMask", mask)
            if not (isNull payload) then message.Content <- JsonContent.Create(payload)
            use! response = client.SendAsync(message, ct)
            if not response.IsSuccessStatusCode then
                Serilog.Log.Warning("Places {Method} returned {Status}", method'.Method, int response.StatusCode)
                return None
            else
                let! body = response.Content.ReadFromJsonAsync<JsonNode>(ct)
                return Some (parse body)
        with ex when not token.IsCancellationRequested ->
            Serilog.Log.Warning("Places {Method} failed: {Failure}", method'.Method, ex.GetType().Name)
            return None
}

let predictions (body:JsonNode) =
    match body["suggestions"] with
    | :? JsonArray as items ->
        [ for item in items |> Seq.truncate 5 do
            let place = item["placePrediction"]
            if not (isNull place) then yield string place["placeId"], string (place["text"]["text"]) ]
    | _ -> []

let lookup (session:string) (query:string) =
    let payload = {| input = query; sessionToken = session; includedRegionCodes = [| "us" |]; languageCode = "en" |}
    request HttpMethod.Post "./places:autocomplete" "suggestions.placePrediction.placeId,suggestions.placePrediction.text.text" payload predictions

let postal (body:JsonNode) =
    let address = body["postalAddress"]
    if string address["regionCode"] <> "US" then invalidOp "Expected a US postal address."
    {| street = string (address["addressLines"][0]); city = string address["locality"]
       state = string address["administrativeArea"]; zip = string address["postalCode"] |}

let details (session:string) placeId =
    request HttpMethod.Get ("places/" + Uri.EscapeDataString(placeId:string) + "?languageCode=en&sessionToken=" + session) "postalAddress" null postal
