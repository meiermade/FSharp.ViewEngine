module Example.Ecommerce.View

open System
open FSharp.ViewEngine
open Example.Ecommerce.Components
open Example.Ecommerce.Store
open type Html
open type Datastar

let private wrap = "mx-auto w-full max-w-7xl px-4 sm:px-8"
let private area = wrap + " py-10 sm:py-16"
let private title = "text-4xl font-black tracking-tight sm:text-5xl"
let private muted = "text-[var(--fve-muted-text)]"
let private theme = ComponentsTheme.create BaseColor.Mist PrimaryColor.Mist |> ComponentsTheme.withControlSize Size.ExtraLarge
let private buttonStyle = "rounded-full! font-semibold!"
let private split = "mt-8 grid min-w-0 gap-10 lg:grid-cols-[minmax(0,1.5fr)_minmax(0,1fr)]"
let private nav (path:string) (label:string) = fveLink { _variant LinkVariant.Plain; _href (root + path); _class "font-semibold hover:underline underline-offset-4"; label }
let private action path (label:string) = fveLink { _variant LinkVariant.Solid; _color Color.Primary; _href (root + path); _class buttonStyle; label }
let private post = _dataOn("submit", "evt.preventDefault(); if (!el.sending) { el.sending = true; @post(el.getAttribute('action'), {contentType:'form', retry:'never'}).finally(() => { el.sending = false }) }")
let private submit (label:string) = fveButton { _type "submit"; _variant ButtonVariant.Solid; _color Color.Primary; _class buttonStyle; label }
let private hidden (key:string) (value:string) = input { _type "hidden"; _name key; _value value }
let private photo key altText (classes:string) = img { _src (image key); _alt altText; _class classes; _attr("loading", "lazy") }
let private itemPath (product:Product) = "/products/" + product.slug
let private categoryUrl category = "/shop?category=" + Uri.EscapeDataString(category:string)
let private cards colors (items:Product list) =
    div {
        _class "mt-6 grid grid-cols-2 gap-x-4 gap-y-9 sm:gap-x-6 md:grid-cols-3 lg:grid-cols-4"
        for product in items do
            let finish = product.finishes |> List.tryFind (fun f -> List.contains f.name colors)
            let photoKey = finish |> Option.map _.photo |> Option.defaultValue product.slug
            fveLink {
                _variant LinkVariant.Plain
                _href (root + itemPath product + (if finish.IsSome then "?color=" + photoKey else ""))
                _class "group min-w-0"
                div {
                    _class "overflow-hidden rounded-xl bg-mist-100 p-3 sm:p-6"
                    photo photoKey "" "aspect-square w-full object-contain mix-blend-multiply motion-safe:transition-transform group-hover:scale-105"
                }
                p { _class ("mt-4 text-xs " + muted); product.productType }
                h3 { _class "mt-1 font-semibold group-hover:underline"; product.title }
                p { _class "mt-1 tabular-nums"; money product.price }
            }
    }

