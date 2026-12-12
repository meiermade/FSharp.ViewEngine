module Example.Application.Marketing.Handler

open Microsoft.AspNetCore.Http
open Giraffe
open Example.Application.Web

let get (services: ServerServices) : HttpHandler =
    fun next context ->
        let path = context.Request.Path.ToString().TrimEnd('/')
        if path = View.home + "/features" then
            redirectTo true (View.home + "#features") next context
        elif path = View.home + "/pricing" then
            redirectTo true (View.home + "#pricing") next context
        elif List.contains path View.paths then
            Common.View.render context (View.title path) (View.render services.config.docsUrl path (Common.View.actions services.config false)) next context
        else System.Threading.Tasks.Task.FromResult None
