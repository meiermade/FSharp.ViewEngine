import { rocket } from './datastar-rocket.1.0.5.js';

rocket('fve-tree', {
  mode: 'light',
  setup: ({host, cleanup}) => {
    const events = new AbortController();
    const options = { signal: events.signal };
    const branch = node => node.querySelector(':scope > details');
    const control = node => node.querySelector(':scope > div > [data-tree-control]');
    const focusTarget = node => {
      const row = control(node);
      return row?.matches('a[href],button:enabled') ? row : branch(node)?.querySelector('summary');
    };
    const previous = new Map();
    const refresh = () => {
      const search = host.querySelector(':scope > input');
      if (!search && !host.querySelector('[data-tree-value]')) return;
      const term = search?.value.trim().toLowerCase() || '';
      const nodes = [...host.querySelectorAll('[data-tree-node]')];
      for (const item of nodes.reverse()) {
        const button = control(item);
        if (button?.hasAttribute('data-tree-value')) button.setAttribute('aria-pressed', String(button.dataset.treeValue === host.getAttribute('value')));
        const group = branch(item);
        const childMatch = term && group?.querySelector('[data-tree-node]:not([hidden])');
        item.hidden = !!term && !childMatch && !item.dataset.treeNode.toLowerCase().includes(term);
        if (!group) continue;
        if (term) {
          if (!previous.has(group)) previous.set(group, group.open);
          if (childMatch) group.open = true;
        } else if (previous.has(group)) group.open = previous.get(group);
      }
      if (!term) previous.clear();
      if (search) host.querySelector(':scope > [role=status]').hidden = nodes.some(node => !node.hidden);
    };
    host.addEventListener('input', refresh, options);
    host.addEventListener('click', event => {
      const button = event.target.closest('[data-tree-value]');
      if (!button || button.disabled) return;
      host.setAttribute('value', button.dataset.treeValue);
      host.dispatchEvent(new CustomEvent('fve-tree-change', { bubbles: true, detail: {value: button.dataset.treeValue} }));
    }, options);
    host.addEventListener('keydown', event => {
      if (!['ArrowLeft','ArrowRight','ArrowUp','ArrowDown','Home','End'].includes(event.key)) return;
      const controls = [...host.querySelectorAll('[data-tree-node]')].map(focusTarget).filter(el => el?.getClientRects().length);
      const item = event.target.closest('[data-tree-node]');
      if (event.target.matches('input[type=search]')) {
        if (event.key === 'ArrowDown' && controls.length) { event.preventDefault(); controls[0].focus(); }
        return;
      }
      if (!item || !event.target.matches('[data-tree-control],summary')) return;
      const index = controls.findIndex(el => el.closest('[data-tree-node]') === item), group = branch(item);
      let target;
      switch (event.key) {
        case 'ArrowDown': target = controls[index + 1]; break;
        case 'ArrowUp': target = controls[index - 1]; break;
        case 'Home': target = controls[0]; break;
        case 'End': target = controls.at(-1); break;
        case 'ArrowRight':
          if (!group) return;
          if (!group.open) group.open = true;
          else target = controls.find(el => group.contains(el) && el.closest('[data-tree-node]') !== item);
          break;
        case 'ArrowLeft': {
          const parent = item.parentElement.closest('[data-tree-node]');
          if (group?.open) group.open = false;
          else if (parent) target = focusTarget(parent);
          break;
        }
        default: return;
      }
      event.preventDefault(); target?.focus();
    }, options);
    const observer = new MutationObserver(refresh);
    observer.observe(host, {childList: true, subtree: true, attributes: true, attributeFilter: ['value', 'data-tree-node']});
    refresh();
    cleanup(() => { events.abort(); observer.disconnect(); });
  },
});
