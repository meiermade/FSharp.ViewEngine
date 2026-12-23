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
let active, content, timer;
const labels = new MutationObserver(() => { hint.textContent = active.dataset.fveHint || active.getAttribute('aria-label'); });
function dismiss() {
  clearTimeout(timer);
  labels.disconnect();
  content?.hidePopover();
  hint.remove();
  active = content = null;
}
function show(host, immediate) {
  if (host !== active) dismiss();
  active = host;
  clearTimeout(timer);
  if (content?.matches(':popover-open')) return;
  timer = setTimeout(() => {
    if (!host.isConnected) return dismiss();
    if (host.hasAttribute('data-fve-hint')) {
      hint.textContent = host.dataset.fveHint || host.getAttribute('aria-label');
      labels.observe(host, { attributes: true, attributeFilter: ['aria-label', 'data-fve-hint'] });
      document.body.append(hint);
      content = hint;
    } else content = host.querySelector(':scope > [role=tooltip]');
    if (!content) return dismiss();
    // The hover bridge must not turn the popover into a keyboard-focusable scroll area.
    content.className = 'm-2 overflow-visible max-w-[min(16rem,calc(100vw-1rem))] whitespace-normal wrap-anywhere before:absolute before:-inset-2 rounded-md bg-[var(--fve-text)] px-2.5 py-1.5 text-xs leading-5 text-[var(--fve-surface)] shadow-lg [@media(prefers-reduced-motion:no-preference)]:transition-[display,opacity] [transition-behavior:allow-discrete] starting:open:opacity-0';
    content.showPopover({ source: host });
  }, immediate ? 0 : Number(host.getAttribute('delay') || 400));
}
for (const name of ['pointerover', 'focusin']) document.addEventListener(name, event => {
  if (event.pointerType === 'touch' || event.target === hint) return;
  const host = event.target.closest(selector);
  if (host && !host.contains(event.relatedTarget)) show(host, false);
});
for (const name of ['pointerout', 'focusout']) document.addEventListener(name, event => {
  if (event.pointerType === 'touch' || !active || (!active.contains(event.target) && event.target !== hint) || active.contains(event.relatedTarget)) return;
  clearTimeout(timer);
  timer = setTimeout(() => {
    if (!active.matches(':hover,:focus-within') && !content?.matches(':hover')) dismiss();
  }, 150);
});
document.addEventListener('pointerdown', event => {
  if (active && !active.contains(event.target) && event.target !== hint) dismiss();
}, true);
// A tap ends with pointerout even if focus hasn't moved. Reveal on the completed
// click, not on pointerdown, so scrolling past a disabled choice is harmless.
document.addEventListener('click', event => {
  if (event.target.matches('[data-fve-tooltip-control] > button:disabled + span')) show(event.target.parentElement, true);
  else if (active?.contains(event.target) && !content?.contains(event.target)) dismiss();
}, true);
window.addEventListener('keydown', event => {
  if (event.key !== 'Escape' || !active) return;
  // A fading label hint must not steal Escape from a newly focused menu.
  if (content?.matches(':popover-open') && (content !== hint || active.contains(event.target))) {
    event.preventDefault(); event.stopPropagation();
  }
  dismiss();
}, true);
