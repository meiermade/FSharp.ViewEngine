import { popoverPanel } from './popover-panel.js';
export function collectionPanel(host, cleanup) {
  const controller = new AbortController();
  const options = {signal: controller.signal};
  const mobile = matchMedia('(width < 40rem)');
  const panel = host.querySelector('[data-collection-panel]');
  const trigger = host.querySelector('[data-collection-trigger]');
  const { visible, show, hide } = popoverPanel(host, () => panel, () => trigger, controller.signal);
  const open = () => {
    show(mobile.matches);
    panel.querySelector('[data-groups],[data-fve-select-trigger-control]')?.focus({preventScroll:true});
  };
  trigger.addEventListener('click', event => {
    event.preventDefault();
    if (visible()) hide(); else open();
  }, options);
  panel.addEventListener('click', event => {
    if (event.target.closest('[data-collection-close]') || (event.target === panel && event.clientY < panel.getBoundingClientRect().top)) hide(true);
  }, options);
  mobile.addEventListener('change', () => { if (visible()) { hide(); open(); } }, options);
  const count = n => {
    const title = trigger.dataset.collectionLabel;
    const caption = n ? `${n} ${title.toLowerCase()}${n > 1 ? 's' : ''}` : title;
    trigger.dataset.active = String(n > 0);
    trigger.setAttribute('aria-label', caption);
    const text = trigger.querySelector('[data-caption]'), badge = trigger.querySelector('[data-count]');
    if (text.textContent !== caption) text.textContent = caption;
    if (badge.textContent !== String(n || '')) badge.textContent = n || '';
  };
  cleanup(() => controller.abort());
  const form = host.closest('form');
  const failure = panel.querySelector('[data-collection-error]');
  let submitted = false, pending = 0;
  const commit = () => {
    if (!form || !form.reportValidity()) return;
    submitted = true;
    failure.hidden = true;
    host.setAttribute('data-committing', '');
    try { form.requestSubmit(); }
    finally { host.removeAttribute('data-committing'); }
  };
  failure.querySelector('button').addEventListener('click', commit, options);
  document.addEventListener('datastar-fetch', ({detail: {type, el}}) => {
    if (el !== form || !submitted) return;
    if (type === 'started') {
      pending++;
      panel.setAttribute('aria-busy', 'true');
    } else if (type === 'error' || type === 'retries-failed') {
      failure.hidden = false;
    } else if (type === 'finished' && --pending <= 0) {
      pending = 0;
      submitted = false;
      panel.removeAttribute('aria-busy');
    }
  }, options);
  return {panel, trigger, options, visible, count, commit};
}
