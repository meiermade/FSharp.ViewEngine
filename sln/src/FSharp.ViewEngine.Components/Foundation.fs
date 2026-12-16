namespace FSharp.ViewEngine.Components

open System
open System.Text
open System.Text.RegularExpressions
open FSharp.ViewEngine
open type Html
open type Datastar

/// <category>theming</category>
[<RequireQualifiedAccess>]
type BaseColor =
    | Slate | Gray | Zinc | Neutral | Stone | Mauve | Olive | Mist | Taupe

/// <category>theming</category>
[<RequireQualifiedAccess>]
type PrimaryColor =
    | Red | Orange | Amber | Yellow | Lime | Green | Emerald | Teal | Cyan | Sky | Blue | Indigo | Violet | Purple | Fuchsia | Pink | Rose | Slate | Gray | Zinc | Neutral | Stone | Mauve | Olive | Mist | Taupe

module private ThemeClasses =
    let private normalize (value:string) = Regex.Replace(value, "\\s+", " ").Trim()

    let foundation = normalize """
        fve-components [color-scheme:light] dark:not-data-[fve-color-mode=light]:[color-scheme:dark] [.dark_&:not([data-fve-color-mode=light])]:[color-scheme:dark] [&.dark]:[color-scheme:dark] data-[fve-color-mode=dark]:[color-scheme:dark] data-[fve-color-mode=light]:[color-scheme:light]
        [--fve-hover-wash:light-dark(#0000000d,#ffffff1a)] [--fve-pressed-wash:light-dark(#0000001a,#ffffff26)]
        [--fve-overlay-backdrop:oklch(13%_0.028_261.692/55%)]
        [--fve-positive-subtle:oklch(96.2%_0.044_156.743)] [--fve-positive-text:oklch(44.8%_0.119_151.328)] [--fve-positive-ring:oklch(72.3%_0.219_149.579)]
        [--fve-warning-subtle:oklch(97.3%_0.071_103.193)] [--fve-warning-text:oklch(47.6%_0.114_61.907)] [--fve-warning-ring:oklch(76.9%_0.188_70.08)]
        [--fve-critical-subtle:oklch(97.1%_0.013_17.38)] [--fve-critical-solid:oklch(57.7%_0.245_27.325)] [--fve-critical-hover:oklch(50.5%_0.213_27.518)] [--fve-critical-active:oklch(44.4%_0.177_26.899)] [--fve-critical-text:oklch(44.4%_0.177_26.899)] [--fve-critical-ring:oklch(63.7%_0.237_25.331)]
        [--fve-info-subtle:oklch(97%_0.014_254.604)] [--fve-info-text:oklch(48.8%_0.243_264.376)] [--fve-info-ring:oklch(62.3%_0.214_259.815)]
        [--fve-radius-control:0.5rem] [--fve-radius-panel:0.75rem]
        [--fve-popup-active-background:var(--fve-brand-solid)] [--fve-popup-active-text:white]
        dark:not-data-[fve-color-mode=light]:[--fve-popup-active-background:var(--fve-brand-text)] dark:not-data-[fve-color-mode=light]:[--fve-popup-active-text:var(--fve-surface)]
        [.dark_&:not([data-fve-color-mode=light])]:[--fve-popup-active-background:var(--fve-brand-text)] [.dark_&:not([data-fve-color-mode=light])]:[--fve-popup-active-text:var(--fve-surface)]
        [&.dark]:[--fve-popup-active-background:var(--fve-brand-text)] [&.dark]:[--fve-popup-active-text:var(--fve-surface)]
        data-[fve-color-mode=dark]:[--fve-popup-active-background:var(--fve-brand-text)] data-[fve-color-mode=dark]:[--fve-popup-active-text:var(--fve-surface)]
        --fve-positive-subtle:oklch(26.6%_0.065_152.934) [.dark_&:not([data-fve-color-mode=light])]:[--fve-positive-subtle:oklch(26.6%_0.065_152.934)] [&.dark]:[--fve-positive-subtle:oklch(26.6%_0.065_152.934)] data-[fve-color-mode=dark]:[--fve-positive-subtle:oklch(26.6%_0.065_152.934)]
        --fve-positive-text:oklch(87.1%_0.15_154.449) [.dark_&:not([data-fve-color-mode=light])]:[--fve-positive-text:oklch(87.1%_0.15_154.449)] [&.dark]:[--fve-positive-text:oklch(87.1%_0.15_154.449)] data-[fve-color-mode=dark]:[--fve-positive-text:oklch(87.1%_0.15_154.449)]
        --fve-warning-subtle:oklch(27.9%_0.077_45.635) [.dark_&:not([data-fve-color-mode=light])]:[--fve-warning-subtle:oklch(27.9%_0.077_45.635)] [&.dark]:[--fve-warning-subtle:oklch(27.9%_0.077_45.635)] data-[fve-color-mode=dark]:[--fve-warning-subtle:oklch(27.9%_0.077_45.635)]
        --fve-warning-text:oklch(90.5%_0.182_98.111) [.dark_&:not([data-fve-color-mode=light])]:[--fve-warning-text:oklch(90.5%_0.182_98.111)] [&.dark]:[--fve-warning-text:oklch(90.5%_0.182_98.111)] data-[fve-color-mode=dark]:[--fve-warning-text:oklch(90.5%_0.182_98.111)]
        --fve-critical-subtle:oklch(25.8%_0.092_26.042) [.dark_&:not([data-fve-color-mode=light])]:[--fve-critical-subtle:oklch(25.8%_0.092_26.042)] [&.dark]:[--fve-critical-subtle:oklch(25.8%_0.092_26.042)] data-[fve-color-mode=dark]:[--fve-critical-subtle:oklch(25.8%_0.092_26.042)]
        --fve-critical-text:oklch(80.8%_0.114_19.571) [.dark_&:not([data-fve-color-mode=light])]:[--fve-critical-text:oklch(80.8%_0.114_19.571)] [&.dark]:[--fve-critical-text:oklch(80.8%_0.114_19.571)] data-[fve-color-mode=dark]:[--fve-critical-text:oklch(80.8%_0.114_19.571)]
        --fve-info-subtle:oklch(28.2%_0.091_267.935) [.dark_&:not([data-fve-color-mode=light])]:[--fve-info-subtle:oklch(28.2%_0.091_267.935)] [&.dark]:[--fve-info-subtle:oklch(28.2%_0.091_267.935)] data-[fve-color-mode=dark]:[--fve-info-subtle:oklch(28.2%_0.091_267.935)]
        --fve-info-text:oklch(80.9%_0.105_251.813) [.dark_&:not([data-fve-color-mode=light])]:[--fve-info-text:oklch(80.9%_0.105_251.813)] [&.dark]:[--fve-info-text:oklch(80.9%_0.105_251.813)] data-[fve-color-mode=dark]:[--fve-info-text:oklch(80.9%_0.105_251.813)]
    """

    // Keep complete utilities in the installed source so Tailwind can discover every palette.
    let surface = function
        | BaseColor.Slate ->
            "fve-base-slate [--fve-background:light-dark(var(--color-slate-50),var(--color-slate-950))] [--fve-surface:light-dark(var(--color-white),var(--color-slate-900))] [--fve-surface-subtle:light-dark(var(--color-slate-100),var(--color-slate-800))] [--fve-surface-hover:light-dark(var(--color-slate-100),var(--color-slate-800))] [--fve-surface-active:light-dark(var(--color-slate-200),var(--color-slate-700))] [--fve-text:light-dark(var(--color-slate-950),var(--color-slate-100))] [--fve-muted-text:light-dark(var(--color-slate-600),var(--color-slate-300))] [--fve-border:light-dark(var(--color-slate-300),var(--color-slate-700))] [--fve-neutral-subtle:light-dark(var(--color-slate-100),var(--color-slate-800))] [--fve-neutral-text:light-dark(var(--color-slate-700),var(--color-slate-200))] [--fve-neutral-ring:var(--color-slate-400)]"
        | BaseColor.Gray ->
            "fve-base-gray [--fve-background:light-dark(var(--color-gray-50),var(--color-gray-900))] [--fve-surface:light-dark(var(--color-white),color-mix(in_oklch,var(--color-gray-900),var(--color-gray-800)))] [--fve-surface-subtle:light-dark(var(--color-gray-100),var(--color-gray-800))] [--fve-surface-hover:light-dark(var(--color-gray-100),var(--color-gray-800))] [--fve-surface-active:light-dark(var(--color-gray-200),var(--color-gray-700))] [--fve-text:light-dark(var(--color-gray-950),var(--color-gray-100))] [--fve-muted-text:light-dark(var(--color-gray-600),var(--color-gray-300))] [--fve-border:light-dark(var(--color-gray-300),var(--color-gray-700))] [--fve-neutral-subtle:light-dark(var(--color-gray-100),var(--color-gray-800))] [--fve-neutral-text:light-dark(var(--color-gray-700),var(--color-gray-200))] [--fve-neutral-ring:var(--color-gray-400)]"
        | BaseColor.Zinc ->
            "fve-base-zinc [--fve-background:light-dark(var(--color-zinc-50),var(--color-zinc-950))] [--fve-surface:light-dark(var(--color-white),var(--color-zinc-900))] [--fve-surface-subtle:light-dark(var(--color-zinc-100),var(--color-zinc-800))] [--fve-surface-hover:light-dark(var(--color-zinc-100),var(--color-zinc-800))] [--fve-surface-active:light-dark(var(--color-zinc-200),var(--color-zinc-700))] [--fve-text:light-dark(var(--color-zinc-950),var(--color-zinc-100))] [--fve-muted-text:light-dark(var(--color-zinc-600),var(--color-zinc-300))] [--fve-border:light-dark(var(--color-zinc-300),var(--color-zinc-700))] [--fve-neutral-subtle:light-dark(var(--color-zinc-100),var(--color-zinc-800))] [--fve-neutral-text:light-dark(var(--color-zinc-700),var(--color-zinc-200))] [--fve-neutral-ring:var(--color-zinc-400)]"
        | BaseColor.Neutral ->
            "fve-base-neutral [--fve-background:light-dark(var(--color-neutral-50),var(--color-neutral-950))] [--fve-surface:light-dark(var(--color-white),var(--color-neutral-900))] [--fve-surface-subtle:light-dark(var(--color-neutral-100),var(--color-neutral-800))] [--fve-surface-hover:light-dark(var(--color-neutral-100),var(--color-neutral-800))] [--fve-surface-active:light-dark(var(--color-neutral-200),var(--color-neutral-700))] [--fve-text:light-dark(var(--color-neutral-950),var(--color-neutral-100))] [--fve-muted-text:light-dark(var(--color-neutral-600),var(--color-neutral-300))] [--fve-border:light-dark(var(--color-neutral-300),var(--color-neutral-700))] [--fve-neutral-subtle:light-dark(var(--color-neutral-100),var(--color-neutral-800))] [--fve-neutral-text:light-dark(var(--color-neutral-700),var(--color-neutral-200))] [--fve-neutral-ring:var(--color-neutral-400)]"
        | BaseColor.Stone ->
            "fve-base-stone [--fve-background:light-dark(var(--color-stone-50),var(--color-stone-950))] [--fve-surface:light-dark(var(--color-white),var(--color-stone-900))] [--fve-surface-subtle:light-dark(var(--color-stone-100),var(--color-stone-800))] [--fve-surface-hover:light-dark(var(--color-stone-100),var(--color-stone-800))] [--fve-surface-active:light-dark(var(--color-stone-200),var(--color-stone-700))] [--fve-text:light-dark(var(--color-stone-950),var(--color-stone-100))] [--fve-muted-text:light-dark(var(--color-stone-600),var(--color-stone-300))] [--fve-border:light-dark(var(--color-stone-300),var(--color-stone-700))] [--fve-neutral-subtle:light-dark(var(--color-stone-100),var(--color-stone-800))] [--fve-neutral-text:light-dark(var(--color-stone-700),var(--color-stone-200))] [--fve-neutral-ring:var(--color-stone-400)]"
        | BaseColor.Mauve ->
            "fve-base-mauve [--fve-background:light-dark(var(--color-mauve-50),var(--color-mauve-950))] [--fve-surface:light-dark(var(--color-white),var(--color-mauve-900))] [--fve-surface-subtle:light-dark(var(--color-mauve-100),var(--color-mauve-800))] [--fve-surface-hover:light-dark(var(--color-mauve-100),var(--color-mauve-800))] [--fve-surface-active:light-dark(var(--color-mauve-200),var(--color-mauve-700))] [--fve-text:light-dark(var(--color-mauve-950),var(--color-mauve-100))] [--fve-muted-text:light-dark(var(--color-mauve-600),var(--color-mauve-300))] [--fve-border:light-dark(var(--color-mauve-300),var(--color-mauve-700))] [--fve-neutral-subtle:light-dark(var(--color-mauve-100),var(--color-mauve-800))] [--fve-neutral-text:light-dark(var(--color-mauve-700),var(--color-mauve-200))] [--fve-neutral-ring:var(--color-mauve-400)]"
        | BaseColor.Olive ->
            "fve-base-olive [--fve-background:light-dark(var(--color-olive-50),var(--color-olive-950))] [--fve-surface:light-dark(var(--color-white),var(--color-olive-900))] [--fve-surface-subtle:light-dark(var(--color-olive-100),var(--color-olive-800))] [--fve-surface-hover:light-dark(var(--color-olive-100),var(--color-olive-800))] [--fve-surface-active:light-dark(var(--color-olive-200),var(--color-olive-700))] [--fve-text:light-dark(var(--color-olive-950),var(--color-olive-100))] [--fve-muted-text:light-dark(var(--color-olive-600),var(--color-olive-300))] [--fve-border:light-dark(var(--color-olive-300),var(--color-olive-700))] [--fve-neutral-subtle:light-dark(var(--color-olive-100),var(--color-olive-800))] [--fve-neutral-text:light-dark(var(--color-olive-700),var(--color-olive-200))] [--fve-neutral-ring:var(--color-olive-400)]"
        | BaseColor.Mist ->
            "fve-base-mist [--fve-background:light-dark(var(--color-mist-50),var(--color-mist-950))] [--fve-surface:light-dark(var(--color-white),var(--color-mist-900))] [--fve-surface-subtle:light-dark(var(--color-mist-100),var(--color-mist-800))] [--fve-surface-hover:light-dark(var(--color-mist-100),var(--color-mist-800))] [--fve-surface-active:light-dark(var(--color-mist-200),var(--color-mist-700))] [--fve-text:light-dark(var(--color-mist-950),var(--color-mist-100))] [--fve-muted-text:light-dark(var(--color-mist-600),var(--color-mist-300))] [--fve-border:light-dark(var(--color-mist-300),var(--color-mist-700))] [--fve-neutral-subtle:light-dark(var(--color-mist-100),var(--color-mist-800))] [--fve-neutral-text:light-dark(var(--color-mist-700),var(--color-mist-200))] [--fve-neutral-ring:var(--color-mist-400)]"
        | BaseColor.Taupe ->
            "fve-base-taupe [--fve-background:light-dark(var(--color-taupe-50),var(--color-taupe-950))] [--fve-surface:light-dark(var(--color-white),var(--color-taupe-900))] [--fve-surface-subtle:light-dark(var(--color-taupe-100),var(--color-taupe-800))] [--fve-surface-hover:light-dark(var(--color-taupe-100),var(--color-taupe-800))] [--fve-surface-active:light-dark(var(--color-taupe-200),var(--color-taupe-700))] [--fve-text:light-dark(var(--color-taupe-950),var(--color-taupe-100))] [--fve-muted-text:light-dark(var(--color-taupe-600),var(--color-taupe-300))] [--fve-border:light-dark(var(--color-taupe-300),var(--color-taupe-700))] [--fve-neutral-subtle:light-dark(var(--color-taupe-100),var(--color-taupe-800))] [--fve-neutral-text:light-dark(var(--color-taupe-700),var(--color-taupe-200))] [--fve-neutral-ring:var(--color-taupe-400)]"

    let primary = function
        | PrimaryColor.Red ->
            "fve-theme-red [--fve-brand-subtle:light-dark(var(--color-red-100),var(--color-red-950))] [--fve-brand-solid:var(--color-red-700)] [--fve-brand-hover:var(--color-red-800)] [--fve-brand-active:var(--color-red-900)] [--fve-brand-text:light-dark(var(--color-red-800),var(--color-red-300))] [--fve-brand-ring:light-dark(var(--color-red-600),var(--color-red-400))]"
        | PrimaryColor.Orange ->
            "fve-theme-orange [--fve-brand-subtle:light-dark(var(--color-orange-100),var(--color-orange-950))] [--fve-brand-solid:var(--color-orange-700)] [--fve-brand-hover:var(--color-orange-800)] [--fve-brand-active:var(--color-orange-900)] [--fve-brand-text:light-dark(var(--color-orange-800),var(--color-orange-300))] [--fve-brand-ring:light-dark(var(--color-orange-600),var(--color-orange-400))]"
        | PrimaryColor.Amber ->
            "fve-theme-amber [--fve-brand-subtle:light-dark(var(--color-amber-100),var(--color-amber-950))] [--fve-brand-solid:var(--color-amber-700)] [--fve-brand-hover:var(--color-amber-800)] [--fve-brand-active:var(--color-amber-900)] [--fve-brand-text:light-dark(var(--color-amber-800),var(--color-amber-300))] [--fve-brand-ring:light-dark(var(--color-amber-700),var(--color-amber-400))]"
        | PrimaryColor.Yellow ->
            "fve-theme-yellow [--fve-brand-subtle:light-dark(var(--color-yellow-100),var(--color-yellow-950))] [--fve-brand-solid:var(--color-yellow-700)] [--fve-brand-hover:var(--color-yellow-800)] [--fve-brand-active:var(--color-yellow-900)] [--fve-brand-text:light-dark(var(--color-yellow-800),var(--color-yellow-300))] [--fve-brand-ring:light-dark(var(--color-yellow-700),var(--color-yellow-400))]"
        | PrimaryColor.Lime ->
            "fve-theme-lime [--fve-brand-subtle:light-dark(var(--color-lime-100),var(--color-lime-950))] [--fve-brand-solid:var(--color-lime-700)] [--fve-brand-hover:var(--color-lime-800)] [--fve-brand-active:var(--color-lime-900)] [--fve-brand-text:light-dark(var(--color-lime-800),var(--color-lime-300))] [--fve-brand-ring:light-dark(var(--color-lime-700),var(--color-lime-400))]"
        | PrimaryColor.Green ->
            "fve-theme-green [--fve-brand-subtle:light-dark(var(--color-green-100),var(--color-green-950))] [--fve-brand-solid:var(--color-green-700)] [--fve-brand-hover:var(--color-green-800)] [--fve-brand-active:var(--color-green-900)] [--fve-brand-text:light-dark(var(--color-green-800),var(--color-green-300))] [--fve-brand-ring:light-dark(var(--color-green-700),var(--color-green-400))]"
        | PrimaryColor.Emerald ->
            "fve-theme-emerald [--fve-brand-subtle:light-dark(var(--color-emerald-100),var(--color-emerald-950))] [--fve-brand-solid:var(--color-emerald-700)] [--fve-brand-hover:var(--color-emerald-800)] [--fve-brand-active:var(--color-emerald-900)] [--fve-brand-text:light-dark(var(--color-emerald-800),var(--color-emerald-300))] [--fve-brand-ring:light-dark(var(--color-emerald-600),var(--color-emerald-400))]"
        | PrimaryColor.Teal ->
            "fve-theme-teal [--fve-brand-subtle:light-dark(var(--color-teal-100),var(--color-teal-950))] [--fve-brand-solid:var(--color-teal-700)] [--fve-brand-hover:var(--color-teal-800)] [--fve-brand-active:var(--color-teal-900)] [--fve-brand-text:light-dark(var(--color-teal-800),var(--color-teal-300))] [--fve-brand-ring:light-dark(var(--color-teal-600),var(--color-teal-400))]"
        | PrimaryColor.Cyan ->
            "fve-theme-cyan [--fve-brand-subtle:light-dark(var(--color-cyan-100),var(--color-cyan-950))] [--fve-brand-solid:var(--color-cyan-700)] [--fve-brand-hover:var(--color-cyan-800)] [--fve-brand-active:var(--color-cyan-900)] [--fve-brand-text:light-dark(var(--color-cyan-800),var(--color-cyan-300))] [--fve-brand-ring:light-dark(var(--color-cyan-600),var(--color-cyan-400))]"
        | PrimaryColor.Sky ->
            "fve-theme-sky [--fve-brand-subtle:light-dark(var(--color-sky-100),var(--color-sky-950))] [--fve-brand-solid:var(--color-sky-700)] [--fve-brand-hover:var(--color-sky-800)] [--fve-brand-active:var(--color-sky-900)] [--fve-brand-text:light-dark(var(--color-sky-800),var(--color-sky-300))] [--fve-brand-ring:light-dark(var(--color-sky-600),var(--color-sky-400))]"
        | PrimaryColor.Blue ->
            "fve-theme-blue [--fve-brand-subtle:light-dark(var(--color-blue-100),var(--color-blue-950))] [--fve-brand-solid:var(--color-blue-700)] [--fve-brand-hover:var(--color-blue-800)] [--fve-brand-active:var(--color-blue-900)] [--fve-brand-text:light-dark(var(--color-blue-800),var(--color-blue-300))] [--fve-brand-ring:light-dark(var(--color-blue-600),var(--color-blue-400))]"
        | PrimaryColor.Indigo ->
            "fve-theme-indigo [--fve-brand-subtle:light-dark(var(--color-indigo-100),var(--color-indigo-950))] [--fve-brand-solid:var(--color-indigo-700)] [--fve-brand-hover:var(--color-indigo-800)] [--fve-brand-active:var(--color-indigo-900)] [--fve-brand-text:light-dark(var(--color-indigo-800),var(--color-indigo-300))] [--fve-brand-ring:light-dark(var(--color-indigo-600),var(--color-indigo-400))]"
        | PrimaryColor.Violet ->
            "fve-theme-violet [--fve-brand-subtle:light-dark(var(--color-violet-100),var(--color-violet-950))] [--fve-brand-solid:var(--color-violet-700)] [--fve-brand-hover:var(--color-violet-800)] [--fve-brand-active:var(--color-violet-900)] [--fve-brand-text:light-dark(var(--color-violet-800),var(--color-violet-300))] [--fve-brand-ring:light-dark(var(--color-violet-600),var(--color-violet-400))]"
        | PrimaryColor.Purple ->
            "fve-theme-purple [--fve-brand-subtle:light-dark(var(--color-purple-100),var(--color-purple-950))] [--fve-brand-solid:var(--color-purple-700)] [--fve-brand-hover:var(--color-purple-800)] [--fve-brand-active:var(--color-purple-900)] [--fve-brand-text:light-dark(var(--color-purple-800),var(--color-purple-300))] [--fve-brand-ring:light-dark(var(--color-purple-600),var(--color-purple-400))]"
        | PrimaryColor.Fuchsia ->
            "fve-theme-fuchsia [--fve-brand-subtle:light-dark(var(--color-fuchsia-100),var(--color-fuchsia-950))] [--fve-brand-solid:var(--color-fuchsia-700)] [--fve-brand-hover:var(--color-fuchsia-800)] [--fve-brand-active:var(--color-fuchsia-900)] [--fve-brand-text:light-dark(var(--color-fuchsia-800),var(--color-fuchsia-300))] [--fve-brand-ring:light-dark(var(--color-fuchsia-600),var(--color-fuchsia-400))]"
        | PrimaryColor.Pink ->
            "fve-theme-pink [--fve-brand-subtle:light-dark(var(--color-pink-100),var(--color-pink-950))] [--fve-brand-solid:var(--color-pink-700)] [--fve-brand-hover:var(--color-pink-800)] [--fve-brand-active:var(--color-pink-900)] [--fve-brand-text:light-dark(var(--color-pink-800),var(--color-pink-300))] [--fve-brand-ring:light-dark(var(--color-pink-600),var(--color-pink-400))]"
        | PrimaryColor.Rose ->
            "fve-theme-rose [--fve-brand-subtle:light-dark(var(--color-rose-100),var(--color-rose-950))] [--fve-brand-solid:var(--color-rose-700)] [--fve-brand-hover:var(--color-rose-800)] [--fve-brand-active:var(--color-rose-900)] [--fve-brand-text:light-dark(var(--color-rose-800),var(--color-rose-300))] [--fve-brand-ring:light-dark(var(--color-rose-600),var(--color-rose-400))]"
        | PrimaryColor.Slate ->
            "fve-theme-slate [--fve-brand-subtle:light-dark(var(--color-slate-200),var(--color-slate-800))] [--fve-brand-solid:var(--color-slate-700)] [--fve-brand-hover:var(--color-slate-800)] [--fve-brand-active:var(--color-slate-900)] [--fve-brand-text:light-dark(var(--color-slate-800),var(--color-slate-300))] [--fve-brand-ring:light-dark(var(--color-slate-600),var(--color-slate-400))]"
        | PrimaryColor.Gray ->
            "fve-theme-gray [--fve-brand-subtle:light-dark(var(--color-gray-200),var(--color-gray-800))] [--fve-brand-solid:var(--color-gray-700)] [--fve-brand-hover:var(--color-gray-800)] [--fve-brand-active:var(--color-gray-900)] [--fve-brand-text:light-dark(var(--color-gray-800),var(--color-gray-300))] [--fve-brand-ring:light-dark(var(--color-gray-600),var(--color-gray-400))]"
        | PrimaryColor.Zinc ->
            "fve-theme-zinc [--fve-brand-subtle:light-dark(var(--color-zinc-200),var(--color-zinc-800))] [--fve-brand-solid:var(--color-zinc-700)] [--fve-brand-hover:var(--color-zinc-800)] [--fve-brand-active:var(--color-zinc-900)] [--fve-brand-text:light-dark(var(--color-zinc-800),var(--color-zinc-300))] [--fve-brand-ring:light-dark(var(--color-zinc-600),var(--color-zinc-400))]"
        | PrimaryColor.Neutral ->
            "fve-theme-neutral [--fve-brand-subtle:light-dark(var(--color-neutral-200),var(--color-neutral-800))] [--fve-brand-solid:var(--color-neutral-700)] [--fve-brand-hover:var(--color-neutral-800)] [--fve-brand-active:var(--color-neutral-900)] [--fve-brand-text:light-dark(var(--color-neutral-800),var(--color-neutral-300))] [--fve-brand-ring:light-dark(var(--color-neutral-600),var(--color-neutral-400))]"
        | PrimaryColor.Stone ->
            "fve-theme-stone [--fve-brand-subtle:light-dark(var(--color-stone-200),var(--color-stone-800))] [--fve-brand-solid:var(--color-stone-700)] [--fve-brand-hover:var(--color-stone-800)] [--fve-brand-active:var(--color-stone-900)] [--fve-brand-text:light-dark(var(--color-stone-800),var(--color-stone-300))] [--fve-brand-ring:light-dark(var(--color-stone-600),var(--color-stone-400))]"
        | PrimaryColor.Mauve ->
            "fve-theme-mauve [--fve-brand-subtle:light-dark(var(--color-mauve-200),var(--color-mauve-800))] [--fve-brand-solid:var(--color-mauve-700)] [--fve-brand-hover:var(--color-mauve-800)] [--fve-brand-active:var(--color-mauve-900)] [--fve-brand-text:light-dark(var(--color-mauve-800),var(--color-mauve-300))] [--fve-brand-ring:light-dark(var(--color-mauve-600),var(--color-mauve-400))]"
        | PrimaryColor.Olive ->
            "fve-theme-olive [--fve-brand-subtle:light-dark(var(--color-olive-200),var(--color-olive-800))] [--fve-brand-solid:var(--color-olive-700)] [--fve-brand-hover:var(--color-olive-800)] [--fve-brand-active:var(--color-olive-900)] [--fve-brand-text:light-dark(var(--color-olive-800),var(--color-olive-300))] [--fve-brand-ring:light-dark(var(--color-olive-600),var(--color-olive-400))]"
        | PrimaryColor.Mist ->
            "fve-theme-mist [--fve-brand-subtle:light-dark(var(--color-mist-200),var(--color-mist-800))] [--fve-brand-solid:var(--color-mist-700)] [--fve-brand-hover:var(--color-mist-800)] [--fve-brand-active:var(--color-mist-900)] [--fve-brand-text:light-dark(var(--color-mist-800),var(--color-mist-300))] [--fve-brand-ring:light-dark(var(--color-mist-600),var(--color-mist-400))]"
        | PrimaryColor.Taupe ->
            "fve-theme-taupe [--fve-brand-subtle:light-dark(var(--color-taupe-200),var(--color-taupe-800))] [--fve-brand-solid:var(--color-taupe-700)] [--fve-brand-hover:var(--color-taupe-800)] [--fve-brand-active:var(--color-taupe-900)] [--fve-brand-text:light-dark(var(--color-taupe-800),var(--color-taupe-300))] [--fve-brand-ring:light-dark(var(--color-taupe-600),var(--color-taupe-400))]"

