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
        _class "grid min-w-0 gap-2 font-medium"
        label {
            _for id
            if name = "sort" then _class "sr-only"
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
    get filter.key |> fun value -> value.Split(',') |> Array.toList |> List.filter (fun v -> List.contains v filter.options)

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

let private apply key expression =
    $"const form = document.getElementById('shop-filters'); const field = form.elements.namedItem('{key}'); {expression}; form.requestSubmit()"

let private pill get f =
    let selected = chosen get f
    let menu =
        fveDropdownMenu {
            _id ("filter-" + f.key); _ariaLabel (f.label + " filter values")
            fveDropdownMenuTrigger {
                _variant ButtonVariant.Outline; _data("fve-group-control", "outline")
                fun (attrs:HtmlAttribute list) -> fveButton {
                    for attr in attrs do attr
                    span {
                        _class "inline-flex max-w-[45vw] items-center gap-1"
                        span { _class "truncate"; if selected.IsEmpty then "All" else String.concat ", " selected }
                        fveIcon { _name IconName.ChevronDown; _variant IconVariant.Mini }
                    }
                }
            }
            for option in f.options do
                let value = System.Text.Json.JsonSerializer.Serialize option
                fveDropdownMenuItem {
                    _role "menuitemcheckbox"; _ariaChecked (List.contains option selected)
                    _dataOn("click",apply f.key $"const values = field.value.split(',').filter(v => v && v !== 'all'); field.value = (values.includes({value}) ? values.filter(v => v !== {value}) : values.concat({value})).join(',') || 'all'")
                    option
                }
        }
    fveButtonGroup {
        _ariaLabel (f.label + " filter")
        f.label
        menu
        fveButton {
            _type "button"; _ariaLabel ("Remove " + f.label + " filter"); _padding Padding.Uniform
            _dataOn("click",apply f.key "field.disabled = true")
            fveIcon { _name IconName.XMark; _variant IconVariant.Mini }
        }
    }

let bar (get:string -> string) =
    let filters = filters get
    let applied, remaining = filters |> List.partition (fun f -> get f.key <> "")
    let sort = match get "sort" with "low" -> "low" | "high" -> "high" | _ -> "featured"
    form {
        _id "shop-filters"; _method "get"; _action (root + "/shop"); _class "my-6 grid min-w-0 gap-3"
        _dataOn("input", "if (evt.target.name === 'q') el.pending?.abort()")
        _dataOn("input", ["debounce.200ms"], "if (el.isConnected && evt.target.name === 'q' && !evt.isComposing) el.requestSubmit()")
        _dataOn("change", "if (evt.target.name === 'sort') el.requestSubmit()")
        _dataOn("submit", "evt.preventDefault(); el.pending?.abort(); el.pending = new AbortController(); @get(el.action, {contentType:'form', headers:{'X-FVE-Search':'1'}, requestCancellation:el.pending, retry:'never'})")
        for f in filters do
            let selected = chosen get f
            input { _type "hidden"; _name f.key; _value (if selected.IsEmpty then "all" else String.concat "," selected); _disabled (get f.key = "") }
        div {
            _class "flex min-w-0 flex-wrap items-center gap-3"
            div {
                _class "w-full min-w-0 sm:max-w-80 sm:flex-1"
                fveInputGroup {
                    fveInput { _id "shop-search"; _ariaLabel "Search products"; _type InputType.Search; _name "q"; _value (get "q"); _placeholder "Search products" }
                    fveInputGroupAddon { _ariaHidden true; fveIcon { _name IconName.MagnifyingGlass; _variant IconVariant.Mini } }
                }
            }
            if remaining.IsEmpty then fveButton { _disabled true; "Add filter" }
            else
                fveDropdownMenu {
                    _id "shop-add-filter"; _ariaLabel "Add filter"
                    fveDropdownMenuTrigger {
                        fveButton {
                            _variant ButtonVariant.Outline
                            span { _class "inline-flex items-center gap-2"; fveIcon { _name IconName.Plus; _variant IconVariant.Mini }; "Add filter" }
                        }
                    }
                    for f in remaining do
                        fveDropdownMenuItem { _dataOn("click", apply f.key "field.disabled = false; field.value = 'all'"); f.label }
                }
            div {
                _class "min-w-0 max-w-full sm:ml-auto"
                selectField "sort" "Sort by" ["featured","Featured"; "low","Price: low to high"; "high","Price: high to low"] sort
            }
        }
        if not applied.IsEmpty || get "q" <> "" then
            let clearUrl = root + "/shop" + (if sort = "featured" then "" else "?sort=" + sort)
            div {
                _class "flex min-w-0 flex-wrap items-center gap-2"
                for f in applied do pill get f
                fveButton {
                    _type "button"; _variant ButtonVariant.Ghost
                    _dataOn("click", "document.getElementById('shop-filters').pending?.abort(); @get('" + clearUrl + "', {headers:{'X-FVE-Search':'1'},filterSignals:{exclude:/.*/},retry:'never'})")
                    "Clear all"
                }
            }
    }