let home =
    fragment {
        section {
            _class "relative isolate grid min-h-[29rem] items-end overflow-hidden bg-black text-white sm:items-center"
            img { _src (image "ride"); _alt ""; _class "absolute inset-0 -z-20 size-full object-cover object-[74%_center]" }
            div { _class "absolute inset-0 -z-10 bg-linear-to-t from-black/95 via-black/25 to-transparent sm:bg-linear-to-r sm:from-black/80 sm:via-black/30" }
            div {
                _class area
                p { _class "text-xs font-bold uppercase tracking-[.22em]"; "Nantucket Motocross" }
                h1 { _class "mt-4 text-5xl font-black uppercase italic leading-[.95] tracking-tight sm:text-7xl"; "Trackside"; br {}; "supply" }
                div {
                    _class "mt-8 flex flex-wrap items-center gap-5"
                    fveLink { _variant LinkVariant.Solid; _href (root + categoryUrl "Apparel"); _class (buttonStyle + " bg-white! text-mist-950! hover:bg-mist-100!"); "Shop apparel" }
                    nav (categoryUrl "Riding gear") "Riding gear →"
                }
            }
        }
        section {
            _class area
            div { _class "flex flex-wrap items-center justify-between gap-3"; h2 { _class title; "Track favorites" }; nav "/shop" "Shop all →" }
            cards [] (products |> List.take 4)
        }
        section {
            _class (wrap + " grid gap-5 pb-16 sm:grid-cols-2")
            for name,key in ["Apparel","forest"; "Riding gear","alpinestars-tech-7"] do
                fveLink {
                    _variant LinkVariant.Plain
                    _href (root + categoryUrl name)
                    _class "flex items-center justify-between gap-2 rounded-xl bg-mist-100 p-5 text-xl font-bold text-mist-950 hover:underline"
                    name + " →"
                    photo key "" "aspect-square w-2/5 object-contain mix-blend-multiply"
                }
        }
    }

let shop (get:string -> string) =
    let category = get "category"
    let results = Filters.results get
    section {
        _id "shop"; _class area
        _dataInit "sessionStorage.setItem('ackmx-shop', location.search)"
        h1 { _class title; if List.contains category categories then category else "Shop all" }
        Filters.bar get
        p {
            _role "status"; _class muted
            match results.Length with
            | 0 -> "No matches. Try another search or clear the filters."
            | 1 -> "1 result"
            | count -> $"{count} results"
        }
        cards ((get "color").Split(',') |> Array.toList) results
    }

let productPage (product:Product) color selectedSize =
    let selected = product.finishes |> List.tryFind (fun f -> f.photo = color) |> Option.defaultValue product.finishes.Head
    let currentSize = if available product selectedSize then selectedSize else product.sizes.Head
    section {
        _class area
        nav (categoryUrl product.category) ("← " + product.category)
        div {
            _class split
            _dataSignals ("_finish", $"'{selected.photo}'")
            div {
                _class "min-w-0"
                for finish in product.finishes do
                    div {
                        _dataShow $"$_finish === '{finish.photo}'"
                        if finish.photo <> selected.photo then _style "display:none"
                        let back =
                            match finish.photo with
                            | "comfort-long-sleeve-front" -> "comfort-long-sleeve-back"
                            | "hoodie" | "long-sleeve" -> finish.photo + "-back"
                            | _ -> finish.photo
                        fveCarousel {
                            _ariaLabel (product.title + " photos")
                            if back <> finish.photo then
                                _thumbnail (image finish.photo)
                                _thumbnail (image back)
                            div { _class "rounded-xl bg-mist-100 p-8"; photo finish.photo product.title "aspect-square max-h-[29rem] w-full object-contain mix-blend-multiply" }
                            div { _class "overflow-hidden rounded-xl bg-mist-100 p-8"; photo back (product.title + (if back = finish.photo then " detail" else " back")) ("aspect-square max-h-[29rem] w-full object-contain mix-blend-multiply " + (if back = finish.photo then "scale-150" else "")) }
                        }
                    }
            }
            form {
                _class "grid min-w-0 content-start gap-6"
                _method "post"; _action (root + "/cart"); post
                hidden "action" "add"
                h1 { _class title; product.title }
                p { _class "text-xl font-medium"; money product.price }
                if product.finishes.Head.name = "Standard" then hidden "photo" product.slug
                else
                    fieldset {
                        legend {
                            _class "mb-2 font-semibold"; "Color: "
                            for finish in product.finishes do
                                span { _dataShow $"$_finish === '{finish.photo}'"; finish.name }
                        }
                        for finish in product.finishes do
                            fveColorSwatch {
                                _name "photo"; _value finish.photo; _ariaLabel finish.name; _swatch finish.color
                                _checked (selected.photo.Equals finish.photo)
                                _dataOn ("change", "$_finish = el.value")
                            }
                    }
                fieldset {
                    _class "flex flex-wrap gap-2"
                    legend { _class "mb-3 font-semibold"; "Size" }
                    for size in product.sizes do
                        label {
                            _class "relative grid min-h-[var(--fve-control-min-height)] min-w-12 cursor-pointer place-items-center rounded-md border border-[var(--fve-border)] px-[var(--fve-control-padding-inline)] has-checked:border-current has-checked:bg-[var(--fve-brand-subtle)] has-focus-visible:outline-2 has-disabled:cursor-not-allowed has-disabled:line-through has-disabled:opacity-50"
                            input { _class "sr-only"; _type "radio"; _name "size"; _value size; _checked (size.Equals currentSize); _disabled (not (available product size)) }
                            size
                        }
                }
                div { _class "grid gap-2 font-semibold"; label { _for "quantity"; "Quantity" }; fveNumberInput { _id "quantity"; _name "quantity"; _value "1"; _attr("min","1"); _attr("max","9"); _required true } }
                submit "Add to cart"
                p { _class muted; "Free shipping on orders of $100 or more. Free pickup at the Nantucket track." }
            }
        }
        h2 { _class "mt-16 text-2xl font-bold"; "You may also like" }
        cards [] (products |> List.filter (fun p -> p.category = product.category && p.slug <> product.slug) |> List.truncate 4)
    }

