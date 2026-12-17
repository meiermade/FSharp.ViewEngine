import { rocket } from './datastar-rocket.1.0.5.js';

rocket('fve-combobox', {
  mode: 'light',
  setup: ({ host, cleanup }) => {
    const events = new AbortController();
    const on = (type, handler) => host.addEventListener(type, handler, { signal: events.signal });
    const field = () => host.querySelector('input[role=combobox]');
    const panel = () => host.querySelector('[popover]');
    const options = () => [...host.querySelectorAll('[role=option]:not(:disabled):not([hidden])')];
    let active, dismissed = true;
    function highlight(option) {
      active?.removeAttribute('data-active');
      active?.setAttribute('aria-selected', 'false');
      active = option;
      if (!option) return field()?.removeAttribute('aria-activedescendant');
      option.id ||= `${field().id}-option-${options().indexOf(option)}`;
      option.dataset.active = '';
      option.setAttribute('aria-selected', 'true');
      field().setAttribute('aria-activedescendant', option.id);
      option.scrollIntoView({ block: 'nearest' });
    }
    function sync() {
      const input = field(), popup = panel();
      if (!input || !popup) return;
      highlight(null);
      const show = !dismissed && input.matches(':focus:not(:disabled):not([readonly])') && options().length > 0;
      if (show !== popup.matches(':popover-open')) popup.togglePopover(show);
      input.setAttribute('aria-expanded', String(show));
    }
    function close() { dismissed = true; sync(); }
    function refresh(event) {
      if (event.target !== field()) return;
      dismissed = false;
      const query = field().value.toLocaleLowerCase().trim();
      for (const item of host.querySelectorAll('[role=option]')) item.hidden = !item.textContent.toLocaleLowerCase().includes(query);
      sync();
    }
    on('input', refresh);
    on('focusin', refresh);
    on('focusout', event => { if (!host.contains(event.relatedTarget)) close(); });
    on('mousedown', event => { if (event.target.closest('[role=option]')) event.preventDefault(); });
    on('click', event => {
      const item = event.target.closest('[role=option]');
      if (!item || !options().includes(item)) return;
      const input = field();
      input.value = item.value;
      input.dispatchEvent(new Event('change', { bubbles: true }));
      close();
    });
    on('keydown', event => {
      if (event.target !== field() || event.isComposing) return;
      if (event.key === 'ArrowDown' || event.key === 'ArrowUp') {
        const items = options();
        if (!items.length || field().readOnly) return;
        event.preventDefault();
        const index = items.indexOf(active);
        dismissed = false;
        sync();
        highlight(items[event.key === 'ArrowDown' ? (index + 1) % items.length : index <= 0 ? items.length - 1 : index - 1]);
      } else if (event.key === 'Enter' && active && panel().matches(':popover-open')) {
        event.preventDefault();
        active.click();
      } else if (event.key === 'Escape' && panel().matches(':popover-open')) {
        event.preventDefault(); event.stopPropagation(); close();
      }
    });
    const observer = new MutationObserver(sync);
    observer.observe(host, { childList: true, subtree: true, characterData: true });
    cleanup(() => { observer.disconnect(); events.abort(); });
  },
});
