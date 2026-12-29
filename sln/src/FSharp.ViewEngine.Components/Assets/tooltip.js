import { attribute } from './datastar-rocket.1.0.5.js';

// Explicit tooltips and automatic label hints share one visual, never an accessible name.
const hint = document.createElement('span');
hint.popover = 'manual';
hint.setAttribute('aria-hidden', 'true');
hint.dataset.fveTooltipPopup = '';
hint.className = 'm-2 overflow-visible max-w-[min(20rem,calc(100vw-1rem))] whitespace-normal wrap-anywhere before:absolute before:-inset-2 rounded-md bg-[var(--fve-text)] px-3 py-1.5 text-xs text-[var(--fve-surface)] motion-safe:transition-opacity duration-100 starting:open:opacity-0';
hint.style.cssText = 'position-try-fallbacks:flip-block,flip-inline;position-visibility:anchors-visible';
const text = document.createTextNode('');
const arrow = document.createElement('span');
arrow.className = 'absolute size-2.5 -translate-1/2 rotate-45 rounded-[2px] bg-inherit';
hint.append(text, arrow);
let active, timer, pressed, previous, resetPrevious;

// Only disabled controls need another focus target. Reference the native control's
// name and forward its authored descriptions, not the visual tooltip text.
const controls = 'button,input,textarea,select';
const surfaces = new WeakMap();
const descriptions = ['aria-description', 'aria-describedby'];
function syncDescription(el, surface) {
  for (const name of descriptions) {
    if (el.hasAttribute(name)) surface.setAttribute(name, el.getAttribute(name));
    else surface.removeAttribute(name);
  }
}
let nextId = 0;
function syncDisabled(el) {
  const current = surfaces.get(el);
  if (!el.isConnected || !el.matches(':disabled[data-fve-tooltip]')) {
    current?.();
    return;
  }
  if (current && el.nextElementSibling?.hasAttribute('data-fve-tooltip-surface')) return;
  current?.();
  const key = `fve-disabled-${++nextId}`;
  const anchor = el.style.anchorName;
  if (!el.id) el.id = key;
  el.style.anchorName = `--${key}`;
  const surface = document.createElement('span');
  surface.dataset.fveTooltipSurface = '';
  surface.role = 'group';
  surface.ariaDisabled = 'true';
  surface.tabIndex = 0;
  surface.setAttribute('aria-labelledby', el.id);
  syncDescription(el, surface);
  surface.className = 'absolute rounded-[var(--fve-radius-control)] focus-visible:outline-2 focus-visible:outline-[var(--fve-brand-ring)]';
  surface.style.cssText = `position-anchor:--${key};left:anchor(left);top:anchor(top);width:anchor-size(width);height:anchor-size(height)`;
  el.after(surface);
  surfaces.set(el, () => {
    surface.remove();
    if (el.id === key) el.removeAttribute('id');
    if (el.style.anchorName === `--${key}`) el.style.anchorName = anchor;
    surfaces.delete(el);
  });
}
// A Datastar attribute can be reapplied before its previous cleanup runs.
const titles = new WeakMap();
function suppressTitle(el) {
  if (!el.hasAttribute('title')) return;
  titles.set(el, el.getAttribute('title'));
  el.removeAttribute('title');
}
attribute({
  name: 'fve-tooltip',
  apply({ el }) {
    suppressTitle(el);
    if (el.matches(controls)) syncDisabled(el);
    return () => {
      if (!el.isConnected || !el.hasAttribute('data-fve-tooltip')) {
        if (active === el) dismiss();
        surfaces.get(el)?.();
        if (titles.has(el) && !el.hasAttribute('title')) el.setAttribute('title', titles.get(el));
        titles.delete(el);
      }
    };
  },
});
// A fieldset can disable controls without changing their own disabled attributes.
new MutationObserver(records => {
  for (const {target, attributeName} of records) {
    if (attributeName === 'disabled' && target.matches('fieldset')) {
      target.querySelectorAll(`[data-fve-tooltip]:is(${controls})`).forEach(syncDisabled);
    } else if (target.hasAttribute('data-fve-tooltip')) {
      if (attributeName === 'title') suppressTitle(target);
      else if (attributeName === 'disabled' && target.matches(controls)) syncDisabled(target);
      else if (surfaces.has(target) && target.nextElementSibling?.hasAttribute('data-fve-tooltip-surface'))
        syncDescription(target, target.nextElementSibling);
    }
  }
}).observe(document, { subtree: true, attributes: true, attributeFilter: ['disabled', 'title', ...descriptions] });

