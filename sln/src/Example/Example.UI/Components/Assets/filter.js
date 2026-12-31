import {rocket} from './datastar-rocket.1.0.5.js';
import {collectionPanel} from './collection-panel.js';

rocket('fve-filter', {
  mode: 'light',
  setup: ({host, cleanup}) => {
    const {panel, options, visible, count, commit} = collectionPanel(host, cleanup);
    const fields = () => [...panel.querySelectorAll('[data-committed]')];
    const editors = () => [...panel.querySelectorAll('[data-editor]')];
    const categories = () => [...panel.querySelectorAll('[data-category]')];
    let current;
    const refresh = () => {
      const editor = editors().find(el => el.dataset.editor === current);
      if (!editor) current = undefined;
      panel.querySelector('[data-groups]').hidden = !!editor;
      for (const el of editors()) {
        if (el.hidden !== (el !== editor)) el.hidden = el !== editor;
        // Hidden drafts must not participate in form validation or submission.
        if (el.disabled !== el.hidden) el.disabled = el.hidden;
      }
      count(fields().filter(input => !input.disabled).length);
    };
    const changed = name => commit({name, values: Object.fromEntries(fields().filter(input => !input.disabled).map(input => [input.name, input.value]))});
    const update = (name, value) => {
      const field = fields().find(input => input.name === name);
      if (field.value === value) return;
      field.value = value;
      field.disabled = !value;
      refresh();
      changed(name);
    };
    panel.addEventListener('pointermove', event => {
      if (event.pointerType !== 'touch') event.target.closest('[data-category]')?.focus({preventScroll:true});
    }, options);
    panel.addEventListener('pointerout', event => {
      const row = event.target.closest('[data-category]');
      if (row && document.activeElement === row && !row.contains(event.relatedTarget) && event.pointerType !== 'touch') {
        row.closest('[data-groups]').focus({preventScroll:true});
      }
    }, options);
    panel.addEventListener('keydown', event => {
      if (!event.target.closest('[data-groups]')) return;
      const rows = categories(), index = rows.indexOf(event.target);
      let next;
      switch (event.key) {
        case 'ArrowDown': next = (index + 1) % rows.length; break;
        case 'ArrowUp': next = index <= 0 ? rows.length - 1 : index - 1; break;
        case 'Home': next = 0; break;
        case 'End': next = rows.length - 1; break;
        default: return;
      }
      event.preventDefault();
      rows[next]?.focus();
    }, options);
    panel.addEventListener('click', event => {
      const button = event.target.closest('button');
      if (!button) return;
      if (button.hasAttribute('data-category')) {
        current = button.dataset.category;
        refresh();
        const editor = document.getElementById(button.getAttribute('aria-controls'));
        (editor.querySelector('input:not([type=hidden]),[tabindex="0"],select,textarea') ?? editor.querySelector('[data-back]')).focus();
        host.dispatchEvent(new CustomEvent('fve-filter-edit', {bubbles:true, detail:{name:current}}));
      } else if (button.matches('[data-back],[data-remove]')) {
        const name = current;
        current = undefined;
        refresh();
        categories().find(el => el.dataset.category === name)?.focus();
        if (button.matches('[data-remove]')) update(name, '');
      } else if (button.matches('[data-clear]')) {
        for (const input of fields()) { input.disabled = true; input.value = ''; }
        refresh(); categories()[0]?.focus(); changed(null);
      }
    }, options);
    const select = event => {
      const editor = event.target.closest('[data-editor]');
      if (!editor) return;
      event.stopPropagation();
      update(editor.dataset.editor, event.detail.values.join(','));
    };
    panel.addEventListener('fve-choice-list-change', select, options);
    panel.addEventListener('fve-select-change', select, options);
    panel.addEventListener('change', event => {
      const editor = event.target.closest('[data-editor]');
      if (!editor || event.target.closest('fve-choice-list,fve-select')) return;
      const controls = [...editor.querySelectorAll('input:not([type=hidden]),select,textarea')];
      if (controls.some(el => !el.checkValidity())) return;
      const values = controls.map(el => el.value);
      update(editor.dataset.editor, values.some(Boolean) ? values.join(',') : '');
    }, options);
    const reset = () => { if (!visible()) { current = undefined; refresh(); } };
    panel.addEventListener('toggle', reset, options);
    panel.addEventListener('close', reset, options);
    const observer = new MutationObserver(refresh);
    observer.observe(panel, {subtree:true, childList:true, attributes:true, attributeFilter:['data-filter-content','disabled','value']});
    cleanup(() => observer.disconnect());
    refresh();
  }
});
