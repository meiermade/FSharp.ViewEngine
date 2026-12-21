namespace Docs.ComponentPages.Drawer

open System
open System.IO
open System.Text.Json
open Docs.Common
open Docs.Web
open FSharp.ViewEngine
open FSharp.ViewEngine.Components
open FSharp.ViewEngine.Components.Templates
open Giraffe
open Microsoft.Extensions.DependencyInjection
open StarFederation.Datastar
open StarFederation.Datastar.DependencyInjection
open type Html

open Docs.Common.Handler

module Handler =

    let private componentDrawerPatch: HttpHandler =
        let html = Docs.ComponentPages.Drawer.View.patchedItemDrawerContent |> Render.toString

        setHttpHeader "Content-Type" "text/html; charset=utf-8"
        >=> setBodyFromString html

    let post : HttpHandler =
        route "/components/drawers/item"
        >=> exampleMutation (fun form next context -> task {
            let name = form["itemName"].ToString().Trim()
            let valid = name <> ""
            let feedback = fragment {
                p {
                    _id "item-editor-error"; _role "alert"; _class "text-sm text-[var(--fve-critical-text)] empty:hidden"
                    if not valid then "Enter an item name."
                }
                p {
                    _id "item-editor-result"; _role "status"; _class "mt-2 text-sm empty:hidden"
                    if valid then Html.text $"Saved changes to {name}."
                }
            }
            let ds = context.RequestServices.GetRequiredService<IDatastarService>()
            do! ds.PatchElementsAsync(Render.toString feedback, cancellationToken = context.RequestAborted)
            let effect =
                if valid then "document.getElementById('item-editor-drawer')?.close()"
                else "document.getElementById('item-editor-name')?.focus()"
            do! ds.ExecuteScriptAsync(effect, ExecuteScriptOptions(AutoRemove = true), context.RequestAborted)
            return Some context
        })

    let get : HttpHandler =
        choose [
            route "/components/drawers/item" >=> componentDrawerPatch
        ]
