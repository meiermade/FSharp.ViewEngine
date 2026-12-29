# Repository Agent Instructions

## JavaScript runtime

- Core HTML rendering is independent of JavaScript. Interactive components, Docs and Examples require JavaScript. Do not maintain parallel no-script workflows or JavaScript-disabled test suites.
- Render a correct first paint, including initial visibility and layout before enhancement. Preserve semantic controls, real links and form actions, keyboard access, modified clicks, browser history and server-side validation. Test delayed initialization where it matters.

- Within each Docs and Example app, use `fveLink` and explicit Datastar requests on forms. Morph server-rendered HTML instead of reloading the document or redirecting enhanced submissions. Patch the affected preview for local changes. Push history for committed navigation, replace it for live search, and restore Back/Forward without adding entries. Keep real hrefs and actions, and return full documents on direct visits.
- Leave modified clicks, same-page anchors, downloads, new tabs, external links and destinations requiring another app’s document assets to the browser. Do not globally intercept links or forms. Browser tests should check that the document stays mounted, not just the resulting URL.
- Use Rocket for web component registration and lifecycle, not direct `customElements.define` calls. Prefer light DOM with `setup` and `cleanup` to enhance server-rendered HTML. Use signals and effects only when needed. Keep document-level behavior in ordinary JavaScript rather than wrapping native controls in custom elements.

- Prefer dedicated attribute helpers when available. Use `_aria` for unrepresented ARIA attributes and reserve `_attr` for attributes without a dedicated helper.
- `_tooltip` is visual only. Provide accessible names and descriptions explicitly. Tooltips should add context or reveal hidden information. Do not repeat fully visible labels. Use hints for icon-only controls and show full text only when a label is actually truncated.

## Styling

- Prefer Tailwind utilities on the elements they style. Extract repeated markup when it represents a reusable component, not just to name a list of classes. Avoid `@apply`.
- Keep global defaults, fonts, theme tokens and rules that utilities cannot reasonably express in CSS. Use inline styles for values calculated at runtime.

## Local Docs development

- For local Docs development and review, run `./fake.sh WatchDocs` from the active worktree's `sln` directory. Use its single watcher at `http://127.0.0.1:5054`; do not start separate manual Docs hosts or use alternate ports. The target safely replaces the previous Docs watcher across worktrees.

## Component documentation

- Give every consumer-facing reusable component a dedicated documentation route and navigation entry.
- A component page owns that component's focused variants, states, interactions, and copyable F# examples.
- Each example should teach a distinct capability or composition. Keep titles short. Describe the component capability in titles and guidance, not the sample data or an application-specific workflow. Use realistic, concrete content in previews and copyable code. Group related states, avoid exhaustive permutations and repeated coverage of other components, and keep regression-only cases out of the public gallery. Put brief guidance beside the relevant example.
- Composition pages may demonstrate several components together, but must never be the only documentation location for a component.
- Keep supporting data constructors and tightly coupled helpers on their owning component page; do not create pages for internal implementation modules.
- Keep layout-component galleries focused on structure and behavior with minimal illustrative content, not complete application workflows.
- Keep installable building blocks under **Components**. Put assembled pages and workflows under full-page **Examples**, sharing the same financial example model. Examples is the last catalog navigation group, below Project. Its gallery opens examples in new tabs; templates own their navigation, without Preview/Code chrome. The standalone consumer projects live under `sln/src/Example`, independent of Docs, with CLI-installed editable source in Example.UI. Their top bar links to the example source on GitHub rather than a generated ZIP. Do not introduce Application/Documentation component categories or an Integration examples category.
- When adding or promoting a component, update its page registration, route, catalog group, copied-example coverage, and route/navigation contract tests in the same change.

## Public documentation destinations

- Every user-facing link, form action, workflow destination, and displayed Browser address must resolve to a real same-origin catalog route or a genuine external resource.
- Connected examples must navigate between actual server-rendered states; never use invented hosts or dead placeholder endpoints as interactive destinations.
- Use relative paths or explicit variables such as `$API_ORIGIN` in hypothetical code snippets instead of fabricated domains.
- Reserved fake hosts are allowed only in non-rendered tests that specifically verify foreign-origin or encoding behavior.
