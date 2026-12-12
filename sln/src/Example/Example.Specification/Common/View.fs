module Example.Specification.Web.Common.View

open System
open System.Text.Json
open Microsoft.Extensions.DependencyInjection
open StarFederation.Datastar
open StarFederation.Datastar.DependencyInjection
open Microsoft.AspNetCore.Http
open Giraffe
open FSharp.ViewEngine
open type Datastar
open Example.Components
open Example.UI.Views
open Example.Specification.Web

let nonce = Security.nonce

let actions (config: ServerConfig) embedded =
    if embedded then []
    else
        [ fveLink {
            Html._variant LinkVariant.Ghost
            Html._color Color.Neutral
            Html._size Size.Medium
            Html._padding Padding.Uniform
            Html._href config.sourceUrl
            Html._target "_blank"
            Html._rel "noopener"
            Html._ariaLabel "View example source on GitHub"
            Html._title "View example source on GitHub"
            fveIcon { Html._name IconName.GitHub; Html._size Size.Medium }
        } ]

let private historyAttributes =
    [ _dataInit "window.renderedPageUrl ??= location.pathname + location.search"
      _dataOn ("popstate", ["window"], """
if (window.renderedPageUrl !== location.pathname + location.search) {
    @get(location.href, { filterSignals: { exclude: /.*/ }, retry: 'never' });
}""");
      _dataOn ("fve-fixture-location", ["window"], """
const url = new URL(evt.detail.href, location.href);
url.pathname += '/review';
@get(url.href, { filterSignals: { exclude: /.*/ }, retry: 'never' });""") ]

let isDatastar (context: HttpContext) = context.Request.Headers["Datastar-Request"].ToString() = "true"

let private renderPage (destination: string option) (context: HttpContext) (title: string) content =
    let embedded = context.Request.Query["embedded"].ToString() = "1"
    let suffix = if context.Request.Query["fveFixture"].ToString() = "product" then "Application" else "Specification"
    let title =
        if title.StartsWith("Geldos", StringComparison.Ordinal) then title
        else title + " · Geldos " + suffix
    let path = context.Request.Path.Value
    let review = path.EndsWith("/review", StringComparison.Ordinal)
    let pagePath =
        match destination with
        | Some url -> url.Split('?', 2)[0]
        | None when review -> path.Substring(0, path.Length - "/review".Length)
        | None -> path
    let canonical = context.Request.Scheme + "://" + context.Request.Host.Value + string context.Request.PathBase + pagePath

    let document () =
        content
        |> Layout.documentWithNonce BrowserAssets.stylesheet BrowserAssets.script historyAttributes (nonce context) canonical embedded title
        |> Render.toHtmlDocString
        |> htmlString

    context.Response.Headers.Append("Vary", "Datastar-Request")
    if not (isDatastar context) then document ()
    else
        fun _ context -> task {
            let ds = context.RequestServices.GetRequiredService<IDatastarService>()
            let execute script = ds.ExecuteScriptAsync(script, ExecuteScriptOptions(AutoRemove = true), context.RequestAborted)
            let patch element = ds.PatchElementsAsync(Render.toString element, cancellationToken = context.RequestAborted)
            let isPage = destination.IsSome || (HttpMethods.IsGet context.Request.Method && not review)
            if isPage then
                do! execute "document.querySelectorAll('dialog[open][data-fve-navigation-dialog]').forEach(dialog => dialog.close('fve-navigation'));"
            do! patch (Layout.navigationRoot embedded content)
            do! patch (Html.fragment { Layout.documentTitle title; Layout.canonicalLink canonical })
            if isPage then
                let href =
                    match destination with
                    | Some url -> url
                    | None ->
                        let query = QueryString.Create(context.Request.Query |> Seq.filter (fun item -> not (List.contains (item.Key.ToLowerInvariant()) ["datastar"; "fveappreturn"])))
                        string context.Request.PathBase + string context.Request.Path + string query
                let url = JsonSerializer.Serialize href
                let activeSearch = destination.IsNone && context.Request.Headers["X-FVE-Search"].ToString() = "1"
                let historyMethod, intent = if activeSearch then "replaceState", "search" else "pushState", "update"
                do! execute $"""
{{
const previousHref = window.renderedPageUrl ?? location.pathname + location.search;
const url = {url};
const restoring = location.pathname + location.search === url && previousHref !== url;
if (location.pathname + location.search !== url) history.{historyMethod}(history.state, '', url);
window.renderedPageUrl = url;
window.fveColorMode?.refresh();
if (previousHref && previousHref.split('?')[0] !== location.pathname) {{
    document.querySelector('[data-fve-page-scroll]')?.scrollTo(0, 0);
    document.getElementById('main-content')?.focus({{ preventScroll: true }});
}}
requestAnimationFrame(() => window.dispatchEvent(new CustomEvent('fve-interaction-complete', {{ detail: {{ intent: restoring ? 'restore' : '{intent}', previousHref: new URL(previousHref, location.href).href, href: location.href }} }})));
}}
"""
            elif HttpMethods.IsPost context.Request.Method then
                do! execute "requestAnimationFrame(() => window.dispatchEvent(new CustomEvent('fve-interaction-complete', { detail: { intent: 'submit' } })));"
            else
                do! execute "window.renderedPageUrl = location.pathname + location.search; window.dispatchEvent(new CustomEvent('fve-interaction-complete', { detail: { intent: 'review' } }));"
            return Some context
        }

let render context = renderPage None context
let renderDestination context destination = renderPage (Some destination) context