let private totals pickup items =
    let cost = shipping pickup items
    let row (caption:string) amount =
        div {
            _class ("flex flex-wrap justify-between gap-2" + (if caption = "Total" then " text-lg font-bold" else ""))
            dt { caption }; dd { money amount }
        }
    dl {
        _class "grid gap-3 border-t border-[var(--fve-border)] pt-4 tabular-nums"
        row "Subtotal" (subtotal items)
        row (if pickup then "Track pickup" else "Shipping") cost
        row "Total" (subtotal items + cost)
    }

let private lines editable (items:Line list) =
    div {
        _class "grid min-w-0 gap-6"
        for line in items do
            let product,finish = variant line.photo |> Option.get
            div {
                if editable then _id ("cart-" + line.photo + "-" + line.size.Replace("/", "-"))
                _class "flex flex-wrap items-start gap-4"
                div { _class "rounded-xl bg-mist-100 p-1"; photo line.photo "" "size-16 object-contain mix-blend-multiply" }
                div {
                    _class "min-w-0 flex-1 basis-40"
                    nav (itemPath product + "?color=" + line.photo + "&size=" + Uri.EscapeDataString line.size) product.title
                    p {
                        _class muted
                        if finish.name <> "Standard" then finish.name + " · "
                        line.size
                    }
                    if editable then
                        p { _class muted; money product.price + " each" }
                        form {
                            _class "mt-3 flex flex-wrap items-center gap-2"; _method "post"; _action (root + "/cart")
                            hidden "photo" line.photo; hidden "size" line.size; hidden "action" "update"
                            _dataOn("input", "if (el.checkValidity()) el.requestSubmit()")
                            _dataOn("submit", """
evt.preventDefault();
const remove = evt.submitter?.value === 'remove';
const path = el.getAttribute('action') + (remove ? '?remove=1' : '');
const version = el.editVersion = (el.editVersion || 0) + 1;
const send = () => el.isConnected && version === el.editVersion && @post(path, {contentType:'form', requestCancellation:'disabled', retry:'never'});
document.shopCartRequest = (document.shopCartRequest || Promise.resolve()).then(send, send);
                            """)
                            fveNumberInput {
                                _ariaLabel (product.title + " quantity"); _name "quantity"; _value (string line.quantity)
                                _attr("min","1"); _attr("max","9"); _required true
                                // A newer quantity may already be typed when this patch arrives.
                                _dataPreserveAttr "value"
                            }
                            fveButton {
                                _type "submit"; _name "remove"; _value "remove"; _attr("formnovalidate", "")
                                _ariaLabel ("Remove " + product.title + ", " + finish.name + ", " + line.size)
                                _data ("fve-hint", "Remove from cart"); _variant ButtonVariant.Ghost; _padding Padding.Uniform
                                fveIcon { _name IconName.Trash; _size Size.Medium }
                            }
                        }
                    else p { _class muted; $"{line.quantity} × {money product.price}" }
                }
                strong { money (decimal line.quantity * product.price) }
            }
    }