/// <summary>
/// Shared announcement policy for persistent notices and dismissible notifications.
/// </summary>
/// <category>notice</category>
[<RequireQualifiedAccess>]
type LiveAnnouncement =
    | Static
    | Polite
    | Assertive

/// <category>theming</category>
[<RequireQualifiedAccess>]
type Size =
    | ExtraSmall
    | Small
    | Medium
    | Large
    | ExtraLarge

/// <category>theming</category>
[<RequireQualifiedAccess>]
module Size =
    let internal name = function
        | Size.ExtraSmall -> "extra-small" | Size.Small -> "small" | Size.Medium -> "medium"
        | Size.Large -> "large" | Size.ExtraLarge -> "extra-large"

    let internal tryParse = function
        | "extra-small" -> Some Size.ExtraSmall | "small" -> Some Size.Small | "medium" -> Some Size.Medium
        | "large" -> Some Size.Large | "extra-large" -> Some Size.ExtraLarge | _ -> None

    /// Apply the 24/28/32/36/40px control scale independently of layout density.
    let className = function
        | Size.ExtraSmall -> "fve-control-extra-small [--fve-control-min-height:1.5rem] [--fve-control-icon-size:0.75rem] [--fve-control-padding-block:0.25rem] [--fve-control-padding-inline:0.5rem] [--fve-control-font-size:0.75rem] [--fve-control-line-height:1rem]"
        | Size.Small -> "fve-control-small [--fve-control-min-height:1.75rem] [--fve-control-icon-size:1rem] [--fve-control-padding-block:0.25rem] [--fve-control-padding-inline:0.5rem] [--fve-control-font-size:0.875rem] [--fve-control-line-height:1.25rem]"
        | Size.Medium -> "fve-control-medium [--fve-control-min-height:2rem] [--fve-control-icon-size:1rem] [--fve-control-padding-block:0.375rem] [--fve-control-padding-inline:0.625rem] [--fve-control-font-size:0.875rem] [--fve-control-line-height:1.25rem]"
        | Size.Large -> "fve-control-large [--fve-control-min-height:2.25rem] [--fve-control-icon-size:1.25rem] [--fve-control-padding-block:0.5rem] [--fve-control-padding-inline:0.75rem] [--fve-control-font-size:0.875rem] [--fve-control-line-height:1.25rem]"
        | Size.ExtraLarge -> "fve-control-extra-large [--fve-control-min-height:2.5rem] [--fve-control-icon-size:1.25rem] [--fve-control-padding-block:0.625rem] [--fve-control-padding-inline:0.875rem] [--fve-control-font-size:0.875rem] [--fve-control-line-height:1.25rem]"

