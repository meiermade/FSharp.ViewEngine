module Example.Ecommerce.Filters

open System
open FSharp.ViewEngine
open Example.Ecommerce.Components
open Example.Ecommerce.Store
open type Html
open type Datastar

let selectField (name:string) caption values (current:string) =
    let id = "shop-" + name
    div {
        if name = "sort" then _class "flex min-w-0 items-center gap-2 text-sm"
        else _class "grid min-w-0 gap-2 font-medium"
        label {
            _for id
            if name = "sort" then _class "max-sm:sr-only text-[var(--fve-muted-text)]"
            text caption
        }
        fveSelect {
            _id id; _name name; _value current; _ariaLabel caption
            fveSelectContent {
                for value, label in values do fveSelectItem { _value value; text label }
            }
        }
    }

type private Filter = { key:string; label:string; options:string list; matches:string -> Product -> bool }
let private filters (get:string -> string) =
    let selected = (get "category").Split(',') |> Array.filter (fun name -> List.contains name categories)
    let types =
        products
        |> List.filter (fun p -> selected.Length = 0 || Array.contains p.category selected)
        |> List.map _.productType |> List.distinct |> List.sort
    [ { key="category"; label="Category"; options=categories; matches=fun value p -> p.category = value }
      { key="productType"; label="Product type"; options=types; matches=fun value p -> p.productType = value }
      { key="size"; label="Size"; options=products |> List.collect _.sizes |> List.distinct
        matches=fun value p -> List.contains value p.sizes }
      { key="color"; label="Color"; options=products |> List.collect _.finishes |> List.map _.name |> List.except ["Standard"] |> List.sort
        matches=fun value p -> p.finishes |> List.exists (fun f -> f.name = value) }
      { key="price"; label="Price"; options=["Under $50"; "$50–99.99"; "$100 and up"]
        matches=fun value p -> match value with "Under $50" -> p.price < 50M | "$100 and up" -> p.price >= 100M | _ -> p.price >= 50M && p.price < 100M }
      { key="availability"; label="Availability"; options=["In stock"; "Out of stock"]
        matches=fun _ _ -> true } ]

let private chosen (get:string -> string) filter =
    get filter.key |> fun value -> value.Split(',') |> Array.toList |> List.filter (fun v -> List.contains v filter.options) |> List.distinct

let private sortOrder (get:string -> string) =
    match get "sort" with "low" -> "low" | "high" -> "high" | _ -> "featured"

let parameters get =
    let sort = sortOrder get
    [ for f in filters get do
          let selected = chosen get f
          if not selected.IsEmpty then f.key, String.concat "," selected
      if get "q" <> "" then "q", get "q"
      if sort <> "featured" then "sort", sort ]

let results (get:string -> string) =
    let query = (get "q").Trim()
    let active = filters get |> List.map (fun f -> f,chosen get f)
    let sizes = active |> List.find (fun (f,_) -> f.key = "size") |> snd
    let matches (p:Product) (f,options:string list) =
        options.IsEmpty || options |> List.exists (fun value ->
            if f.key = "availability" then
                p.sizes |> List.exists (fun size -> (sizes.IsEmpty || List.contains size sizes) && available p size = (value = "In stock"))
            else f.matches value p)
    products
    |> List.filter (fun p ->
        List.forall (matches p) active && (p.title + " " + p.category + " " + p.productType + " " + (p.finishes |> List.map _.name |> String.concat " ")).Contains(query, StringComparison.OrdinalIgnoreCase))
    |> fun rows -> match get "sort" with "low" -> List.sortBy _.price rows | "high" -> List.sortByDescending _.price rows | _ -> rows

let bar (get:string -> string) =
    let sort = sortOrder get
    form {
        _id "shop-filters"; _method "get"; _action (root + "/shop"); _class "my-6 flex min-w-0 items-center gap-2"
        _dataOn("input", "if (evt.target.name === 'q') { el.pending?.abort(); el.searchPending = !evt.isComposing }")
        _dataOn("input", ["debounce.200ms"], "if (el.isConnected && el.searchPending && evt.target.name === 'q') { el.liveSearch = true; try { el.requestSubmit() } finally { el.liveSearch = false } }")
        _dataOn("change", "if (evt.target.name === 'sort') el.requestSubmit()")
        _dataOn("submit", "evt.preventDefault(); el.searchPending = false; el.pending?.abort(); el.pending = new AbortController(); const headers = el.liveSearch ? {'X-FVE-Search':'1'} : {}; @get(el.action, {contentType:'form', headers, requestCancellation:el.pending, retry:'never'})")
        div {
            _class "min-w-0 flex-1 sm:max-w-80"
            fveInputGroup {
                _class "flex-nowrap! [&>input]:flex-1!"
                fveInput { _id "shop-search"; _ariaLabel "Search products"; _type InputType.Search; _name "q"; _value (get "q"); _placeholder "Search" }
                fveInputGroupAddon { _ariaHidden true; fveIcon { _name IconName.MagnifyingGlass; _variant IconVariant.Mini } }
            }
        }
        fveFilter {
            _id "shop-filter"
            for f in filters get do
                fveFilterGroup {
                    _name f.key; _label f.label; _multiple true; _values (chosen get f)
                    for value in f.options do fveFilterOption { _value value; Html.text value }
                }
        }
        div {
            _class "relative sm:ml-auto max-sm:[&_button[role=combobox]]:size-10 max-sm:[&_button[role=combobox]>*]:hidden"
            selectField "sort" "Sort by" ["featured","Featured"; "low","Price: low to high"; "high","Price: high to low"] sort
            span { _class "pointer-events-none absolute inset-0 grid place-items-center sm:hidden"; _ariaHidden true; fveIcon { _name IconName.ArrowsUpDown; _variant IconVariant.Mini } }
        }
    }
