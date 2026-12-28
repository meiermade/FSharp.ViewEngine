import { rocket } from './datastar-rocket.1.0.5.js';
import { popoverPanel } from './popover-panel.js';

rocket('fve-popover', {
  mode: 'light',
  setup: ({ host, cleanup }) => {
    const events = new AbortController();
    const content = () => [...host.querySelectorAll('[data-fve-popover-content]')].find(el => el.closest('fve-popover') === host);
    const trigger = () => host.ownerDocument.getElementById(content()?.dataset.fvePopoverTrigger);
    const panel = popoverPanel(host, content, trigger, events.signal);
    host.addEventListener('toggle', event => {
      if (event.target !== content() || event.newState !== 'open' || host.getAttribute('focus-on-open') !== 'true') return;
      queueMicrotask(() => {
        if (host.isConnected && panel.visible()) content().querySelector('input:not(:disabled),select:not(:disabled),textarea:not(:disabled),button:not(:disabled),a[href],[tabindex="0"]')?.focus();
      });
    }, { signal: events.signal, capture: true });
    cleanup(() => events.abort());
  },
});
