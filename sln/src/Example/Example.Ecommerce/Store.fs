module Example.Ecommerce.Store

open System
open System.Globalization

let root = "/examples/ecommerce"
let image key = "/examples/assets/images/ackmx/" + key + ".webp"
let money (amount:decimal) = amount.ToString("C2", CultureInfo.GetCultureInfo "en-US")

type Finish = { name:string; color:string; photo:string }
type Product = { slug:string; title:string; category:string; productType:string; price:decimal; sizes:string list; finishes:Finish list }
let categories = ["Apparel"; "Riding gear"]
let private clothing = ["S"; "M"; "L"; "XL"; "2XL"]
let private single = ["One size"]
let private item category sizes productType title price variants =
    let finishes = variants |> List.map (fun (photo,name,color) -> { name=name; color=color; photo=photo })
    { slug=finishes.Head.photo; title=title; category=category; productType=productType; price=price; sizes=sizes; finishes=finishes }
let private apparel = item "Apparel" clothing
let private hat kind name photo color hex = item "Apparel" single kind name 28M [photo,color,hex]
let private gear kind sizes title price key = item "Riding gear" sizes kind title price [key,"Standard","#27272a"]
let products =
    [ apparel "T-shirts" "Race Team Tee" 32M ["race-black","Washed black","#27272a"; "race-bone","Bone","#e8e1d5"]
      hat "Hats" "Pit Crew Snapback" "snapback" "Black" "#121212"
      gear "Helmets" clothing "Bell MX-9 Mips Helmet" 169.95M "bell-mx-9-mips"
      apparel "T-shirts" "Island Crest Tee" 32M ["crest-red","Faded red","#aa3539"; "crest-navy","Navy","#202a43"]
      apparel "T-shirts" "Checkered Flag Tee" 34M ["checker","Black","#191919"]
      apparel "T-shirts" "Podium Tee" 32M ["gold","Gold","#efa925"]
      hat "Hats" "Two-Tone Trucker" "two-tone" "Sand" "#ddc197"
      hat "Hats" "Crest Trucker" "trucker" "Red" "#d32a36"
      hat "Beanies" "Trackside Beanie" "beanie" "Charcoal" "#414141"
      apparel "Crewnecks" "Club Crewneck" 58M ["forest","Forest","#284538"]
      apparel "Crewnecks" "Racing Crewneck" 58M ["grey","Heather grey","#b5b5b5"]
      apparel "Hoodies" "Team Hoodie" 68M ["navy","Navy","#182439"]
      apparel "Hoodies" "Speedway Hoodie" 68M ["cream","Cream","#efe3ce"]
      apparel "Hoodies" "Nantucket Motocross Hoodie" 68M ["hoodie","Charcoal","#363536"]
      apparel "Long sleeves" "Crest Long Sleeve" 42M ["long-sleeve","Dark heather","#3f3e40"]
      apparel "Long sleeves" "Club Long Sleeve" 42M ["comfort-long-sleeve-front","Stone grey","#a69e95"]
      apparel "Long sleeves" "Track Long Sleeve" 42M ["charcoal","Charcoal","#464646"]
      apparel "Long sleeves" "Race Long Sleeve" 42M ["white","White","#ffffff"]
      gear "Helmets" clothing "Bell Moto-9S Flex Helmet" 619.95M "bell-moto-9s-flex"
      gear "Goggles" single "SCOTT Fury Goggles" 79.95M "scott-fury-goggle"
      gear "Protective equipment" clothing "CASeD Protective Long Sleeve" 149M "cased-inner-protective-long-sleeve"
      gear "Protective equipment" clothing "CASeD Protective Pants" 149M "cased-inner-protective-pants"
      gear "Boots" ["7";"8";"9";"10";"11";"12"] "Alpinestars Tech 3 Boots" 269.95M "alpinestars-tech-3"
      gear "Boots" ["7";"8";"9";"10";"11";"12"] "Alpinestars Tech 7 Boots" 499.95M "alpinestars-tech-7"
      gear "Gloves" clothing "Fox Dirtpaw Gloves" 39.95M "fox-dirtpaw-gloves"
      gear "Jerseys" clothing "Fox 180 Noble Jersey" 44.95M "fox-180-noble-jersey"
      gear "Pants" ["28";"30";"32";"34";"36"] "Fox 180 Noble Pants" 144.95M "fox-180-noble-pants"
      gear "Socks" ["S/M";"L/XL"] "Fox 180 Kairos Socks" 24.95M "fox-180-kairos-socks" ]