function trigger(target) {
  const host = target?.closest?.('[data-fve-tooltip],[data-fve-hint],[data-fve-tooltip-surface]');
  return host?.hasAttribute('data-fve-tooltip-surface') ? host.previousElementSibling : host;
}
function positionArrow() {
  if (!hint.matches(':popover-open')) return;
  const anchor = active.getBoundingClientRect();
  const box = hint.getBoundingClientRect();
  const center = (offset, size) => Math.max(10, Math.min(size - 10, offset));
  const x = anchor.right <= box.left ? 0 : anchor.left >= box.right ? box.width : center(anchor.left + anchor.width / 2 - box.left, box.width);
  const y = anchor.bottom <= box.top ? 0 : anchor.top >= box.bottom ? box.height : center(anchor.top + anchor.height / 2 - box.top, box.height);
  // Updating the popover's own style here can detach its implicit anchor in Firefox.
  arrow.style.left = `${x}px`;
  arrow.style.top = `${y}px`;
}
document.addEventListener('scroll', positionArrow, true);
window.addEventListener('resize', positionArrow);
const labelText = el => el.dataset.fveTooltip || el.dataset.fveHint || el.getAttribute('aria-label');
const labels = new MutationObserver(() => {
  text.data = labelText(active) || '';
  positionArrow();
});
const labelFits = label => label.getClientRects().length > 0 && label.scrollWidth <= label.clientWidth;
const labelSize = new ResizeObserver(entries => {
  if (entries.some(entry => labelFits(entry.target))) dismiss();
});
function dismiss() {
  clearTimeout(timer);
  labelSize.disconnect();
  labels.disconnect();
  if (hint.matches(':popover-open')) {
    previous = active;
    clearTimeout(resetPrevious);
    resetPrevious = setTimeout(() => { previous = null; }, 300);
    hint.hidePopover();
  }
  hint.remove();
  active = null;
}
function show(host, immediate) {
  if (host !== active) dismiss();
  active = host;
  clearTimeout(timer);
  if (hint.matches(':popover-open')) return;
  const sibling = previous && previous !== host && previous.parentElement === host.parentElement;
  timer = setTimeout(() => {
    if (!host.isConnected) return dismiss();
    if (!host.dataset.fveTooltip) {
      const label = host.hasAttribute('data-fve-hint-label') ? host : host.querySelector(':scope > [data-fve-hint-label]');
      if (label) {
        if (labelFits(label)) return dismiss();
        labelSize.observe(label);
      }
    }
    const side = host.dataset.fveTooltipSide || 'top';
    const rtl = host.matches(':dir(rtl)');
    hint.style.positionArea = side === 'start' ? (rtl ? 'right' : 'left') : side === 'end' ? (rtl ? 'left' : 'right') : side;
    text.data = labelText(host) || '';
    labels.observe(host, { attributes: true, attributeFilter: ['aria-label', 'data-fve-hint', 'data-fve-tooltip'] });
    document.body.append(hint);
    hint.showPopover({ source: host });
    positionArrow();
  }, immediate || sibling ? 0 : Number(host.dataset.fveTooltipDelay || 400));
}
for (const name of ['pointerover', 'focusin']) document.addEventListener(name, event => {
  if (event.pointerType === 'touch' || hint.contains(event.target)) return;
  const host = trigger(event.target);
  if (host && host !== pressed && host !== trigger(event.relatedTarget)) show(host, name === 'focusin');
});
for (const name of ['pointerout', 'focusout']) document.addEventListener(name, event => {
  if (event.pointerType === 'touch' || !active || (trigger(event.target) !== active && !hint.contains(event.target)) || trigger(event.relatedTarget) === active) return;
  clearTimeout(timer);
  timer = setTimeout(() => {
    if (!active.matches(':hover,:focus-within') && !active.nextElementSibling?.matches('[data-fve-tooltip-surface]:is(:hover,:focus)') && !hint.matches(':hover')) dismiss();
  }, 150);
});
document.addEventListener('pointerdown', event => {
  if (hint.contains(event.target)) return;
  pressed = trigger(event.target);
  if (active) dismiss();
}, true);
for (const name of ['pointerup', 'pointercancel']) document.addEventListener(name, () => { pressed = null; }, true);
document.addEventListener('click', event => {
  if (event.target.matches('[data-fve-tooltip-surface]')) show(trigger(event.target), true);
  else if (active?.contains(event.target)) dismiss();
}, true);
window.addEventListener('keydown', event => {
  if (event.key !== 'Escape' || !active) return;
  if (active.dataset.fveTooltip && hint.matches(':popover-open')) {
    event.preventDefault(); event.stopPropagation();
  }
  dismiss();
}, true);
