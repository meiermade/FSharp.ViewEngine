namespace Docs.Discovery

open System
open System.IO
open System.Net
open System.Text.Json
open Docs.Common
open Docs.Pages
open Docs.Web
open FSharp.ViewEngine
open FSharp.ViewEngine.Components
open FSharp.ViewEngine.Components.Templates
open Giraffe
open Microsoft.Extensions.DependencyInjection
open StarFederation.Datastar.DependencyInjection

module Handler =
    let private productionOrigin = "https://fve.meiermade.com"

    let sitemap =
        let urls =
            Registry.all |> List.map _.path
            |> List.map (fun path ->
                let location = productionOrigin + path
                $"  <url><loc>{WebUtility.HtmlEncode location}</loc></url>")
            |> String.concat Environment.NewLine

        $"<?xml version=\"1.0\" encoding=\"UTF-8\"?>{Environment.NewLine}<urlset xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\">{Environment.NewLine}{urls}{Environment.NewLine}</urlset>{Environment.NewLine}"

    let robots =
        $"User-agent: *{Environment.NewLine}Allow: /{Environment.NewLine}Disallow: /components/page-examples/scheduling?{Environment.NewLine}Sitemap: {productionOrigin}/sitemap.xml{Environment.NewLine}Sitemap: {productionOrigin}/examples/sitemap.xml{Environment.NewLine}Sitemap: {productionOrigin}/examples/specification/sitemap.xml{Environment.NewLine}Sitemap: {productionOrigin}/examples/documentation/sitemap.xml{Environment.NewLine}Sitemap: {productionOrigin}/examples/presentation/sitemap.xml{Environment.NewLine}"

    let routes: HttpHandler = choose [
        route "/sitemap.xml" >=> setHttpHeader "Content-Type" "application/xml; charset=utf-8" >=> setBodyFromString sitemap
        route "/robots.txt" >=> setHttpHeader "Content-Type" "text/plain; charset=utf-8" >=> setBodyFromString robots
    ]
