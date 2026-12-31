# Changelog

See [GitHub releases](https://github.com/meiermade/FSharp.ViewEngine/releases) for earlier versions.

## Unreleased

- Table is transparent by default. Remove `_surface Surface.Plain` and `_surface Surface.Panel`; the `Surface` type and `_surface` helper have been removed. Wrap standalone tables in `fveCard` for a background and border. Tables already inside a card or drawer need no wrapper. Sticky headings and pinned cells keep an opaque fill.

- Filter and Sort now emit bubbling `fve-filter-change` and `fve-sort-change` events instead of submitting the enclosing form. Handle the event to request fresh content. ChoiceList emits `fve-choice-list-change` instead of `fve-select-change`; Select keeps `fve-select-change`.

- Select and Filter now have their own `Item`, `Group`, `ParentItem` and `SelectedItem` builders. Use `fveSelectItem` in Select, `fveFilterItem` in Filter and `fveChoiceItem` in ChoiceList. Selection attributes and behavior are unchanged.

- Table now renders native sections and a scroll region on the server. Remove manual `Assets/table.js` imports and use `fveTableHeader`, `fveTableBody` and `fveTableFooter` directly, without a custom scroll wrapper or attribute preservation. Mobile records use the original sort links. Render live status messages alongside `fveTable`, not inside the native table.
- `fveButton` renders a native `<button>` without a `<fve-button>` wrapper. Target the button directly by ID. Use server-rendered `_color`, `_variant`, `_size`, `_padding` and `_palette` instead of dynamic appearance attributes. Native Datastar bindings still work. Keep `Assets/button.js` for keyboard press feedback and focus recovery.
- `dotnet fve init` now includes Datastar in the generated entry point, even before you add components. Remove separate Datastar imports when upgrading. The pinned distribution includes Rocket, which now manages Carousel, Number Input and Scroll Region.
- Only Day Calendar installs timed range controls. Add `day-calendar` for `fveCalendarRange`, or install `select` and `time-picker` explicitly if you used them through another calendar.
- Remove `_nativeFallback` from Select. Select and Time Picker now render their final controls on the server. The visible control keeps the supplied ID; a hidden field submits the selected value. Number Input and Time Picker no longer install Input or its optional enhancements. Add `input` explicitly if your views use `fveInput`.

- Searchable Select and Multi Select now use the field itself. Replace `_search SelectSearch.Static` with `_searchable true`. Replace `SelectSearch.Remote` with `_searchable true`, `_filter false` and a caller-owned Datastar `input` handler. Return `fveSelectContent` with the same ID and `_query` to replace results. Move `_retry` actions into `fveSelectFooter`. Select submits only option identities. For editable text, add `fveInputSuggestions` with `fveInputSuggestion` children to `fveInput`. Typing highlights the first enabled result; Enter accepts it.

- Move the old `fveSideNavHeader` brand into `fveSideNavTopBar` to align it with `fvePageTopBar`. Replace `fveSideNavContent` with the required `fveSideNavBody` and wrap navigation items in `fveTree`. Compose ordinary links, buttons or menus in the optional fixed `fveSideNavHeader` and `fveSideNavFooter` instead of specialized context and row slots. Use responsive utilities and `[data-fve-collapsed=true]` for mobile and compact variants. Install `dropdown-menu` explicitly if previously obtained through SideNav.
- `fveDropdownMenu` now requires one `fveDropdownMenuTrigger` and one `fveDropdownMenuContent`. Move direct items, separators and groups into the content builder. Its ID defaults to `<menu-id>-content`. To render it independently, supply the same explicit `_id` on initial render and subsequent patches.
- Filter and Sort stay anchored on narrow screens. They no longer switch to a modal drawer or require a Close button.

- Install controls with `fve add link button`. `fveLink` uses Datastar’s `@get()` by default; use `_native true` for native navigation. The server owns URL changes. See the Giraffe guide for `pushUrl` and Back/Forward.
- Use `fve compile` and `fve watch` for web CSS and JS. Update the existing manifest to schema 2 and add the `frontend` paths from a freshly initialized `fve.json` (use `frontend: null` for scripts). Run `fve init` again to add missing npm dependencies and the generated imports entry. Remove duplicate manual component imports; keep your app code, CSS, and local component edits.
- Replace `fve build --open` with `fve run page.fsx`. The CLI prints the output paths instead of launching a browser.
- `fveCodeBlock` supports optional filenames, source downloads, line numbers, and highlighted lines. Copy and Download exclude the visual annotations.
- Code Block, Mermaid, and Chart now bundle Prism, Mermaid, and ECharts. Update installed source with `fve add … --overwrite`, run `npm install` for web projects, and remove `CodeBlock.assets`/`assetsWithNonce` and `Mermaid.assets`/`assetsWithNonce` calls. Remove any unused vendored Prism, Mermaid, and ECharts files. Standalone scripts resolve these packages from the CLI cache.
- Tailwind Plus Elements remains opt-in: install it with npm and import it in your app entry. FVE only provides the HTML helpers.
- Replace `fveTableEmpty` with a server-side choice between rendering the table and rendering `fveEmptyState` or other empty content.
- Replace `fveCopyReveal` with `_masked true` on `fveInput` for editable values, or on `fveDescriptionListItem` with `_value value` for read-only values with Show/Hide and Copy. Remove `copy-reveal` from the manifest’s component, file, and import lists, and remove its old `CopyReveal.fs` and `copy-reveal.js` references and files. Install `input` and/or `description-list` with `dotnet fve add … --overwrite`, preserving any local edits. The frontend-enabled CLI generates the new browser import.
