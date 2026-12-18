namespace Docs.ComponentPages.Input

open System
open System.Text.Json
open System.Threading
open System.Threading.Tasks
open Docs.Common
open FSharp.ViewEngine
open Giraffe
open Microsoft.AspNetCore.Http
open Docs.ComponentPages.Input.View

module Handler =
    type AddressSearchRequest =
        { query: string
          session: Guid option }

    type AddressSelectionRequest =
        { place: string
          session: Guid }

    let addressRoutes (origin:string)
        (lookup:string -> string -> CancellationToken -> Task<(string * string) list option>)
        (details:string -> string -> CancellationToken -> Task<{| street:string; city:string; state:string; zip:string |} option>) =

        let bindAddress (handle: 'request -> HttpHandler) : HttpHandler =
            fun next ctx -> task {
                let req = ctx.Request
                ctx.Response.Headers.CacheControl <- "no-store"
                if not (req.HasJsonContentType()) || req.ContentLength.GetValueOrDefault(4097L) > 4096L then
                    return! RequestErrors.BAD_REQUEST "Expected a small JSON request." next ctx
                elif req.Headers.Origin.ToString() <> origin then
                    return! RequestErrors.FORBIDDEN "Same-origin requests only." next ctx
                else
                    let! request = task {
                        try
                            return! req.ReadFromJsonAsync<'request option>(ctx.RequestAborted).AsTask()
                        with :? JsonException -> return None
                    }
                    match request with
                    | Some value -> return! handle value next ctx
                    | None -> return! RequestErrors.BAD_REQUEST "Invalid address request." next ctx
            }

        let searchAddresses (request:AddressSearchRequest) : HttpHandler =
            fun next ctx -> task {
                let session = request.session |> Option.defaultWith Guid.NewGuid
                let query = request.query
                if session = Guid.Empty || isNull query || query.Trim().Length < 3 || query.Length > 160 then
                    return! RequestErrors.BAD_REQUEST "Invalid address search." next ctx
                else
                    let! results = lookup (string session) query ctx.RequestAborted
                    return! htmlString (addressResults session query results |> Render.toString) next ctx
            }

        let selectAddress (request:AddressSelectionRequest) : HttpHandler =
            fun next ctx -> task {
                let place = request.place
                let validChar c = Char.IsAsciiLetterOrDigit c || c = '-' || c = '_'
                if request.session = Guid.Empty || String.IsNullOrEmpty place || place.Length > 256 || not (Seq.forall validChar place) then
                    return! RequestErrors.BAD_REQUEST "Invalid address selection." next ctx
                else
                    let! result = details (string request.session) place ctx.RequestAborted
                    let response =
                        match result with
                        | Some address ->
                            googleAddress address.street address.city address.state address.zip "Address filled. Check the details."
                        | None -> addressStatus "Enter the remaining address manually."
                    return! htmlString (Render.toString response) next ctx
            }

        POST >=> choose [
            route "/components/input/places" >=> bindAddress searchAddresses
            route "/components/input/place" >=> bindAddress selectAddress
        ]

    let post : HttpHandler =
        fun next ctx ->
            let origin = Env.variableOrDefault "DOCS_PUBLIC_ORIGIN" (ctx.Request.Scheme + "://" + ctx.Request.Host.Value)
            addressRoutes origin Places.lookup Places.details next ctx
