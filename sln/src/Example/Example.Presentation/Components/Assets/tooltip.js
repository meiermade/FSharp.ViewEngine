import { rocket } from './datastar-rocket.1.0.5.js';

rocket('fve-tooltip', {
  mode: 'light',
  setup: ({ host, cleanup }) => {
    cleanup(() => { if (active === host) dismiss(); });
  },
});

// Label hints repeat information already available to assistive technology.
// Share one visual popover for them, without adding wrappers to navigation or toolbars.
const hint = document.createElement('span');
hint.popover = 'manual';
hint.setAttribute('aria-hidden', 'true');
hint.style.cssText = 'position-area:top;position-try-fallbacks:flip-block;position-visibility:anchors-visible';
const selector = 'fve-tooltip,[data-fve-hint]';
let active, content, timer, pressed, previous, resetPrevious;

// Use the actual placement after CSS anchor fallback, including when scrolling flips the tip.
function positionArrow() {
  if (!content?.matches(':popover-open')) return;
  const trigger = active.hasAttribute('data-fve-tooltip-control') ? active.firstElementChild : active;
  const anchor = trigger.getBoundingClientRect();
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
  const sibling = previous && previous !== host && previous.parentElement === host.parentElement;
  timer = setTimeout(() => {
    if (!host.isConnected) return dismiss();
    if (host.hasAttribute('data-fve-hint')) {
      const label = host.hasAttribute('data-fve-hint-label') ? host : host.querySelector(':scope > [data-fve-hint-label]');
      if (label) {
        if (labelFits(label)) return dismiss();
        labelSize.observe(label);
      }
      hint.textContent = host.dataset.fveHint || host.getAttribute('aria-label');
      labels.observe(host, { attributes: true, attributeFilter: ['aria-label', 'data-fve-hint'] });
      document.body.append(hint);
      content = hint;
    } else content = host.querySelector(':scope > [role=tooltip]');
    if (!content) return dismiss();
    // The hover bridge must not turn the popover into a keyboard-focusable scroll area.
    content.className = 'm-2 overflow-visible max-w-[min(20rem,calc(100vw-1rem))] whitespace-normal wrap-anywhere before:absolute before:-inset-2 rounded-md bg-[var(--fve-text)] px-3 py-1.5 text-xs text-[var(--fve-surface)] after:absolute after:left-[var(--tip-x)] after:top-[var(--tip-y)] after:size-2.5 after:-translate-1/2 after:rotate-45 after:rounded-[2px] after:bg-inherit motion-safe:transition-opacity duration-100 starting:open:opacity-0';
    content.showPopover({ source: host });
    positionArrow();
  }, immediate || sibling ? 0 : Number(host.getAttribute('delay') || 400));
}
for (const name of ['pointerover', 'focusin']) document.addEventListener(name, event => {
  if (event.pointerType === 'touch' || event.target === hint) return;
  const host = event.target.closest(selector);
  if (host && host !== pressed && !host.contains(event.relatedTarget)) show(host, name === 'focusin');
});
for (const name of ['pointerout', 'focusout']) document.addEventListener(name, event => {
  if (event.pointerType === 'touch' || !active || (!active.contains(event.target) && event.target !== hint) || active.contains(event.relatedTarget)) return;
  clearTimeout(timer);
  timer = setTimeout(() => {
    if (!active.matches(':hover,:focus-within') && !content?.matches(':hover')) dismiss();
  }, 150);
});
document.addEventListener('pointerdown', event => {
  if (content?.contains(event.target)) return;
  pressed = event.target.closest(selector);
  if (active) dismiss();
}, true);
for (const name of ['pointerup', 'pointercancel']) document.addEventListener(name, () => { pressed = null; }, true);
// A tap ends with pointerout even if focus hasn't moved. Reveal on the completed
// click, not on pointerdown, so scrolling past a disabled choice is harmless.
document.addEventListener('click', event => {
  if (event.target.matches('[data-fve-tooltip-control] > button:disabled + span')) show(event.target.parentElement, true);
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