/// <summary>Control padding follows size; Uniform uses the block inset on every side.</summary>
/// <category>theming</category>
[<RequireQualifiedAccess>]
type Padding = Default | Uniform

/// <category>theming</category>
[<RequireQualifiedAccess>]
type Color = Primary | Secondary | Success | Warning | Error | Info | Neutral | Custom

/// <category>button</category>
[<RequireQualifiedAccess>]
type ButtonVariant = Solid | Soft | Outline | Ghost

/// <category>link</category>
[<RequireQualifiedAccess>]
type LinkVariant = Text | Plain | Solid | Soft | Outline | Ghost

/// <summary>Controls when a Text link is underlined. OnInteraction underlines on hover and keyboard focus.</summary>
/// <category>link</category>
[<RequireQualifiedAccess>]
type LinkUnderline = Always | OnInteraction

/// <category>badge</category>
[<RequireQualifiedAccess>]
type BadgeVariant = Solid | Soft | Outline | Ghost

/// <category>theming</category>
[<RequireQualifiedAccess>]
type Orientation = Horizontal | Vertical

/// <category>theming</category>
[<RequireQualifiedAccess>]
type Radius =
    | None
    | Medium
    | Large
    | Full

/// <category>theming</category>
[<RequireQualifiedAccess>]
type Density =
    | Compact
    | Comfortable

