namespace Example.Ecommerce.Components

open FSharp.ViewEngine
open type Html

/// Native popover surface. The owning control supplies semantics, sizing and focus behavior.
module internal PopoverPanel =
    let start = "block-end span-inline-end"
    let finish = "block-end span-inline-start"

    let attributes anchor (area:string) style classes =
        let gap = if area.StartsWith("inline-") then "mx-2 my-0" else "mx-0 my-2"
        let placement =
            [ for name in Option.toList anchor do $"position-anchor:{name}"
              $"position-area:{area}"
              if area = "block-end span-all" then "position-try-fallbacks:flip-block, span-all"
              else "position-try-fallbacks:flip-block, flip-inline, flip-block flip-inline"
              if style <> "" then style ]
        [ _popover "auto"
          _style (String.concat ";" placement)
          _class (ComponentHtml.classes [
              Panel.surface
              "fve-popup fixed inset-auto z-30 rounded-[var(--fve-radius-control)] border border-[var(--fve-border)] in-[dialog]:[--fve-internal-surface:var(--fve-surface-subtle)] text-[var(--fve-text)] shadow-lg outline-none forced-colors:border-[CanvasText] [&:popover-open]:backdrop:bg-transparent"
              gap
              classes ]) ]
