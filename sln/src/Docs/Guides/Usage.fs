namespace Docs.Pages

open Docs.Common
open FSharp.ViewEngine
open type Html

module Usage =
    let private minimalExampleSource = """open Microsoft.AspNetCore.Builder
open Microsoft.Extensions.DependencyInjection
open Giraffe
open FSharp.ViewEngine
open type Html

let indexView =
    html {
        _lang "en"
        head {
            title { "My App" }
            meta { _charset "utf-8" }
        }
        body {
            h1 { "Hello from FSharp.ViewEngine!" }
            p { "Served by Giraffe." }
        }
    }

let indexHandler : HttpHandler =
    fun next ctx ->
        let html = Render.toHtmlDocString indexView
        htmlString html next ctx

let webApp =
    choose [
        GET >=> route "/" >=> indexHandler
    ]

[<EntryPoint>]
let main args =
    let builder = WebApplication.CreateBuilder(args)
    builder.Services.AddGiraffe() |> ignore

    let app = builder.Build()
    app.UseGiraffe(webApp)
    app.Run()
    0"""

    let private minimalExamplePreview =
        div {
            _style "min-height:12rem;border-radius:.65rem;background:white;padding:2rem;color:#111827;box-shadow:inset 0 0 0 1px #e5e7eb"
            h2 { _style "margin:0;font-size:1.5rem"; "Hello from FSharp.ViewEngine!" }
            p { _style "margin:.75rem 0 0;color:#4b5563"; "Served by Giraffe." }
        }

    let page =
        { id = "usage"
          path = "/guides/giraffe"
          aliases = ["/usage"]
          navLabel = "Giraffe integration"
          category = "Guides"
          title = "Giraffe integration"
          browserTitle = "Giraffe integration · FSharp.ViewEngine"
          nodes = [
            Paragraph [ Text "FSharp.ViewEngine integrates with "; Link("Giraffe", "https://giraffe.wiki/"); Text " by rendering elements to an HTML string and returning it via Giraffe's "; InlineContent.Code "htmlString"; Text " handler." ];
            Heading { id = "minimal-example"; title = "Minimal Example"; level = 2 };
            CodeBlock("fsharp", minimalExampleSource);
            Heading { id = "how-it-works"; title = "How It Works"; level = 2 };
            OrderedList [
                [ Text "Build your HTML using FSharp.ViewEngine elements" ];
                [ Text "Call "; InlineContent.Code "Render.toHtmlDocString"; Text " to get a "; InlineContent.Code "<!DOCTYPE html>"; Text " string (or "; InlineContent.Code "Render.toString"; Text " for a fragment without the doctype)" ];
                [ Text "Return it with Giraffe's "; InlineContent.Code "htmlString"; Text " handler" ]
            ];
            Paragraph [ Text "That's it — no special adapter or middleware needed." ];
            Heading { id = "history"; title = "Datastar navigation and history"; level = 2 };
            Callout("Why enhance navigation?", [
                Link("Datastar recommends native links and redirects", "https://data-star.dev/guide/the_tao_of_datastar#page-navigation");
                Text " so the browser manages history. Within a shared layout, we recommend Datastar navigation to keep sidebar scroll, expanded groups and keyboard focus stable. Keep real hrefs and native forms for direct visits and browsers without JavaScript. Leave external links, new tabs, downloads, same-page anchors and destinations that need another document’s assets to the browser. Use one shared ";
                InlineContent.Code "popstate"; Text " handler to restore the selected page on Back or Forward." ]);
            Paragraph [ Text "A "; Link("Link", "/components/link"); Text " uses Datastar’s GET action. Return a full document for a native GET, or patch the page and update the URL for a Datastar GET. Register "; InlineContent.Code "services.AddDatastar()"; Text " to use these handlers:" ];
            CodeBlock("fsharp", """open System.Text.Json
open Giraffe
open Microsoft.AspNetCore.Http
open Microsoft.Extensions.DependencyInjection
open StarFederation.Datastar
open StarFederation.Datastar.DependencyInjection
open FSharp.ViewEngine

let patchElements element : HttpHandler =
    fun next ctx -> task {
        let ds = ctx.RequestServices.GetRequiredService<IDatastarService>()
        do! ds.PatchElementsAsync(Render.toString element, cancellationToken = ctx.RequestAborted)
        return! next ctx
    }

let pushUrl (path: string) : HttpHandler =
    fun _ ctx -> task {
        let ds = ctx.RequestServices.GetRequiredService<IDatastarService>()
        let url = JsonSerializer.Serialize path
        // Back and Forward already set the URL. Only push a new destination.
        let script =
            $"if (location.pathname + location.search !== {url}) {{ history.pushState(history.state, '', {url}); }} "
            + $"window.renderedPageUrl = {url};"
        do! ds.ExecuteScriptAsync(script, ExecuteScriptOptions(AutoRemove = true), ctx.RequestAborted)
        return Some ctx
    }

let accounts : HttpHandler =
    fun next ctx ->
        let search = ctx.Request.Query["search"].ToString()
        let url =
            if search = "" then "/accounts"
            else "/accounts" + string (QueryString.Create("search", search))
        let response =
            if ctx.Request.Headers["Datastar-Request"].ToString() = "true" then
                patchElements (accountsPanel search) >=> pushUrl url
            else
                htmlString (Render.toHtmlDocString (accountsPage search))
        response next ctx""");
            Paragraph [ Text "Add these lines once to the shared layout so Back and Forward restore the selected page without reloading. Return a fragment rooted at "; InlineContent.Code "main#page-content"; Text " from the Datastar handler so it can update the content without replacing the layout." ];
            HighlightedCodeBlock("fsharp", Some "Layout.fs", """open FSharp.ViewEngine
open type Html
open type Datastar

let layout (pageTitle: string) (content: HtmlElement) =
    html {
        _lang "en"
        head {
            meta { _charset "utf-8" }
            meta { _name "viewport"; _content "width=device-width, initial-scale=1" }
            title { pageTitle }
            link { _rel "stylesheet"; _href "/css/output.css" }
            script { _type "module"; _src "/js/app.js" }
        }
        body {
            // ??= sets the URL of the page on screen only if it hasn't been set yet.
            _dataInit "window.renderedPageUrl ??= location.pathname + location.search"

            // Restore the selected page; ignore changes to the #fragment.
            _dataOn ("popstate", ["window"], @"
                const selected = location.pathname + location.search;
                if (window.renderedPageUrl !== selected) {
                    @get(location.href);
                }
            ")

            main {
                _id "page-content"
                content
            }
        }
    }""", [ 16; 17; 19; 20; 21; 22; 23; 24; 25 ]);
            Paragraph [ Text "Use "; InlineContent.Code "contentType: 'form'"; Text " to send the form fields as query parameters. Without JavaScript, the same form submits a native GET." ];
            CodeBlock("fsharp", """form {
    _method "get"
    _action "/accounts"
    _dataOn ("submit", "@get('/accounts', { contentType: 'form' })")
    label { _for "account-search"; "Search accounts" }
    input { _id "account-search"; _type "search"; _name "search" }
    button { _type "submit"; "Search" }
}""");
            UnorderedList [
                [ Strong [ Text "Applied filters: " ]; Text "Patch the results and push the shareable URL." ];
                [ Strong [ Text "Successful create: " ]; Text "For a Datastar POST, patch the detail page and push its URL in one response. For a native POST, return "; InlineContent.Code "303 See Other"; Text " to the detail page." ];
                [ Strong [ Text "Validation errors: " ]; Text "Patch the Datastar form, or render the form with errors for a native POST. Leave the URL unchanged." ]
            ];
          ] }