let variant photo =
    products |> List.tryPick (fun product ->
        product.finishes |> List.tryFind (fun f -> f.photo = photo) |> Option.map (fun f -> product,f))
let available (product:Product) size = product.sizes |> List.contains size && size <> "2XL"

type Line = { photo:string; size:string; quantity:int }
type Order = { id:string; date:string; pickup:bool; items:Line list }
type Session = { cart:Line list; orders:Order list; revision:string }
let initial = { cart=[]; orders=[]; revision="new" }
let subtotal lines =
    lines |> List.sumBy (fun line ->
        let product,_ = variant line.photo |> Option.get
        decimal line.quantity * product.price)
let shipping pickup lines = if pickup || subtotal lines >= 100M then 0M else 8M

let changeCart action (get:string -> string) (state:Session) =
    let photo, size = get "photo", get "size"
    let same (line:Line) = line.photo = photo && line.size = size
    let current = state.cart |> List.tryFind same
    let rest = state.cart |> List.filter (same >> not)
    match action, current, variant photo, Int32.TryParse(get "quantity") with
    | "remove", Some _, _, _ -> Ok { state with cart=rest }
    | ("add" | "update"), _, Some (product,_), (true, qty) when available product size && qty >= 1 && qty <= 9 ->
        let count = if action = "add" then qty + (current |> Option.map _.quantity |> Option.defaultValue 0) else qty
        if count > 9 then Error "You can add up to nine of each option. Change the quantity in your cart."
        elif current.IsSome then Ok { state with cart=state.cart |> List.map (fun line -> if same line then { line with quantity=count } else line) }
        elif action <> "add" then Error "This item is no longer in the cart."
        elif rest.Length >= 10 then Error "The demo cart holds ten different items. Remove one to continue."
        else Ok { state with cart={ photo=photo; size=size; quantity=count } :: rest }
    | _ -> Error "Choose an available size and a quantity between 1 and 9."

type Address = { street:string; city:string; region:string; zip:string }

let sampleAddresses =
    [ "island", { street="12 Demo Lane"; city="Nantucket"; region="MA"; zip="02554" }
      "harbor", { street="18 Demo Drive"; city="Newport"; region="RI"; zip="02840" }
      "trail", { street="24 Demo Trail"; city="Portland"; region="ME"; zip="04101" } ]

let checkout (get:string -> string) (state:Session) =
    let pickup = get "delivery" = "pickup"
    let blank key = String.IsNullOrWhiteSpace(get key)
    if state.cart.IsEmpty || get "revision" <> state.revision then Error "Your cart changed. Review it before placing an order."
    elif blank "name" || not (Net.Mail.MailAddress.TryCreate(get "email") |> fst) then Error "Enter a name and a valid email address."
    elif not pickup && (get "delivery" <> "ship" || List.exists blank ["street";"city";"region";"zip"]) then Error "Complete your shipping address or select pickup."
    elif get "payment" <> "approved" then Error "The demo payment was declined. Choose the approved demo payment and try again."
    else
        // Concurrent tabs can submit the same protected snapshot. Each cart revision identifies one order.
        let order = { id=state.revision; date=DateTime.UtcNow.ToString("MMM d, yyyy", CultureInfo.InvariantCulture); pickup=pickup; items=state.cart }
        Ok { state with cart=[]; orders=order :: (state.orders |> List.truncate 4) }