/// <summary>Typed component values serialized as ordinary HTML attributes. Native HTML overloads remain available.</summary>
/// <category>theming</category>
[<AutoOpen>]
module ComponentAttributes =
    type Html with
        static member _color(value:Color) =
            Html._attr("color", match value with Color.Primary -> "primary" | Color.Secondary -> "secondary" | Color.Success -> "success" | Color.Warning -> "warning" | Color.Error -> "error" | Color.Info -> "info" | Color.Neutral -> "neutral" | Color.Custom -> "custom")
        static member _variant(value:ButtonVariant) =
            Html._attr("variant", match value with ButtonVariant.Solid -> "solid" | ButtonVariant.Soft -> "soft" | ButtonVariant.Outline -> "outline" | ButtonVariant.Ghost -> "ghost")
        static member _variant(value:LinkVariant) =
            Html._attr("variant", match value with LinkVariant.Text -> "text" | LinkVariant.Plain -> "plain" | LinkVariant.Solid -> "solid" | LinkVariant.Soft -> "soft" | LinkVariant.Outline -> "outline" | LinkVariant.Ghost -> "ghost")
        static member _variant(value:BadgeVariant) =
            Html._attr("variant", match value with BadgeVariant.Solid -> "solid" | BadgeVariant.Soft -> "soft" | BadgeVariant.Outline -> "outline" | BadgeVariant.Ghost -> "ghost")
        static member _size(value:Size) =
            Html._attr("size", Size.name value)
        static member _padding(value:Padding) =
            Html._attr("padding", if value = Padding.Uniform then "uniform" else "default")
        static member _underline(value:LinkUnderline) =
            Html._attr("underline", if value = LinkUnderline.OnInteraction then "on-interaction" else "always")
        static member _values(value:string list) = Html._attr("values", System.Text.Json.JsonSerializer.Serialize value)
        static member _expanded(value:bool) = Html._attr("expanded", if value then "true" else "false")
        static member _clearable(value:bool) = Html._attr("clearable", if value then "true" else "false")
        static member _announcement(value:LiveAnnouncement) = Html._attr("announcement", match value with LiveAnnouncement.Static -> "static" | LiveAnnouncement.Polite -> "polite" | LiveAnnouncement.Assertive -> "assertive")
        static member _description(value:string) = Html._attr("description", value)
        static member _trend(value:string) = Html._attr("trend", value)
        static member _persistenceKey(value:string) = Html._attr("persistence-key", value)
        static member _orientation(value:Orientation) =
            Html._attr("orientation", match value with Orientation.Horizontal -> "horizontal" | Orientation.Vertical -> "vertical")
        static member _density(value:Density) =
            Html._attr("density", match value with Density.Compact -> "compact" | Density.Comfortable -> "comfortable")

