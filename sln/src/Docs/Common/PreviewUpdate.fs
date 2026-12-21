module Docs.Web.PreviewUpdate

open System
open FSharp.ViewEngine
open Giraffe
open Microsoft.AspNetCore.Http
open type Datastar

let private request owner href =
    $"""
const preview = document.getElementById('{owner}');
preview.updateRequest?.abort();
preview.updateRequest = new AbortController();
const patchUrl = new URL({href}, location.href);
patchUrl.pathname += '/patch';
@get(patchUrl.href, {{ filterSignals: {{ exclude: /.*/ }}, requestCancellation: preview.updateRequest, retry: 'never' }});
"""

let link owner before =
    _dataOn ("click", $"""
if (!evt.defaultPrevented && evt.button === 0 && !evt.metaKey && !evt.ctrlKey && !evt.shiftKey && !evt.altKey) {{
  evt.preventDefault();
  {before}
  {request owner "el.href"}
}}
""")

let form owner =
    _dataOn ("submit", $"""
evt.preventDefault();
const target = new URL(el.getAttribute('action') || location.href, location.href);
target.search = new URLSearchParams(new FormData(el, evt.submitter));
{request owner "target.href"}
""")

// Sibling previews share one URL. Snapshot the submitted fields now, but merge
// the other preview's committed values only after its response updates history.
let formKeeping (keys:string list) =
    _dataOn ("submit", $"""
evt.preventDefault();
const page = el.closest('main');
const target = new URL(el.action);
target.pathname += '/patch';
target.search = new URLSearchParams(new FormData(el, evt.submitter));
const commit = () => {{
  if (!el.isConnected) return;
  const current = new URLSearchParams(location.search);
  for (const key of {System.Text.Json.JsonSerializer.Serialize keys}) {{
    if (current.has(key)) target.searchParams.set(key, current.get(key));
  }}
  return @get(target.href, {{headers: {{'X-FVE-Preview': el.id}}, filterSignals: {{exclude: /.*/}}, retry: 'never'}});
}};
page.previewCommit = (page.previewCommit ?? Promise.resolve()).then(commit, commit);
""")

let private patch commit (fragments: HtmlElement list) effect : HttpHandler =
    fun next context ->
        let path = string context.Request.Path
        let publicPath = path.Substring(0, path.Length - "/patch".Length)
        let url = History.urlFor publicPath context
        let html = fragments |> List.map Render.toString |> String.concat "\n"
        (History.patchElements html >=> commit url effect) next context

let respond fragments effect = patch History.replaceUrl fragments effect
let respondWithHistory fragments effect = patch History.pushPageUrl fragments effect
