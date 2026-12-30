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
const target = new URL(el.getAttribute('action') || location.href, location.href);
target.search = new URLSearchParams(new FormData(el, evt.submitter));
{request owner "target.href"}
""")

// Sibling previews share one URL. Snapshot the submitted fields now, but merge
// the other preview's committed values only after its response updates history.
let filterKeeping (name:string) (keys:string list) =
    _dataOn ("fve-filter-change", $"""
const page = el.closest('main');
const target = new URL('/components/filter/patch', location.href);
target.search = new URLSearchParams(new FormData(el));
const commit = () => {{
  if (!el.isConnected) return;
  const current = new URLSearchParams(location.search);
  for (const key of {System.Text.Json.JsonSerializer.Serialize keys}) {{
    if (current.has(key)) target.searchParams.set(key, current.get(key));
  }}
  return @get(target.href, {{headers: {{'X-Filter': '{name}'}}, filterSignals: {{exclude: /.*/}}, retry: 'never'}});
}};
const pending = page.previewCommit ? page.previewCommit.then(commit, commit) : commit();
page.previewCommit = pending;
const clear = () => {{ if (page.previewCommit === pending) page.previewCommit = null }};
pending.then(clear, clear);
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
