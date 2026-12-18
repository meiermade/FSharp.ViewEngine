namespace FSharp.ViewEngine.Components

open FSharp.ViewEngine
open type Html

module internal Carousel =
    let render attributes (children:HtmlElement list) =
        let thumbnails = attributes |> List.choose (fun (a:HtmlAttribute) -> if a.Name = "thumbnail" then ValueOption.toOption a.Value else None)
        if not thumbnails.IsEmpty && thumbnails.Length <> children.Length then
            invalidArg "attributes" "Supply one thumbnail per slide or none."
        let control (name:string) (symbol:string) =
            button {
                _type "button"; _ariaLabel name
                _class "size-10 shrink-0 rounded-full border border-[var(--fve-border)] text-xl hover:bg-[var(--fve-surface-subtle)]"
                symbol
            }
        ComponentElement.render "fve-carousel"
            [_role "group"; _attr("aria-roledescription", "carousel"); _class "block min-w-0 w-full"]
            (ComponentHtml.safeAttributes ["thumbnail"] attributes) [
                div {
                    _class "flex snap-x snap-mandatory overflow-x-auto motion-safe:scroll-smooth [scrollbar-width:none]"
                    for index, slide in List.indexed children do
                        div {
                            _class "min-w-0 w-full shrink-0 snap-center snap-always"
                            _role "group"; _attr("aria-roledescription", "slide"); _ariaLabel $"{index+1} of {children.Length}"
                            slide
                        }
                }
                if children.Length > 1 then
                    div {
                        _class "mt-3 flex items-center justify-center gap-2"
                        control "Previous slide" "‹"
                        div {
                            _class "flex min-w-0 flex-wrap justify-center gap-1"
                            for index in 0 .. children.Length - 1 do
                                button {
                                    _type "button"; _ariaLabel $"Show slide {index+1}"
                                    _class "grid place-items-center rounded-md aria-current:ring-2 aria-current:ring-[var(--fve-brand-ring)]"
                                    Datastar._dataPreserveAttr "aria-current"
                                    if index = 0 then _attr("aria-current", "true")
                                    if thumbnails.IsEmpty then
                                        span { _class "m-2 size-2 rounded-full bg-current" }
                                    else
                                        img { _class "size-12 rounded-md object-cover"; _src thumbnails[index]; _alt "" }
                                }
                        }
                        control "Next slide" "›"
                    }
            ]

/// <category>carousel</category>
[<AutoOpen>]
module CarouselDsl =
    type Html with
        /// Optional preview image. Supply in slide order.
        static member _thumbnail(value:string) = Html._attr("thumbnail", value)
    /// A horizontally snapping list. Each direct child is one slide.
    let fveCarousel = ComponentElementBuilder(Carousel.render)