/// <category>theming</category>
[<NoEquality; NoComparison>]
type ComponentsTheme =
    private
        { paletteClass:string
          radiusClass:string
          densityClass:string
          controlSizeClass:string }

/// <category>theming</category>
[<RequireQualifiedAccess>]
module ComponentsTheme =
    let private comfortableDensity = "fve-density-comfortable [--fve-navigation-padding-block:0.5rem] [--fve-navigation-min-height:2.25rem] [--fve-shell-bar-min-height:4rem]"

    let private region baseColor primaryClass =
        { paletteClass = ThemeClasses.surface baseColor + " " + primaryClass
          radiusClass = "fve-radius-large"
          densityClass = comfortableDensity
          controlSizeClass = Size.className Size.Medium }

    /// Choose independent Tailwind palettes for surfaces and primary actions.
    let create baseColor primaryColor = region baseColor (ThemeClasses.primary primaryColor)

    let sky = create BaseColor.Gray PrimaryColor.Sky
    let emerald = create BaseColor.Gray PrimaryColor.Emerald
    let amber = create BaseColor.Gray PrimaryColor.Amber
    let cyan = create BaseColor.Gray PrimaryColor.Cyan
    let neutral = create BaseColor.Gray PrimaryColor.Neutral

    let custom paletteClass =
        if String.IsNullOrWhiteSpace paletteClass || Regex.IsMatch(paletteClass, "\\s") then
            invalidArg (nameof paletteClass) "A custom theme requires one non-empty CSS class."
        region BaseColor.Gray paletteClass

    let withRadius radius theme =
        let radiusClass =
            match radius with
            | Radius.None -> "fve-radius-none [--fve-radius-control:0] [--fve-radius-panel:0]"
            | Radius.Medium -> "fve-radius-medium [--fve-radius-control:0.375rem] [--fve-radius-panel:0.5rem]"
            | Radius.Large -> "fve-radius-large [--fve-radius-control:0.5rem] [--fve-radius-panel:0.75rem]"
            | Radius.Full -> "fve-radius-full [--fve-radius-control:9999px] [--fve-radius-panel:1rem]"
        { theme with radiusClass = radiusClass }

    let withDensity density theme =
        let densityClass =
            match density with
            | Density.Compact -> "fve-density-compact [--fve-navigation-padding-block:0.375rem] [--fve-navigation-min-height:2rem] [--fve-shell-bar-min-height:3rem]"
            | Density.Comfortable -> comfortableDensity
        { theme with densityClass = densityClass }

    let withControlSize size theme =
        { theme with controlSizeClass = Size.className size }

    let className theme =
        [ ThemeClasses.foundation; theme.paletteClass; theme.radiusClass; theme.densityClass; theme.controlSizeClass ]
        |> String.concat " "

    let attributes theme =
        [ _class (className theme) ]

