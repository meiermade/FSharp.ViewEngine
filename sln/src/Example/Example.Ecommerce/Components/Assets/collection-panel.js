import { popoverPanel } from './popover-panel.js';
export function collectionPanel(host, cleanup) {
  const controller = new AbortController();
  const options = {signal: controller.signal};
  const panel = host.querySelector('[data-collection-panel]');
  const trigger = host.querySelector('[data-collection-trigger]');
  const { visible } = popoverPanel(host, () => panel, () => trigger, controller.signal);
  panel.addEventListener('toggle', () => {
    if (visible() && !panel.contains(document.activeElement))
      panel.querySelector('[data-groups],[data-fve-select-trigger-control]')?.focus({preventScroll:true});
  }, options);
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
  const failure = panel.querySelector('[data-collection-error]');
  let dispatching = false, source, pending = 0, lastChange;
  const commit = detail => {
    lastChange = detail;
    failure.hidden = true;
    dispatching = true;
    try { host.dispatchEvent(new CustomEvent(`${host.localName}-change`, {bubbles: true, detail})); }
    finally { dispatching = false; }
  };
  failure.querySelector('button').addEventListener('click', () => commit(lastChange), options);
  document.addEventListener('datastar-fetch', ({detail: {type, el}}) => {
    // Observe requests initiated by the consumer, never submit the form ourselves.
    if (type === 'started' && dispatching && (el === host || el === host.closest('form'))) source = el;
    if (el !== source) return;
    if (type === 'started') {
      pending++;
      panel.setAttribute('aria-busy', 'true');
    } else if (type === 'error' || type === 'retries-failed') {
      failure.hidden = false;
    } else if (type === 'finished' && --pending <= 0) {
      pending = 0;
      source = undefined;
      panel.removeAttribute('aria-busy');
    }
  }, options);
  return {panel, trigger, options, visible, count, commit};
}
