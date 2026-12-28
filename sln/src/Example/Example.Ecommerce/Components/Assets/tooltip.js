import { attribute } from './datastar-rocket.1.0.5.js';

const tips = new WeakMap();
let nextId = 0;
const normalize = text => text?.trim().replace(/\s+/g, ' ');
const references = (el, name) => el.getAttribute(name)?.match(/\S+/g) || [];
const set = (el, name, value) => {
  if (!value) el.removeAttribute(name);
  else if (el.getAttribute(name) !== value) el.setAttribute(name, value);
};

// Datastar owns setup and teardown for native elements, including morphed content.
attribute({
  name: 'fve-tooltip',
  apply({ el, value }) {
    // Datastar applies a replacement before running the previous cleanup.
    tips.get(el)?.dispose();
    if (!value.trim()) return;
    const host = el.parentElement;
    const rendered = host?.matches('[data-fve-tooltip-control]') && host.querySelector(':scope > [role=tooltip]');
    const tip = rendered || document.createElement('span');
    if (!rendered) {
      tip.id = `fve-tooltip-auto-${++nextId}`;
      tip.role = 'tooltip';
      tip.popover = 'manual';
      document.body.append(tip);
    }
    tip.textContent = value;
    let title, fallback = false, surface;
    const originalId = el.id;
    const anchor = el.style.anchorName;
    const sync = () => {
      if (el.hasAttribute('title')) {
        title = el.getAttribute('title');
        el.removeAttribute('title');
      }
      const labelled = references(el, 'aria-labelledby').map(id => document.getElementById(id)?.textContent).join(' ');
      const explicit = el.getAttribute('aria-label');
      const label = normalize(labelled) || normalize(fallback && explicit === value ? '' : explicit) || normalize(el.textContent);
      const unnamed = !label && !el.hasAttribute('aria-labelledby') && !el.labels?.length &&
        !el.querySelector('img[alt]:not([alt=""]),[aria-label],[aria-labelledby],svg title');
      if (unnamed && el.matches('button,[role=button],a[href]')) {
        set(el, 'aria-label', value);
        fallback = true;
      } else {
        if (fallback && explicit === value) el.removeAttribute('aria-label');
        fallback = false;
      }
      const ids = references(el, 'aria-describedby').filter(id => id !== tip.id);
      if (!fallback && label !== normalize(value)) ids.push(tip.id);
      set(el, 'aria-describedby', ids.join(' '));

      // Native disabled controls cannot receive focus or taps. Keep their focus target
      // out of layout and follow fieldset changes, including the legend exception.
      if (el.matches(':disabled') && el.matches('button,input,textarea,select')) {
        if (!surface) {
          surface = document.createElement('span');
          surface.dataset.fveTooltipSurface = '';
          surface.role = 'group';
          surface.ariaDisabled = 'true';
          surface.tabIndex = 0;
          surface.className = 'absolute rounded-[var(--fve-radius-control)] focus-visible:outline-2 focus-visible:outline-[var(--fve-brand-ring)]';
          surface.style.cssText = `position-anchor:--${tip.id};left:anchor(left);top:anchor(top);width:anchor-size(width);height:anchor-size(height)`;
        }
        if (!el.id) el.id = `${tip.id}-trigger`;
        el.style.anchorName = `--${tip.id}`;
        set(surface, 'aria-labelledby', el.id);
        set(surface, 'aria-describedby', ids.join(' '));
        if (surface.previousElementSibling !== el) el.after(surface);
      } else if (surface) {
        surface.remove();
        surface = null;
        el.style.anchorName = anchor;
      }
    };
    sync();
    const observer = new MutationObserver(sync);
    observer.observe(el, { attributes: true, attributeFilter: ['aria-label', 'aria-labelledby', 'aria-describedby', 'disabled', 'title'], childList: true, characterData: true, subtree: true });
    for (let parent = el.parentElement; parent; parent = parent.parentElement) {
      if (parent.matches('fieldset')) observer.observe(parent, { attributes: true, attributeFilter: ['disabled'] });
    }
    function dispose() {
      if (tips.get(el)?.dispose !== dispose) return;
      observer.disconnect();
      if (active === el) dismiss();
      tips.delete(el);
      if (!rendered) tip.remove();
      surface?.remove();
      if (el.style.anchorName === `--${tip.id}`) el.style.anchorName = anchor;
      if (!originalId && el.id === `${tip.id}-trigger`) el.removeAttribute('id');
      if (fallback && el.getAttribute('aria-label') === value) el.removeAttribute('aria-label');
      if (title != null && !el.hasAttribute('title')) el.setAttribute('title', title);
      set(el, 'aria-describedby', references(el, 'aria-describedby').filter(id => id !== tip.id).join(' '));
    }
    tips.set(el, { tip, dispose });
    return dispose;
  },
});

// Label hints repeat information already available to assistive technology.
// Share one visual popover for them, without adding wrappers to navigation or toolbars.
const hint = document.createElement('span');
hint.popover = 'manual';
hint.setAttribute('aria-hidden', 'true');
hint.style.cssText = 'position-area:top;position-try-fallbacks:flip-block;position-visibility:anchors-visible';
const selector = '[data-fve-tooltip],[data-fve-hint],[data-fve-tooltip-surface]';
function trigger(target) {
  const host = target?.closest?.(selector);
  return host?.hasAttribute('data-fve-tooltip-surface') ? host.previousElementSibling : host;
}
let active, content, timer, pressed, previous, resetPrevious;