/// <summary>
/// Explicit CSS colors for one mode. Check contrast for every foreground/background pair.
/// </summary>
/// <category>theming</category>
type ColorPaletteMode =
    { solid:string
      solidHover:string
      solidActive:string
      onSolid:string
      soft:string
      softHover:string
      softActive:string
      text:string
      border:string
      focus:string }

/// <summary>
/// A custom palette supplies both modes; component-owned Color unions select it with Custom.
/// </summary>
/// <category>theming</category>
type ColorPalette =
    { light:ColorPaletteMode
      dark:ColorPaletteMode }

/// <category>theming</category>
[<AutoOpen>]
module PaletteAttributes =
    type Html with
        static member _palette(value:ColorPalette) = Html._attr("palette", System.Text.Json.JsonSerializer.Serialize value)

module internal ComponentColors =
    let private mode solid onSolid soft =
        { solid = solid
          solidHover = $"color-mix(in srgb, {solid} 85%%, black)"
          solidActive = $"color-mix(in srgb, {solid} 70%%, black)"
          onSolid = onSolid
          soft = soft
          softHover = $"color-mix(in srgb, {soft} 82%%, {solid})"
          softActive = $"color-mix(in srgb, {soft} 76%%, {solid})"
          text = solid
          border = solid
          focus = solid }

    // Defaults are contrast-aware pairs, not arbitrary user colors. Each token can be
    // overridden independently by a consumer's theme; Custom requires explicit pairs.
    let private tokens prefix light dark =
        let apply (value:ColorPaletteMode) =
            let token name fallback = $"var(--fve-{prefix}-{name}, {fallback})"
            { solid = token "solid" value.solid
              solidHover = token "hover" value.solidHover
              solidActive = token "active" value.solidActive
              onSolid = token "on-solid" value.onSolid
              soft = token "soft" value.soft
              softHover = token "soft-hover" value.softHover
              softActive = token "soft-active" value.softActive
              text = token "text" value.text
              border = token "border" value.border
              focus = token "focus" value.focus }
        { light = apply light; dark = apply dark }

    let primary = tokens "primary" (mode "var(--fve-brand-text)" "#ffffff" "var(--fve-brand-subtle)") (mode "var(--fve-brand-text)" "#101828" "var(--fve-brand-subtle)")
    let secondary = tokens "secondary" (mode "#6d28d9" "#ffffff" "#f5f3ff") (mode "#c4b5fd" "#101828" "#2e1065")
    let success = tokens "success" (mode "#15803d" "#ffffff" "#f0fdf4") (mode "#86efac" "#101828" "#052e16")
    let warning = tokens "warning" (mode "#92400e" "#ffffff" "#fffbeb") (mode "#fde68a" "#101828" "#451a03")
    let error = tokens "error" (mode "#b91c1c" "#ffffff" "#fef2f2") (mode "#fca5a5" "#101828" "#450a0a")
    let info = tokens "info" (mode "#1d4ed8" "#ffffff" "#eff6ff") (mode "#93c5fd" "#101828" "#172554")
    let neutral = tokens "neutral" (mode "#374151" "#ffffff" "var(--fve-surface-subtle)") (mode "#e5e7eb" "#101828" "var(--fve-surface-subtle)")

    let style (palette:ColorPalette) (attributes:HtmlAttribute list) =
        let values (colors:ColorPaletteMode) =
            [ "solid", colors.solid; "hover", colors.solidHover; "active", colors.solidActive
              "on-solid", colors.onSolid; "soft", colors.soft; "soft-hover", colors.softHover
              "soft-active", colors.softActive; "text", colors.text; "border", colors.border; "focus", colors.focus ]
        let consumerStyle =
            attributes
            |> List.choose (fun attribute ->
                if String.Equals(attribute.Name, "style", StringComparison.OrdinalIgnoreCase) then
                    attribute.Value |> ValueOption.toOption
                else None)
        let colors =
            List.zip (values palette.light) (values palette.dark)
            |> List.map (fun ((name, light), (_, dark)) -> $"--fve-internal-color-{name}:light-dark({light},{dark})")
        String.concat ";" (consumerStyle @ colors)

    let solid = "bg-[var(--fve-internal-color-solid)] text-[var(--fve-internal-color-on-solid)]"
    let soft = "bg-[var(--fve-internal-color-soft)] text-[var(--fve-internal-color-text)]"
    let outline = "bg-transparent text-[var(--fve-internal-color-text)] ring-1 ring-inset ring-[color-mix(in_srgb,var(--fve-internal-color-border)_20%,transparent)]"
    let ghost = "bg-transparent text-[var(--fve-internal-color-text)]"
    let solidInteraction = "enabled:hover:bg-[var(--fve-internal-color-hover)] enabled:active:bg-[var(--fve-internal-color-active)]"
    let softInteraction = "enabled:hover:bg-[var(--fve-internal-color-soft-hover)] enabled:active:bg-[var(--fve-internal-color-soft-active)]"
    // Stronger tinted fills need a darker light-mode foreground, while dark-mode text stays bright.
    let quietTextInteraction = "not-disabled:not-aria-disabled:not-aria-busy:hover:text-[light-dark(var(--fve-internal-color-hover),var(--fve-internal-color-text))] not-disabled:not-aria-disabled:not-aria-busy:active:text-[light-dark(var(--fve-internal-color-active),var(--fve-internal-color-text))]"
    let textInteraction = "hover:text-[var(--fve-internal-color-hover)] active:text-[var(--fve-internal-color-active)]"
    // An image wash composites over the existing surface without fading content or replacing selection colors.
    let neutralInteraction = "[&:not([readonly])]:not-disabled:not-aria-disabled:not-aria-busy:hover:bg-[linear-gradient(var(--fve-hover-wash),var(--fve-hover-wash))] [&:not([readonly])]:not-disabled:not-aria-disabled:not-aria-busy:active:bg-[linear-gradient(var(--fve-pressed-wash),var(--fve-pressed-wash))]"
    let focus = "focus-visible:ring-[var(--fve-internal-color-focus)] focus-visible:ring-offset-[var(--fve-surface)]"
