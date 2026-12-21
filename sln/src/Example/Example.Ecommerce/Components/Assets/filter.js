import { rocket } from './datastar-rocket.1.0.5.js';

rocket('fve-filter', {
  mode: 'light',
  setup: ({ host, cleanup }) => {
    const events = new AbortController();
    const on = (type, handler) => host.addEventListener(type, handler, { capture: true, signal: events.signal });
    const editor = () => host.querySelector('[data-filter-editor]');
    const categories = () => editor().querySelector('[data-categories]');
    const current = () => editor().querySelector('[data-group]:not([hidden])');
    const reset = (restoreFocus = false) => {
      const group = current();
      if (!group) return;
      group.hidden = group.disabled = true;
      for (const input of group.querySelectorAll('input')) {
        if (input.type === 'checkbox' || input.type === 'radio') input.checked = input.defaultChecked;
        else input.value = input.defaultValue;
      }
      for (const row of group.querySelectorAll('[data-filter-option]')) row.hidden = false;
      categories().hidden = false;
      if (restoreFocus) categories().querySelector(`[aria-controls="${CSS.escape(group.id)}"]`).focus();
    };
    // Share one editor so custom fields have unique IDs, even across breakpoints.
    on('beforetoggle', event => {
      if (!event.target.matches('dialog, [data-fve-popover-content]')) return;
      if (event.newState === 'closed') reset();
      if (event.target.matches('dialog')) {
        const destination = host.querySelector(event.newState === 'open' ? '[data-mobile-editor]' : '[data-fve-popover-content]');
        destination.append(editor());
      }
    });
    on('input', event => {
      if (!event.target.matches('[data-filter-search]')) return;
      const term = event.target.value.trim().toLowerCase();
      for (const row of current().querySelectorAll('[data-filter-option]')) row.hidden = !row.textContent.toLowerCase().includes(term);
    });
    on('keydown', event => {
      if (event.key === 'Enter' && event.target.matches('[data-group] input')) {
        event.preventDefault();
        current().querySelector('[data-apply]').click();
      }
    });
    on('click', event => {
      const button = event.target.closest('button');
      if (!button || !editor().contains(button)) return;
      if (button.closest('[data-categories]') && button.hasAttribute('aria-controls')) {
        const group = document.getElementById(button.getAttribute('aria-controls'));
        categories().hidden = true;
        group.hidden = group.disabled = false;
        (group.querySelector('[data-filter-search]') || group.querySelector('input:checked') || group.querySelector('input') || group.querySelector('[data-back]'))?.focus();
        return;
      }
      if (button.hasAttribute('data-back')) return reset(true);
      if (!button.matches('[data-apply], [data-remove], [data-clear]')) return;
      const group = current();
      const custom = group?.querySelector('[data-custom] input');
      let value = '';
      if (button.hasAttribute('data-apply')) {
        if (custom && !custom.reportValidity()) return;
        value = custom ? custom.value : Array.from(group.querySelectorAll('input:checked'), input => input.value).join(',');
      }
      for (const field of host.querySelectorAll('[data-committed]')) {
        if (group && field.name !== group.dataset.group) continue;
        field.value = value;
        field.disabled = !value;
      }
      const panel = editor().closest('dialog, [popover]');
      if (panel.matches('dialog')) panel.close(); else panel.hidePopover();
      host.setAttribute('data-committing', '');
      try { host.closest('form').requestSubmit(); }
      finally { host.removeAttribute('data-committing'); }
    });
    cleanup(() => events.abort());
  },
});
