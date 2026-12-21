module Example.Ecommerce.Handler

open System
open System.Text.Json
open System.Security.Cryptography
open Microsoft.AspNetCore.DataProtection
open Microsoft.AspNetCore.Http
open Giraffe
open Microsoft.Extensions.DependencyInjection
open StarFederation.Datastar
open StarFederation.Datastar.DependencyInjection
open FSharp.ViewEngine
open Example.Ecommerce.Store

let private cookie = "ackmx-demo-v1"

let private patch (context:HttpContext) fragments effect = task {
    let ds = context.RequestServices.GetRequiredService<IDatastarService>()
    let html = fragments |> List.map Render.toString |> String.concat "\n"
    do! ds.PatchElementsAsync(html, cancellationToken = context.RequestAborted)
    match effect with
    | Some js -> do! ds.ExecuteScriptAsync(js, ExecuteScriptOptions(AutoRemove = true), context.RequestAborted)
    | None -> ()
    return Some context
}

let routes (provider:IDataProtectionProvider) stylesheet script nonce (form:IFormCollection option) : HttpHandler =
    let protector = provider.CreateProtector(cookie)
    fun next context ->
        let request = context.Request
        if not (request.Path.StartsWithSegments(PathString root)) then skipPipeline
        else
            context.Response.Headers.Vary <- "Datastar-Request, X-FVE-Search"
            let path = request.Path.Value.Substring(root.Length).Trim('/').Split('/') |> Array.toList
            let state =
                match request.Cookies[cookie] with
                | null -> initial
                | value ->
                    try JsonSerializer.Deserialize<Session>(protector.Unprotect value)
                    with :? CryptographicException | :? JsonException -> initial
            let query (key:string) = request.Query[key].ToString()
            let field (key:string) = match form with None -> "" | Some values -> values[key].ToString()
            let enhanced = request.Headers["Datastar-Request"].ToString() = "true"
            let canonical (url:string) = request.Scheme + "://" + request.Host.Value + string request.PathBase + url.Split('?')[0]
            let document status title error content =
                let html = View.document (canonical request.Path.Value) stylesheet script (nonce context) state title error content |> Render.toHtmlDocString
                (setStatusCode status >=> htmlString html) next context
            let page current url title error content =
                let target = JsonSerializer.Serialize(url:string)
                let restore = request.Headers["X-FVE-Restore"].ToString() = "1"
                let commit = $"""
{{
  const url = {target};
  const restore = {JsonSerializer.Serialize restore};
  if (!restore && location.pathname + location.search !== url) history.pushState(null, '', url);
  window.renderedPageUrl = location.pathname + location.search;
  if (document.getElementById('shop')) sessionStorage.setItem('ackmx-shop', location.search);
  document.getElementById('main-content').focus({{preventScroll:true}});
  window.scrollTo(0, restore ? history.state?.scrollY ?? 0 : 0);
}}
"""
                patch context [View.metadata (canonical url) title; View.cartCount current; View.mainContent error content] (Some commit)
            let show status title error content =
                if not enhanced then document status title error content
                else
                    let parameters = request.Query |> Seq.filter (fun kv -> kv.Key <> "datastar")
                    page state (request.Path.Value + string (QueryString.Create parameters)) title error content
            let ok title = show 200 title ""
            let invalid title message content =
                if enhanced then patch context [View.feedback message] (Some "document.getElementById('store-feedback').focus()")
                else document 422 title message content
            let save updated destination onSuccess =
                let value = protector.Protect(JsonSerializer.Serialize({ updated with revision=Guid.NewGuid().ToString("N") }))
                if value.Length > 3600 then
                    invalid "Cart" "Demo storage is full. Remove an item or reset the demo." (View.cartPage state)
                else
                    let options = CookieOptions(Path=root, HttpOnly=true, Secure=request.IsHttps, SameSite=SameSiteMode.Lax, MaxAge=Nullable(TimeSpan.FromDays 7.))
                    context.Response.Cookies.Append(cookie,value,options)
                    if enhanced then onSuccess (root + destination)
                    else (setStatusCode 303 >=> setHttpHeader "Location" (root + destination) >=> setBodyFromString "") next context
            match form, path with
            | Some _, ["reset"] -> save initial "" (fun url -> page initial url "Nantucket Motocross" "" View.home)
            | Some _, ["cart"] ->
                let action = if query "remove" = "1" || field "remove" = "remove" then "remove" else field "action"
                match changeCart action field state with
                | Ok updated ->
                    save updated "/cart" (fun url ->
                        if action = "add" then page updated url "Cart" "" (View.cartPage updated)
                        else patch context [View.feedback ""; View.cartCount updated; View.cartPage updated] None)
                | Error message -> invalid "Cart" message (View.cartPage state)
            | Some _, ["checkout"] ->
                let confirmation order = "/orders/" + order.id + "?confirmed=1"
                let showOrder session order url = page session url "Order" "" (View.orderPage true order)
                match state.orders |> List.tryFind (fun order -> order.id = field "revision") with
                | Some order ->
                    let url = root + confirmation order
                    if enhanced then showOrder state order url
                    else (setStatusCode 303 >=> setHttpHeader "Location" url >=> setBodyFromString "") next context
                | None ->
                    match checkout field state with
                    | Ok updated ->
                        let order = updated.orders.Head
                        save updated (confirmation order) (showOrder updated order)
                    | Error message -> invalid "Checkout" message (View.checkoutPage state field)
            | None, [""] -> ok "Nantucket Motocross" View.home
            | None, ["shop"] when enhanced ->
                let parameters = request.Query |> Seq.filter (fun kv -> kv.Key <> "datastar" && kv.Value.ToString() <> "" && not (kv.Key = "sort" && kv.Value.ToString() = "featured"))
                let url = root + "/shop" + string (QueryString.Create parameters)
                if request.Headers["X-FVE-Search"].ToString() = "1" then
                    let target = JsonSerializer.Serialize url
                    patch context [View.shop query] (Some $"history.replaceState(history.state, '', {target}); window.renderedPageUrl = location.pathname + location.search; sessionStorage.setItem('ackmx-shop', location.search)")
                else page state url "Shop" "" (View.shop query)
            | None, ["shop"] -> ok "Shop" (View.shop query)
            | None, ["cart"] -> ok "Cart" (View.cartPage state)
            | None, ["checkout"; "address"; key] when enhanced ->
                match List.tryFind (fun (id, _) -> id = key) sampleAddresses with
                | Some (_, address) -> htmlString (Render.toString (View.shippingLocation address.city address.region address.zip)) next context
                | None -> skipPipeline
            | None, ["checkout"] -> ok "Checkout" (View.checkoutPage state field)
            | None, ["orders"] -> ok "Orders" (View.orders state)
            | None, ["orders";id] ->
                match state.orders |> List.tryFind (fun order -> order.id = id) with
                | Some order -> ok "Order" (View.orderPage (query "confirmed" = "1") order)
                | None -> show 404 "Order not found" "This demo order is no longer available." (View.orders state)
            | None, ["products";slug] ->
                match products |> List.tryFind (fun product -> product.slug = slug) with
                | Some product -> ok product.title (View.productPage product (query "color") (query "size"))
                | None -> show 404 "Product not found" "Product not found." (View.shop query)
            | _ -> skipPipeline