module internal ActionStyles =
    let geometryClasses = "min-h-[var(--fve-control-min-height)] min-w-[var(--fve-control-min-height)] px-[max(0px,calc(var(--fve-control-padding-inline)-var(--fve-internal-control-border-width,0px)))] py-[max(0px,calc(var(--fve-control-padding-block)-var(--fve-internal-control-border-width,0px)))] text-[length:var(--fve-control-font-size)] leading-[var(--fve-control-line-height)]"

    let iconClasses = "[&_svg]:size-[var(--fve-control-icon-size,1rem)] [&_svg]:shrink-0"

    let baseClasses =
        iconClasses + " inline-flex items-center justify-center gap-2 rounded-[var(--fve-radius-control)] font-medium outline-none transition-[color,background-color,border-color,box-shadow,translate] duration-100 motion-reduce:transition-none motion-safe:[&:not(:disabled):not([aria-disabled=true]):not([aria-busy=true]):not([aria-haspopup]):not([data-fve-keyboard-pressed])]:active:translate-y-px motion-safe:[&:not(:disabled):not([aria-disabled=true]):not([aria-busy=true]):not([aria-haspopup])]:data-[fve-keyboard-pressed=true]:translate-y-px focus-visible:ring-2 focus-visible:ring-offset-2 disabled:pointer-events-none disabled:opacity-50"

module internal ControlGroup =
    // A logical segment exports geometry to marked native controls, regardless of wrapper depth.
    // Popovers and dialogs are independent surfaces, not segments of their opener's group.
    let private controls =
        "[&_[data-fve-group-control]]:relative [&_[data-fve-group-control]]:shrink-0 [&_[data-fve-group-control]:focus-visible]:z-10 [&_[data-fve-group-control]]:[border-start-start-radius:var(--fve-internal-group-radius-ss,var(--fve-radius-control))] [&_[data-fve-group-control]]:[border-start-end-radius:var(--fve-internal-group-radius-se,var(--fve-radius-control))] [&_[data-fve-group-control]]:[border-end-start-radius:var(--fve-internal-group-radius-es,var(--fve-radius-control))] [&_[data-fve-group-control]]:[border-end-end-radius:var(--fve-internal-group-radius-ee,var(--fve-radius-control))] [&_[data-fve-group-control=outline]]:[border-inline-start-width:var(--fve-internal-group-border-inline-start,1px)] [&_[data-fve-group-control=outline]]:[border-block-start-width:var(--fve-internal-group-border-block-start,1px)]"

    let private surfaces =
        "[&_:is([popover],dialog)]:[--fve-internal-group-radius-ss:initial] [&_:is([popover],dialog)]:[--fve-internal-group-radius-se:initial] [&_:is([popover],dialog)]:[--fve-internal-group-radius-es:initial] [&_:is([popover],dialog)]:[--fve-internal-group-radius-ee:initial] [&_:is([popover],dialog)]:[--fve-internal-group-border-inline-start:initial] [&_:is([popover],dialog)]:[--fve-internal-group-border-block-start:initial]"

    let private geometry = function
        | "vertical" ->
            "flex-col [&>*]:[--fve-internal-group-radius-ss:0px] [&>*]:[--fve-internal-group-radius-se:0px] [&>*]:[--fve-internal-group-radius-es:0px] [&>*]:[--fve-internal-group-radius-ee:0px] [&>:first-child]:[--fve-internal-group-radius-ss:var(--fve-radius-control)] [&>:first-child]:[--fve-internal-group-radius-se:var(--fve-radius-control)] [&>:last-child]:[--fve-internal-group-radius-es:var(--fve-radius-control)] [&>:last-child]:[--fve-internal-group-radius-ee:var(--fve-radius-control)] [&>:not(:first-child)]:[--fve-internal-group-border-block-start:0px]"
        | _ ->
            "[&>*]:[--fve-internal-group-radius-ss:0px] [&>*]:[--fve-internal-group-radius-se:0px] [&>*]:[--fve-internal-group-radius-es:0px] [&>*]:[--fve-internal-group-radius-ee:0px] [&>:first-child]:[--fve-internal-group-radius-ss:var(--fve-radius-control)] [&>:first-child]:[--fve-internal-group-radius-es:var(--fve-radius-control)] [&>:last-child]:[--fve-internal-group-radius-se:var(--fve-radius-control)] [&>:last-child]:[--fve-internal-group-radius-ee:var(--fve-radius-control)] [&>:not(:first-child)]:[--fve-internal-group-border-inline-start:0px]"

    let classes orientation =
        "isolate inline-flex items-stretch [&>*]:shrink-0 [&>*:focus-within]:relative [&>*:focus-within]:z-10 "
        + controls + " " + surfaces + " " + geometry orientation

module internal ComponentHtml =
    let classes values = values |> List.filter (String.IsNullOrWhiteSpace >> not) |> String.concat " "

    let horizontalScrollClasses = "min-w-0 max-w-full overflow-x-auto p-1 scroll-p-1 outline-none focus-visible:outline-2 focus-visible:outline-solid focus-visible:-outline-offset-2 focus-visible:outline-[var(--fve-brand-ring)] forced-colors:focus-visible:outline-[Highlight]"

    let horizontalScrollAttributes =
        [ _tabindex 0; _attr("scroll-step", "80"); _attr("follow-focus", "") ]

    let popupClasses = "border border-[var(--fve-border)] bg-[var(--fve-surface)] shadow-lg outline-none forced-colors:border-[CanvasText]"
    let popupFieldClasses = "outline-none focus-visible:outline-solid focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-[var(--fve-brand-ring)] forced-colors:focus-visible:outline-solid forced-colors:focus-visible:outline-[Highlight]"
    let popupControlClasses = "outline-none focus-visible:outline-solid focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-[var(--fve-brand-ring)] forced-colors:focus-visible:outline-solid forced-colors:focus-visible:outline-[Highlight]"
    let popupItemClasses =
        classes [
            "outline-none aria-selected:bg-[var(--fve-brand-subtle)] aria-selected:text-[var(--fve-brand-text)] aria-selected:font-semibold"
            "not-disabled:not-aria-disabled:focus:bg-[var(--fve-popup-active-background)] not-disabled:not-aria-disabled:focus:text-[var(--fve-popup-active-text)] not-disabled:not-aria-disabled:data-[active=true]:bg-[var(--fve-popup-active-background)] not-disabled:not-aria-disabled:data-[active=true]:text-[var(--fve-popup-active-text)]"
            "aria-selected:focus:bg-[var(--fve-popup-active-background)] aria-selected:focus:text-[var(--fve-popup-active-text)] aria-selected:data-[active=true]:bg-[var(--fve-popup-active-background)] aria-selected:data-[active=true]:text-[var(--fve-popup-active-text)]"
            "forced-colors:focus:outline-solid forced-colors:focus:outline-2 forced-colors:focus:-outline-offset-2 forced-colors:focus:outline-[Highlight] forced-colors:data-[active=true]:outline-solid forced-colors:data-[active=true]:outline-2 forced-colors:data-[active=true]:-outline-offset-2 forced-colors:data-[active=true]:outline-[Highlight]" ]

    let safeAttributes reservedNames attributes =
        attributes
        |> List.filter (fun attribute ->
            reservedNames
            |> List.exists (fun reservedName ->
                String.Equals(attribute.Name, reservedName, StringComparison.OrdinalIgnoreCase)
                || (reservedName.EndsWith(':') && attribute.Name.StartsWith(reservedName, StringComparison.OrdinalIgnoreCase)))
            |> not)

    // Structural Rocket hosts enhance caller HTML; declarations remain in the outer page scope.
    let outerSignals (attributes: HtmlAttribute list) =
        attributes |> List.map (fun attribute ->
            let name = attribute.Name
            if name = "data-signals" || name.StartsWith("data-signals:", StringComparison.Ordinal) || name.StartsWith("data-signals__", StringComparison.Ordinal) then
                let modifiers = name.Split("__", StringSplitOptions.None) |> Array.skip 1
                if Array.contains "root" modifiers then attribute
                else { attribute with Name = name + "__root" }
            else attribute)

    let javascriptString value = System.Text.Json.JsonSerializer.Serialize(value)

    let optionToken (value:string) =
        value
        |> Encoding.UTF8.GetBytes
        |> Array.map (fun character -> character.ToString("x2"))
        |> String.concat ""
        |> (+) "v"

    let signalToken (value:string) =
        // Keep conventional wire names readable. All other IDs use a disjoint, lossless namespace.
        if Regex.IsMatch(value, "^[a-z][a-z0-9]*(?:-[a-z0-9]+)*$") then value.Replace('-', '_')
        else "_" + optionToken value

    let controlSizeClass size = size |> Option.map Size.className |> Option.defaultValue ""

    let sizeClasses size =
        classes [ controlSizeClass size; "min-h-[var(--fve-control-min-height)] px-[max(0px,calc(var(--fve-control-padding-inline)-var(--fve-internal-control-border-width,0px)))] py-[max(0px,calc(var(--fve-control-padding-block)-var(--fve-internal-control-border-width,0px)))] text-[length:var(--fve-control-font-size)] leading-[var(--fve-control-line-height)]" ]

    let loadingGlyph size =
        let sizeClass =
            match size with
            | Size.ExtraSmall -> "size-3"
            | Size.Small | Size.Medium -> "size-4"
            | Size.Large | Size.ExtraLarge -> "size-5"
        span {
            _ariaHidden "true"
            _class (classes [ "shrink-0 animate-spin rounded-full border-2 border-current border-r-transparent motion-reduce:animate-none"; sizeClass ])
        }