// Use the actual placement after CSS anchor fallback, including when scrolling flips the tip.
function positionArrow() {
  if (!content?.matches(':popover-open')) return;
  const anchor = active.getBoundingClientRect();
  const box = content.getBoundingClientRect();
  const center = (offset, size) => Math.max(10, Math.min(size - 10, offset));
  const x = anchor.right <= box.left ? 0 : anchor.left >= box.right ? box.width : center(anchor.left + anchor.width / 2 - box.left, box.width);
  const y = anchor.bottom <= box.top ? 0 : anchor.top >= box.bottom ? box.height : center(anchor.top + anchor.height / 2 - box.top, box.height);
  content.style.setProperty('--tip-x', `${x}px`);
  content.style.setProperty('--tip-y', `${y}px`);
}
document.addEventListener('scroll', positionArrow, true);
window.addEventListener('resize', positionArrow);
const labels = new MutationObserver(() => {
  hint.textContent = active.dataset.fveHint || active.getAttribute('aria-label');
  positionArrow();
});
// Automatic label hints are useful only while the label is hidden or clipped.
const labelFits = label => label.getClientRects().length > 0 && label.scrollWidth <= label.clientWidth;
const labelSize = new ResizeObserver(entries => {
  if (entries.some(entry => labelFits(entry.target))) dismiss();
});
function dismiss() {
  clearTimeout(timer);
  labelSize.disconnect();
  labels.disconnect();
  if (content?.matches(':popover-open')) {
    previous = active;
    clearTimeout(resetPrevious);
    resetPrevious = setTimeout(() => { previous = null; }, 300);
    content.hidePopover();
  }
  hint.remove();
  active = content = null;
}
function show(host, immediate) {
  if (host !== active) dismiss();
  active = host;
  clearTimeout(timer);
  if (content?.matches(':popover-open')) return;
  const group = el => el.parentElement?.matches('[data-fve-tooltip-control]') ? el.parentElement.parentElement : el.parentElement;
  const sibling = previous && previous !== host && group(previous) === group(host);
  timer = setTimeout(() => {
    if (!host.isConnected) return dismiss();
    if (tips.has(host)) {
      content = tips.get(host).tip;
      const side = host.dataset.fveTooltipSide || 'top';
      const rtl = host.matches(':dir(rtl)');
      content.style.positionArea = side === 'start' ? (rtl ? 'right' : 'left') : side === 'end' ? (rtl ? 'left' : 'right') : side;
      content.style.positionTryFallbacks = 'flip-block,flip-inline';
    } else if (host.hasAttribute('data-fve-hint')) {
      const label = host.hasAttribute('data-fve-hint-label') ? host : host.querySelector(':scope > [data-fve-hint-label]');
      if (label) {
        if (labelFits(label)) return dismiss();
        labelSize.observe(label);
      }
      hint.textContent = host.dataset.fveHint || host.getAttribute('aria-label');
      labels.observe(host, { attributes: true, attributeFilter: ['aria-label', 'data-fve-hint'] });
      document.body.append(hint);
      content = hint;
    }
    if (!content) return dismiss();
    // The hover bridge must not turn the popover into a keyboard-focusable scroll area.
    content.className = 'm-2 overflow-visible max-w-[min(20rem,calc(100vw-1rem))] whitespace-normal wrap-anywhere before:absolute before:-inset-2 rounded-md bg-[var(--fve-text)] px-3 py-1.5 text-xs text-[var(--fve-surface)] after:absolute after:left-[var(--tip-x)] after:top-[var(--tip-y)] after:size-2.5 after:-translate-1/2 after:rotate-45 after:rounded-[2px] after:bg-inherit motion-safe:transition-opacity duration-100 starting:open:opacity-0';
    content.showPopover({ source: host });
    positionArrow();
  }, immediate || sibling ? 0 : Number(host.dataset.fveTooltipDelay || 400));
}
for (const name of ['pointerover', 'focusin']) document.addEventListener(name, event => {
  if (event.pointerType === 'touch' || content?.contains(event.target)) return;
  const host = trigger(event.target);
  if (host && host !== pressed && host !== trigger(event.relatedTarget)) show(host, name === 'focusin');
});
for (const name of ['pointerout', 'focusout']) document.addEventListener(name, event => {
  if (event.pointerType === 'touch' || !active || (trigger(event.target) !== active && !content?.contains(event.target)) || trigger(event.relatedTarget) === active) return;
  clearTimeout(timer);
  timer = setTimeout(() => {
    if (!active.matches(':hover,:focus-within') && !active.nextElementSibling?.matches('[data-fve-tooltip-surface]:is(:hover,:focus)') && !content?.matches(':hover')) dismiss();
  }, 150);
});
document.addEventListener('pointerdown', event => {
  if (content?.contains(event.target)) return;
  pressed = trigger(event.target);
  if (active) dismiss();
}, true);
for (const name of ['pointerup', 'pointercancel']) document.addEventListener(name, () => { pressed = null; }, true);
// A tap ends with pointerout even if focus hasn't moved. Reveal on the completed
// click, not on pointerdown, so scrolling past a disabled choice is harmless.
document.addEventListener('click', event => {
  if (event.target.matches('[data-fve-tooltip-surface]')) show(trigger(event.target), true);
  else if (active?.contains(event.target) && !content?.contains(event.target)) dismiss();
}, true);
window.addEventListener('keydown', event => {
  if (event.key !== 'Escape' || !active) return;
  // A visual label repeats the control name; let Escape reach the enclosing drawer or menu.
  if (content !== hint && content?.matches(':popover-open')) {
    event.preventDefault(); event.stopPropagation();
  }
  dismiss();
}, true);