let private emptyCart = div { _class "grid justify-items-start gap-6"; p { "Your cart is empty." }; action "/shop" "Shop all" }
let cartCount (state:Session) =
    let count = state.cart |> List.sumBy _.quantity
    span { _id "cart-count"; _ariaLive "polite"; $"Cart ({count})" }

let cartPage (state:Session) =
    section {
        _id "shopping-cart"; _class area
        h1 { _class title; "Shopping cart" }
        div {
            _class split
            if state.cart.IsEmpty then emptyCart
            else
                lines true state.cart
                aside {
                    _class "grid content-start gap-5"
                    h2 { _class "text-xl font-bold"; "Order summary" }
                    totals false state.cart
                    action "/checkout" "Checkout"
                    fveLink {
                        _variant LinkVariant.Plain
                        _href (root + "/shop"); _class "font-semibold hover:underline underline-offset-4"
                        _dataPreserveAttr "href"
                        _dataInit "el.search = sessionStorage.getItem('ackmx-shop') || ''"
                        "Continue shopping"
                    }
                }
        }
    }

let private checkoutField key caption kind (value:string) =
    label {
        _class "grid min-w-0 gap-2 font-semibold"
        text caption
        fveInput { _type (kind:InputType); _name key; _value value; _required true; _maxlength 120 }
    }

let shippingLocation city region zip =
    div {
        _id "shipping-location"
        _class "grid min-w-0 gap-4"
        checkoutField "city" "City" InputType.Text city
        checkoutField "region" "State" InputType.Text region
        checkoutField "zip" "ZIP code" InputType.Text zip
    }

let private shippingStreet (street:string) =
    div {
        _class "grid min-w-0 gap-2"
        label { _for "shipping-street"; _class "font-semibold"; "Street address" }
        fveInput {
            _id "shipping-street"; _name "street"; _value street; _required true; _maxlength 120
            _placeholder "Type Demo or enter an address"
            fveInputSuggestions {
                for key, address in sampleAddresses do
                    let locality = $"{address.city}, {address.region} {address.zip}"
                    fveInputSuggestion {
                        _value address.street
                        _label (address.street + ", " + locality)
                        _data ("address", key)
                        strong { address.street }
                        span { _class ("block text-sm " + muted); locality }
                    }
                fveInputSuggestionsFooter { "Sample addresses" }
            }
        }
    }

