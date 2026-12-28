// Resolve controls at use time: Datastar may replace either side of the relationship.
// Native auto popovers handle outside dismissal. Only the innermost panel restores focus on Escape.
export function popoverPanel(host, panel, trigger, signal) {
  const visible = () => !!panel()?.matches(':popover-open, :modal');
  const sync = () => trigger()?.setAttribute('aria-expanded', String(visible()));
  const unavailable = () => trigger()?.matches(':disabled, [aria-disabled=true]') ?? true;
  const show = (modal = false) => {
    if (visible() || unavailable()) return;
    if (modal) panel().showModal();
    else panel().showPopover({ source: trigger() });
    sync();
  };
  const hide = (restore = false) => {
    if (!visible()) return;
    if (panel().matches(':modal')) panel().close();
    else panel().hidePopover();
    sync();
    if (restore) trigger()?.focus({ preventScroll: true });
  };
  const capture = { signal, capture: true };
  host.addEventListener('click', event => {
    if (trigger()?.contains(event.target) && unavailable()) event.preventDefault();
  }, capture);
  host.addEventListener('keydown', event => {
    if (event.key !== 'Escape' || event.defaultPrevented || event.isComposing) return;
    if (event.target.closest(':popover-open, :modal') !== panel() || !visible()) return;
    event.preventDefault();
    hide(true);
  }, { signal });
  host.addEventListener('toggle', event => { if (event.target === panel()) sync(); }, capture);
  host.addEventListener('datastar-scope-children', sync, { signal });
  sync();
  return { visible, unavailable, show, hide };
}