module internal ComponentElement =
    let attributes (items:HtmlAttribute list) =
        items
        |> List.filter (fun item -> not (String.IsNullOrEmpty item.Name))
        |> List.groupBy (fun item -> item.Name.ToLowerInvariant())
        |> List.map (fun (name, values) ->
            if name = "class" || name = "style" then
                Html._attr(name, values |> List.choose (fun item -> ValueOption.toOption item.Value) |> String.concat (if name = "style" then ";" else " "))
            else List.last values)

    let attribute name (items:HtmlAttribute list) =
        items |> List.tryFindBack (fun item -> String.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase))

    let value name items = attribute name items |> Option.bind (fun item -> ValueOption.toOption item.Value)

    let size fallback items =
        match attribute "size" items with
        | None -> fallback
        | Some { Value = ValueSome value } ->
            match Size.tryParse value with
            | Some size -> Some size
            | None -> invalidArg "attributes" "Unsupported component size."
        | Some _ -> invalidArg "attributes" "A component size is required."

    let required name items =
        match value name items with
        | Some value when not (String.IsNullOrWhiteSpace value) -> value
        | _ -> invalidArg "attributes" $"A non-empty {name} attribute is required."

    let choice name fallback allowed items =
        match attribute name items with
        | None -> fallback
        | Some { Value = ValueSome value } when List.contains value allowed -> value
        | _ -> invalidArg "attributes" $"Unsupported {name} attribute."

    let render tag (defaults:HtmlAttribute list) (items:HtmlAttribute list) (children:HtmlElement list) =
        (Html.el tag) {
            for item in attributes (defaults @ items) do item
            children
        }

    let palette items =
        match choice "color" "neutral" ["primary"; "secondary"; "success"; "warning"; "error"; "info"; "neutral"; "custom"] items with
        | "primary" -> ComponentColors.primary
        | "secondary" -> ComponentColors.secondary
        | "success" -> ComponentColors.success
        | "warning" -> ComponentColors.warning
        | "error" -> ComponentColors.error
        | "info" -> ComponentColors.info
        | "custom" ->
            try
                let palette = System.Text.Json.JsonSerializer.Deserialize<ColorPalette>(required "palette" items)
                for colors in [palette.light; palette.dark] do
                    for color in [colors.solid; colors.solidHover; colors.solidActive; colors.onSolid; colors.soft; colors.softHover; colors.softActive; colors.text; colors.border; colors.focus] do
                        if String.IsNullOrWhiteSpace color then invalidArg "attributes" "A complete light/dark palette is required."
                palette
            with _ -> invalidArg "attributes" "A complete light/dark palette is required."
        | _ -> ComponentColors.neutral

    // Stronger resting tints belong to Soft actions, not shared surfaces, badges or notices.
    let variantPalette defaultVariant items =
        let colors = palette items
        let color = value "color" items |> Option.defaultValue "neutral"
        if (value "variant" items |> Option.defaultValue defaultVariant) <> "soft" || color = "custom" then colors
        else
            let fallback =
                match color with
                | "primary" -> "color-mix(in srgb, var(--fve-brand-subtle) 92%, var(--fve-brand-text))"
                | "secondary" -> "#ede9fe"
                | "success" -> "#dcfce7"
                | "warning" -> "#fef3c7"
                | "error" -> "#fee2e2"
                | "info" -> "#dbeafe"
                | _ -> "color-mix(in srgb, var(--fve-surface-subtle) 92%, #374151)"
            { colors with light = { colors.light with soft = $"var(--fve-{color}-soft, {fallback})" } }

    let actionStyle items =
        let uniform = choice "padding" "default" ["default"; "uniform"] items = "uniform"
        ComponentColors.style (variantPalette "outline" items)
            [ if uniform then Html._style "--fve-control-padding-inline:var(--fve-control-padding-block)" ]

module internal ComponentTrigger =
    let control owner authored (children: HtmlElement list) =
        let children =
            children
            |> List.filter (function
                | :? NoopElement -> false
                | _ -> true)

        let unsupported () =
            invalidArg
                "children"
                $"{owner} requires one fveButton control or an attribute-forwarding render function for a native/custom control."

        match children with
        | [ child ] ->
            match box child with
            | :? ComponentControlElement as target when target.TagName = "button" || target.TagName = "fve-button" ->
                target, ComponentElement.attributes (target.Attributes @ authored)
            | _ -> unsupported ()
        | _ -> unsupported ()

    let flag name attributes =
        match ComponentElement.attribute name attributes with
        | Some { Value = ValueNone } -> true
        | Some { Value = ValueSome value } -> value <> "false"
        | None -> false

    let unavailable attributes =
        flag "readonly" attributes || flag "aria-disabled" attributes

    let rec render (target: ComponentControlElement) attributes =
        let attributes = ComponentElement.attributes attributes

        let attributes =
            if target.TagName = "fve-button" then
                let id = ComponentElement.required "id" attributes
                // The host remains a Datastar boundary; IDs, focus and anchoring name its actual native control.
                Html._id (id + "-host")
                :: Html._data ("fve-control-id", id)
                :: ComponentHtml.safeAttributes [ "id"; "data-fve-control-id" ] attributes
            else
                attributes

        let element = target.WithAttributes attributes

        match element with
        | :? ComponentControlElement as control when control.TagName = "fve-button" -> render control control.Attributes
        | _ -> element