let checkoutPage (state:Session) (get:string -> string) =
    let pickup = get "delivery" = "pickup"
    section {
        _class area
        h1 { _class title; "Guest checkout" }
        if state.cart.IsEmpty then emptyCart
        else
            form {
                _class split; _method "post"; _action (root + "/checkout"); post
                _dataSignals ("_pickup", if pickup then "true" else "false")
                hidden "revision" state.revision
                div {
                    _class "grid min-w-0 content-start gap-5"
                    p { "Demo only. Use fictional contact details. No payment is taken and nothing will be sent." }
                    checkoutField "name" "Full name" InputType.Text (get "name")
                    checkoutField "email" "Email" InputType.Email (get "email")
                    fieldset {
                        _class "flex flex-wrap gap-5"
                        legend { _class "mb-3 font-bold"; "Delivery" }
                        for value, caption in ["ship","Ship to address"; "pickup","Free track pickup"] do
                            label {
                                input { _type "radio"; _name "delivery"; _value value; _checked ((value = "pickup") = pickup); _dataOn("change", "$_pickup = el.value === 'pickup'") }
                                " " + caption
                            }
                    }
                    fieldset {
                        _class "grid min-w-0 gap-4"; _dataShow "!$_pickup"; _dataAttr("disabled", "$_pickup"); _disabled pickup
                        _dataOn ("input", "el.lookup?.abort()")
                        _dataOn ("fve-input-suggestion", $"el.lookup?.abort(); @get('{root}/checkout/address/' + evt.detail.option.dataset.address, {{filterSignals:{{exclude:/.*/}}, requestCancellation:el.lookup = new AbortController(), retry:'never'}})")
                        shippingStreet (get "street")
                        shippingLocation (get "city") (get "region") (get "zip")
                    }
                    Filters.selectField "payment" "Simulated payment" ["approved","Demo card · Approve"; "declined","Demo card · Decline"] (if get "payment" = "declined" then "declined" else "approved")
                }
                aside {
                    _class "grid min-w-0 content-start gap-6"
                    h2 { _class "text-xl font-bold"; "Order summary" }
                    lines false state.cart
                    for isPickup in [false; true] do
                        div {
                            if isPickup <> pickup then _style "display:none"
                            _dataShow (if isPickup then "$_pickup" else "!$_pickup")
                            totals isPickup state.cart
                        }
                    submit "Place demo order"
                    nav "/cart" "Edit cart"
                }
            }
    }

let orders (state:Session) =
    section {
        _class (area + " grid justify-items-start gap-6")
        h1 { _class title; "Your orders" }
        p { _class muted; "Your five latest demo orders on this browser." }
        if state.orders.IsEmpty then p { "No orders yet." }
        for order in state.orders do
            div {
                _class "flex w-full flex-wrap justify-between gap-3 border-b border-[var(--fve-border)] pb-5"
                nav ("/orders/" + order.id) ("Order #" + order.id[..9])
                order.date
                money (subtotal order.items + shipping order.pickup order.items)
            }
        action "/shop" "Shop all"
    }

let orderPage confirmed (order:Order) =
    section {
        _class area
        h1 { _class title; if confirmed then "Order confirmed" else "Order details" }
        p { _class "mt-4"; $"Demo order #{order.id[..9]} · {order.date}" }
        div {
            _class split
            lines false order.items
            aside {
                _class "grid content-start gap-5"
                strong { if order.pickup then "Preparing for pickup · Nantucket track" else "Preparing for shipment" }
                totals order.pickup order.items
                nav "/orders" "View all orders"
            }
        }
    }

let metadata canonical (heading:string) =
    fragment {
        Html.title { _id "store-title"; heading + " · ACKMX" }
        Html.link { _id "store-canonical"; _rel "canonical"; _href canonical }
    }

let feedback (error:string) =
    div {
        _id "store-feedback"; _role "alert"; _tabindex -1
        if error <> "" then p { _class (wrap + " pt-6 font-bold text-red-700 dark:text-red-300"); error }
    }

let mainContent error (content:HtmlElement) =
    main {
        _id "main-content"; _class "flex-1 outline-none"; _tabindex -1
        feedback error
        content
    }

