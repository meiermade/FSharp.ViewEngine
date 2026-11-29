module Example.Documentation.Web.Common.View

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
open Example.Documentation.Web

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
}""") ]

let render (context: HttpContext) (title: string) content =
    let embedded = context.Request.Query["embedded"].ToString() = "1"
    let suffix = "Docs"
    let title =
        if title.StartsWith("Geldos", StringComparison.Ordinal) then title
        else title + " · Geldos " + suffix
    let canonical =
        context.Request.Scheme + "://" + context.Request.Host.Value
        + string context.Request.PathBase + string context.Request.Path

    let document () =
        content
        |> Layout.documentWithNonce BrowserAssets.stylesheet BrowserAssets.script historyAttributes (nonce context) canonical embedded title
        |> Render.toHtmlDocString
        |> htmlString

    context.Response.Headers.Append("Vary", "Datastar-Request")
    if context.Request.Headers["Datastar-Request"].ToString() <> "true" then document ()
    else
        fun _ context -> task {
            let ds = context.RequestServices.GetRequiredService<IDatastarService>()
            let execute script = ds.ExecuteScriptAsync(script, ExecuteScriptOptions(AutoRemove = true), context.RequestAborted)
            let patch element = ds.PatchElementsAsync(Render.toString element, cancellationToken = context.RequestAborted)
            let isPage = HttpMethods.IsGet context.Request.Method
            if isPage then
                do! execute "document.querySelectorAll('dialog[open][data-fve-navigation-dialog]').forEach(dialog => dialog.close('fve-navigation'));"
            do! patch (Layout.navigationRoot embedded content)
            do! patch (Html.fragment { Layout.documentTitle title; Layout.canonicalLink canonical })
            if isPage then
                let query = QueryString.Create(context.Request.Query |> Seq.filter (fun item -> not (List.contains (item.Key.ToLowerInvariant()) ["datastar"; "fveappreturn"])))
                let url = JsonSerializer.Serialize(string context.Request.PathBase + string context.Request.Path + string query)
                do! execute $"""
{{
const previousHref = window.renderedPageUrl ?? location.pathname + location.search;
const url = {url};
if (location.pathname + location.search !== url) history.pushState(history.state, '', url);
window.renderedPageUrl = url;
window.fveColorMode?.refresh();
if (previousHref && previousHref.split('?')[0] !== location.pathname) {{
    document.querySelector('[data-fve-page-scroll]')?.scrollTo(0, 0);
    document.getElementById('main-content')?.focus({{ preventScroll: true }});
}}
}}
"""
            return Some context
        }