let document canonical stylesheet appScript nonce (state:Session) (heading:string) (error:string) (content:HtmlElement) =
    let brand =
        fveLink {
            _variant LinkVariant.Plain
            _href root; _class "inline-flex shrink-0 items-center gap-3"
            img { _src "/examples/assets/images/ackmx/ackmx.svg"; _alt ""; _class "h-8 w-auto dark:invert" }
            span { _class "text-sm font-black tracking-[0.18em]"; "ACKMX" }
        }
    html {
        _lang "en"
        for token in Option.toList nonce do _attr("data-nonce",token)
        head {
            meta { _charset "utf-8" }
            meta { _name "viewport"; _content "width=device-width, initial-scale=1" }
            metadata canonical heading
            Html.link { _rel "icon"; _href "/examples/assets/images/ackmx/favicon.svg"; _type "image/svg+xml" }
            ColorMode.assetsWithNonce "ackmx-appearance" ColorMode.System nonce
            Html.link { _rel "stylesheet"; _href stylesheet }
            script { _type "module"; _src appScript }
        }
        body {
            _class (ComponentsTheme.className theme + " flex min-h-dvh flex-col bg-white font-sans text-sm text-[var(--fve-text)] antialiased dark:bg-mist-950 [overflow-wrap:anywhere]")
            _attr ("data-example-viewer", "true")
            _dataInit "history.scrollRestoration = 'manual'; window.renderedPageUrl = location.pathname + location.search"
            // A shorter page can clamp scroll between the content patch and its history commit.
            _dataOn("scroll", ["window"; "throttle.100ms"], """
if (window.renderedPageUrl === location.pathname + location.search &&
    new URL(document.getElementById('store-canonical').href).pathname === location.pathname) {
    history.replaceState({scrollY:window.scrollY}, '');
}
            """)
            _dataOn("popstate", ["window"], """
window.fveNavigationRequest?.abort();
document.getElementById('shop-filters')?.pending?.abort();
if (window.renderedPageUrl !== location.pathname + location.search) {
    window.fveNavigationRequest = new AbortController();
    @get(location.href, {headers:{'X-FVE-Restore':'1'}, filterSignals:{exclude:/.*/}, requestCancellation:window.fveNavigationRequest, retry:'never'});
}
            """)
            _dataOn("click", ["capture"], "if (evt.target.closest('a[data-fve-link-navigation]') && !evt.ctrlKey && !evt.metaKey && !evt.altKey && !evt.shiftKey && evt.button === 0) document.getElementById('shop-filters')?.pending?.abort()")
            header {
                _class "sticky top-0 z-30 border-b border-mist-200 bg-white/95 backdrop-blur dark:border-mist-800 dark:bg-mist-950/95 max-sm:static"
                div {
                    _class (wrap + " flex min-h-14 flex-wrap items-center gap-x-6 gap-y-3 py-3")
                    brand
                    Html.nav {
                        _class "order-last flex w-full flex-wrap gap-x-5 gap-y-2 lg:order-none lg:w-auto"
                        nav "/shop" "Shop all"
                        for category in categories do nav (categoryUrl category) category
                    }
                    div {
                        _class "ml-auto flex flex-wrap items-center gap-3"
                        nav "/orders" "Orders"
                        fveLink { _variant LinkVariant.Plain; _href (root + "/cart"); _class "font-semibold hover:underline underline-offset-4"; cartCount state }
                        a {
                            _href "https://github.com/meiermade/FSharp.ViewEngine/tree/main/sln/src/Example/Example.Ecommerce"
                            _ariaLabel "View example source on GitHub"
                            fveIcon { _name IconName.GitHub; _size Size.Medium }
                        }
                    }
                }
            }
            mainContent error content
            footer {
                _class "border-t border-mist-200 bg-mist-50 dark:border-mist-800 dark:bg-mist-900"
                div {
                    _class (wrap + " flex flex-wrap justify-between gap-8 py-12")
                    div {
                        brand
                        p { _class (muted + " mt-4 max-w-xs"); "Nantucket Motocross · Apparel and riding gear for days at the track." }
                    }
                    div { _class "grid content-start gap-3"; nav "/shop" "Shop all"; nav "/orders" "Orders"; nav "/cart" "Shopping cart" }
                    div {
                        _class "grid content-start justify-items-start gap-3"
                        button { _type "button"; _dataOn("click", "window.fveColorMode.set(document.documentElement.classList.contains('dark') ? 'light' : 'dark')"); "Switch theme" }
                        form { _method "post"; _action (root + "/reset"); post; button { "Reset demo" } }
                    }
                }
            }
        }
    }
