import { rocket } from './datastar-rocket.1.0.5.js';

function setup({ host, $$, effect, cleanup }) {
    const suggesting = host.localName === 'fve-input-suggestions';
    let highlightFirst = false, hidingEmpty = false;
    const events = new AbortController(), options = { signal: events.signal };
    const readSettings = () => suggesting
      ? { searchable: true, position: 'block-end span-inline-end', filter: host.dataset.filter !== 'false', initial: [], query: '', blocked: [], unavailable: host.querySelector('input')?.matches(':disabled,[readonly]') }
      : JSON.parse(host.getAttribute('settings'));
    let settings = readSettings(), baseline = settings.initial, frame;
    let pointerX = NaN, pointerY = NaN;
    const fieldId = host.dataset.fveSelectField;
    const trigger = () => host.querySelector('[data-fve-select-trigger-control]');
    const popup = () => [...host.querySelectorAll('[data-fve-select-content]')].find(el => el.closest('fve-select,fve-input-suggestions') === host);
    const listbox = () => popup()?.querySelector('[data-fve-select-options]');
    const allOptions = () => [...(listbox()?.querySelectorAll('[data-fve-option-value]') || [])];
    const set = (node, key, value) => {
      if (!node) return;
      if (value == null) { if (node.hasAttribute(key)) node.removeAttribute(key); }
      else if (node.getAttribute(key) !== String(value)) node.setAttribute(key, String(value));
    };
    const hidden = (node, value) => { if (node && node.hidden !== value) node.hidden = value; };
    const text = (node, value) => { if (node && node.textContent !== value) node.textContent = value; };
    const name = () => {
      const control = trigger();
      return control?.getAttribute('aria-labelledby')?.split(/\s+/).map(id => document.getElementById(id)?.textContent || '').join(' ') || control?.getAttribute('aria-label') || [...(control?.labels || [])].map(label => label.textContent.trim()).join(' ') || settings.label;
    };
    const initial = [...host.querySelectorAll('[data-fve-select-values] input')].map(field => ({ value: field.value, label: field.dataset.fveChoiceLabel || settings.initial.find(item => item.value === field.value)?.label || '' })).filter(item => settings.multiple || item.label);
    let committed = trigger()?.value;
    $$('selected', initial); $$('query', settings.query); $$('open', false);
    $$('active', ''); $$('typeahead', ''); $$('typeaheadTime', 0);
    const ready = () => {
      const panel = popup();
      return panel && !panel.hasAttribute('data-fve-select-loading') && (!panel.hasAttribute('data-fve-select-query') || panel.dataset.fveSelectQuery === $$.query);
    };
    const visible = () => allOptions().filter(item => !item.disabled && !item.hidden);
    const position = () => {
      const panel = popup(), control = trigger();
      if (!panel?.isConnected || !control || !panel.matches(':popover-open')) return;
      const scroll = listbox() || panel, bounds = control.getBoundingClientRect(), viewport = window.visualViewport;
      const top = (viewport?.offsetTop || 0) + 8, bottom = (viewport?.offsetTop || 0) + (viewport?.height || innerHeight) - 8;
      panel.style.positionArea = settings.position; panel.style.margin = '0.25rem 0'; panel.style.translate = '';
      panel.style.top = 'auto'; panel.style.bottom = 'auto'; panel.style.left = 'auto'; panel.style.right = 'auto';
      const leftEdge = (viewport?.offsetLeft || 0) + 8, rightEdge = (viewport?.offsetLeft || 0) + (viewport?.width || innerWidth) - 8;
      const available = Math.max(0, rightEdge - leftEdge);
      panel.style.minWidth = Math.min(bounds.width, available) + 'px';
      panel.style.maxWidth = available + 'px';
      panel.style.width = suggesting ? 'anchor-size(width)' : 'max-content'; panel.style.maxHeight = '';
      const limit = parseFloat(getComputedStyle(panel).maxHeight), padding = parseFloat(getComputedStyle(panel).paddingTop) || 0;
      panel.style.maxHeight = Math.max(0, Math.min(limit, bottom - top)) + 'px';
      if (settings.aligned && !matchMedia('(pointer: coarse)').matches) {
        scroll.scrollTop = 0;
        const selected = panel.querySelector('[role=option][aria-selected=true]') || panel.querySelector('[role=option]:not(:disabled)');
        if (selected) {
          const item = selected.getBoundingClientRect(), box = panel.getBoundingClientRect();
          const height = box.height, center = (bounds.top + bounds.bottom) / 2, itemCenter = item.top - box.top + item.height / 2;
          const minOffset = Math.max(item.height / 2 + padding, itemCenter - (scroll.scrollHeight - scroll.clientHeight), center - (bottom - height));
          const maxOffset = Math.min(height - item.height / 2 - padding, itemCenter, center - top);
          if (minOffset <= maxOffset) {
            const offset = Math.max(minOffset, Math.min(maxOffset, itemCenter));
            const width = box.width;
            panel.style.positionArea = 'none'; panel.style.margin = '0'; panel.style.width = width + 'px';
            panel.style.top = (center - offset) + 'px'; panel.style.left = Math.max(leftEdge, Math.min(bounds.left, rightEdge - width)) + 'px';
            scroll.scrollTop = itemCenter - offset; return;
          }
        }
      }
      const below = Math.max(0, bottom - bounds.bottom), above = Math.max(0, bounds.top - top), useBelow = below >= panel.offsetHeight || below >= above;
      panel.style.positionArea = useBelow ? settings.position : settings.position.replace('block-end', 'block-start');
      panel.style.maxHeight = Math.max(0, Math.min(limit, (useBelow ? below : above) - 4)) + 'px';
      const box = panel.getBoundingClientRect();
      const shift = Math.max(leftEdge, Math.min(box.left, rightEdge - box.width)) - box.left;
      // A left inset can change the browser's anchor fallback and move the popup again.
      if (shift) panel.style.translate = `${shift}px 0`;
      const selected = panel.querySelector('[role=option][aria-selected=true]');
      if (selected) { const itemTop = selected.getBoundingClientRect().top - scroll.getBoundingClientRect().top + scroll.scrollTop; scroll.scrollTop = Math.max(0, itemTop + selected.offsetHeight / 2 - scroll.clientHeight / 2); }
    };
    const positionSoon = () => { cancelAnimationFrame(frame); frame = requestAnimationFrame(position); };
    const syncSelection = (control, selected) => {
      const values = host.querySelector('[data-fve-select-values]');
      const needed = settings.multiple || selected.length ? selected : [{ value: '', label: '' }];
      const fields = [...values.querySelectorAll('input')];
      needed.forEach((choice, index) => {
        const field = fields[index] || document.createElement('input');
        if (!fields[index]) { field.type = 'hidden'; values.append(field); }
        if (!settings.multiple) field.id = fieldId + '-value';
        if (field.name !== settings.name) field.name = settings.name;
        if (field.value !== choice.value) field.value = choice.value;
        set(field, 'data-fve-choice-label', choice.label);
        if (field.disabled !== settings.disabled) field.disabled = settings.disabled;
      });
      for (const field of fields.slice(needed.length)) field.remove();
      const summary = selected.length ? selected.slice(0, 2).map(item => item.label).join(', ') + (selected.length > 2 ? ' + ' + (selected.length - 2) + ' more' : '') : settings.placeholder;
      text(host.querySelector('[data-fve-select-label]'), summary);
      if (settings.searchable) {
        const display = $$.open ? $$.query : selected.length ? summary : '';
        if (control.value !== display) control.value = display;
        control.placeholder = $$.open && selected.length ? summary : settings.placeholder;
      }
      text(host.querySelector('[data-fve-select-announcement]'), selected.length + ' selected');
    };
    const synchronize = () => {
      const panel = popup(), control = trigger();
      if (!host.isConnected || !control || !panel || !listbox()) return;
      const label = name(), selected = $$.selected;
      if (!suggesting) syncSelection(control, selected);
      const loaded = ready();
      panel.id ||= fieldId + '-popup'; listbox().id ||= fieldId + '-options';
      set(control, 'aria-controls', listbox().id);
      if (!settings.searchable) set(control, 'popovertarget', panel.id);
      else {
        const pending = suggesting ? panel.hasAttribute('data-fve-select-loading') : !loaded;
        set(control, 'aria-busy', settings.pending || ($$.open && pending) ? 'true' : null);
        listbox().tabIndex = -1;
        const clearSearch = host.querySelector('[data-fve-select-action=clear-search]');
        set(clearSearch, 'aria-label', 'Clear Search ' + label);
        hidden(clearSearch, !$$.open || !$$.query);
        hidden(host.querySelector('[data-fve-select-chevron]'), $$.open && !!$$.query);
      }
      set(panel, 'aria-label', label + ' options'); set(listbox(), 'aria-label', label);
      set(listbox(), 'aria-multiselectable', settings.multiple ? 'true' : null); set(listbox(), 'aria-required', settings.required);
      set(listbox(), 'aria-busy', loaded ? null : 'true');
      const query = settings.filter ? $$.query.trim().toLowerCase() : '';
      const items = allOptions();
      for (const item of items) {
        item.id ||= fieldId + '-option-v' + [...new TextEncoder().encode(item.dataset.fveOptionValue)].map(byte => byte.toString(16).padStart(2, '0')).join('');
        const disabled = item.hasAttribute('data-fve-option-disabled') || settings.unavailable || settings.blocked.includes(item.dataset.fveOptionValue);
        if (item.disabled !== disabled) item.disabled = disabled;
        const chosen = selected.some(choice => choice.value === item.dataset.fveOptionValue);
        hidden(item, !loaded || !item.dataset.fveOptionLabel.includes(query));
        if (highlightFirst && !item.hidden && !disabled) {
          highlightFirst = false;
          $$.active = item.id;
          listbox().scrollTop = 0;
        }
        set(item, 'aria-disabled', disabled); set(item, 'aria-selected', chosen); set(item, 'data-active', $$.active === item.id ? 'true' : null);
        const check = item.querySelector('[data-fve-select-check]');
        if (check) {
          hidden(check, suggesting && !chosen);
          check.style.visibility = chosen ? '' : 'hidden';
        }
      }
      for (const group of listbox().querySelectorAll('[role=group]')) hidden(group, !group.querySelector('[role=option]:not([hidden])'));
      hidden(panel.querySelector('[data-fve-select-multiple-actions]'), !settings.multiple);
      const all = panel.querySelector('[data-fve-select-action=all]'), clear = panel.querySelector('[data-fve-select-action=clear]');
      const actionLabel = settings.searchable && !settings.filter ? 'Select all results' : 'Select all';
      text(all, actionLabel); set(all, 'aria-label', actionLabel + ' ' + label);
      all.disabled = settings.unavailable || !loaded || !items.some(option => !option.disabled && !option.hidden && option.getAttribute('aria-selected') !== 'true');
      set(clear, 'aria-label', 'Clear ' + label); clear.disabled = settings.unavailable || !selected.length;
      hidden(panel.querySelector('[data-fve-select-busy]'), loaded); hidden(panel.querySelector('[data-fve-select-error]'), !loaded);
      hidden(panel.querySelector('[data-fve-select-footer]'), !loaded);
      const anyMatch = items.some(item => !item.hidden);
      hidden(panel.querySelector('[data-fve-select-empty]'), !loaded || anyMatch);
      const currentResults = loaded && (anyMatch || panel.hasAttribute('data-fve-select-query'));
      const expanded = $$.open && !settings.unavailable && (!suggesting || (currentResults && control.matches(':focus')));
      const active = expanded && $$.active && items.some(i => i.id === $$.active && !i.disabled && !i.hidden) ? $$.active : null;
      set(control, 'aria-expanded', expanded);
      if (settings.searchable || !settings.multiple) set(control, 'aria-activedescendant', active);
      set(listbox(), 'aria-activedescendant', active);
      if (expanded && !panel.matches(':popover-open')) { panel.showPopover({ source: control }); positionSoon(); }
      else if (!expanded && panel.matches(':popover-open')) {
        hidingEmpty = suggesting && $$.open;
        panel.hidePopover();
        hidingEmpty = false;
      }
    };
    const changed = (choices, option = null) => {
      const previous = JSON.stringify($$.selected.map(item => item.value));
      const values = choices.map(item => item.value);
      $$.selected = choices; synchronize();
      if (previous !== JSON.stringify(values)) {
        const target = settings.multiple ? host : host.querySelector('[data-fve-select-values] input');
        target.dispatchEvent(new Event('change', { bubbles: true }));
      }
      host.dispatchEvent(new CustomEvent('fve-select-change', { bubbles: true, detail: { value: values[0] || '', values, selected: choices, option } }));
    };
    const focusContent = () => (settings.searchable ? trigger() : listbox())?.focus();
    const activate = item => { $$.active = item?.id || ''; queueMicrotask(() => { if (host.isConnected && $$.open) document.getElementById($$.active)?.scrollIntoView({ block: 'nearest' }); }); };
    const preferred = () => visible().find(item => item.getAttribute('aria-selected') === 'true') || visible()[0];
    const open = () => {
      $$.open = true; synchronize();
      (settings.multiple && !settings.searchable ? listbox() : trigger()).focus();
    };
    const choose = item => {
      if (!item || item.disabled || settings.unavailable || !ready()) return;
      $$.active = item.id; $$.typeahead = '';
      const value = item.dataset.fveOptionValue, label = item.dataset.fveOptionText;
      if (suggesting) {
        const input = trigger();
        $$.open = false;
        input.value = value;
        // A committed remote result ends the lookup, even if the next query repeats it.
        if (popup().hasAttribute('data-fve-select-query')) popup().dataset.fveSelectQuery = '';
        synchronize();
        input.dispatchEvent(new InputEvent('input', { bubbles: true, inputType: 'insertReplacementText', data: value }));
        input.dispatchEvent(new Event('change', { bubbles: true }));
        input.dispatchEvent(new CustomEvent('fve-input-suggestion', { bubbles: true, detail: { value, label, option: item } }));
        return;
      }
      if (settings.multiple) { changed($$.selected.some(item => item.value === value) ? $$.selected.filter(item => item.value !== value) : [...$$.selected, { value, label }], item); focusContent(); }
      else { $$.open = false; trigger().focus(); changed([{ value, label }], item); }
    };
    host.addEventListener('input', event => {
      if (!settings.multiple && event.target.matches('[data-fve-select-values] input')) {
        const item = allOptions().find(option => option.dataset.fveOptionValue === event.target.value);
        $$.selected = item ? [{ value: item.dataset.fveOptionValue, label: item.dataset.fveOptionText }] : [];
        synchronize(); return;
      }
      if (!settings.searchable || event.target !== trigger() || settings.unavailable) return;
      // Notify native bindings on acceptance without starting another search.
      if (suggesting && !event.isTrusted && event.inputType === 'insertReplacementText') return;
      $$.query = event.target.value; $$.active = '';
      highlightFirst = !!$$.query.trim() && !event.isComposing;
      $$.open = !suggesting || highlightFirst;
      synchronize();
      positionSoon();
    }, options);
    host.addEventListener('change', event => {
      if (!settings.searchable || event.target !== trigger()) return;
      // Ignore search drafts and the browser's blur event after an explicit selection.
      if (!suggesting || event.target.value === committed) event.stopPropagation();
      else committed = event.target.value;
    }, { ...options, capture: true });
    host.addEventListener('focusin', event => {
      if (event.target === trigger() && settings.searchable && !suggesting && !$$.open) trigger().select();
    }, options);
    host.addEventListener('focusout', event => {
      if (settings.searchable && !host.contains(event.relatedTarget)) { highlightFirst = false; $$.open = false; }
    }, options);
    host.addEventListener('click', event => {
      const item = event.target.closest('[data-fve-option-value]');
      if (settings.unavailable && (trigger()?.contains(event.target) || popup()?.contains(event.target)) || item?.disabled) { event.preventDefault(); event.stopPropagation(); }
    }, { ...options, capture: true });
    host.addEventListener('mousedown', event => { if (event.target.closest('[data-fve-option-value], [data-fve-select-action]')) event.preventDefault(); }, options);
    host.addEventListener('click', event => {
      if (event.defaultPrevented || event.target.closest('fve-select,fve-input-suggestions') !== host) return;
      if (trigger()?.contains(event.target)) {
        if (settings.searchable) { if (!suggesting && !$$.open) open(); return; }
        event.preventDefault();
        if ($$.open) $$.open = false; else { open(); if (!settings.multiple) activate(preferred()); }
        return;
      }
      const item = event.target.closest('[data-fve-option-value]');
      if (item) { choose(item); return; }
      const action = event.target.closest('[data-fve-select-action]');
      if (!action || settings.unavailable) return;
      switch (action.dataset.fveSelectAction) {
        case 'clear-search': {
          const control = trigger();
          control.focus(); control.value = '';
          control.dispatchEvent(new Event('input', { bubbles: true }));
          break;
        }
        case 'all':
          focusContent();
          if (ready()) changed([...$$.selected, ...visible().filter(option => !$$.selected.some(item => item.value === option.dataset.fveOptionValue)).map(item => ({ value: item.dataset.fveOptionValue, label: item.dataset.fveOptionText }))]);
          break;
        case 'clear': focusContent(); changed([]); break;
      }
    }, options);
    host.addEventListener('keydown', event => {
      if (event.defaultPrevented || event.isComposing || settings.unavailable || event.target.closest('fve-select,fve-input-suggestions') !== host) return;
      const searching = settings.searchable, onTrigger = event.target === trigger();
      if (suggesting && !popup().matches(':popover-open') && event.key !== 'Escape') return;
      if (searching && $$.open && event.key === 'Tab') {
        // Top-layer popovers do not follow the input in every browser's tab order.
        const first = popup().querySelector('[data-fve-select-multiple-actions]:not([hidden]) button:enabled, [data-fve-select-footer]:not([hidden]) :is(button:enabled,a[href])');
        if (first && onTrigger && !event.shiftKey) { event.preventDefault(); first.focus(); return; }
        if (event.target === first && event.shiftKey) { event.preventDefault(); trigger().focus(); return; }
        return;
      }
      if (!onTrigger && event.target !== listbox() && event.key !== 'Escape') return;
      const available = visible(), index = available.findIndex(item => item.id === $$.active), key = event.key;
      if (key === 'Escape' && $$.open) { highlightFirst = false; event.preventDefault(); event.stopPropagation(); $$.open = false; $$.typeahead = ''; synchronize(); trigger().focus(); }
      else if (key === 'Tab' && $$.open) { if (!settings.multiple) choose(available[index]); else trigger().focus(); $$.open = false; }
      else if (event.altKey && key === 'ArrowUp' && $$.open && !searching) { event.preventDefault(); if (!settings.multiple) choose(available[index]); else { $$.open = false; synchronize(); trigger().focus(); } }
      else if (key === 'ArrowDown' || key === 'ArrowUp') {
        event.preventDefault(); const wasOpen = $$.open; open();
        if (event.altKey) { if (!wasOpen) activate(preferred()); return; }
        if (searching) activate(available.at(((index < 0 ? key === 'ArrowDown' ? -1 : 0 : index) + (key === 'ArrowDown' ? 1 : -1) + available.length) % available.length));
        else if (!wasOpen) activate(key === 'ArrowDown' ? preferred() : visible()[0]);
        else activate(available[Math.max(0, Math.min(available.length - 1, (index < 0 ? 0 : index + (key === 'ArrowDown' ? 1 : -1))))]);
      } else if ((key === 'Home' || key === 'End') && !searching) { event.preventDefault(); open(); activate(key === 'Home' ? visible()[0] : visible().at(-1)); }
      else if (!searching && (key === 'PageUp' || key === 'PageDown')) { event.preventDefault(); open(); activate(visible()[Math.max(0, Math.min(visible().length - 1, index < 0 ? 0 : index + (key === 'PageDown' ? 10 : -10)))]); }
      else if (key === 'Enter' && (!searching || ($$.open && index >= 0)) || !searching && key === ' ') { event.preventDefault(); if ($$.open && $$.active) choose(available[index]); else { open(); activate(preferred()); } }
      else if (!searching && key.length === 1 && key !== ' ' && !event.altKey && !event.ctrlKey && !event.metaKey) {
        event.preventDefault(); $$.typeahead = Date.now() - $$.typeaheadTime > 700 ? key.toLowerCase() : $$.typeahead + key.toLowerCase(); $$.typeaheadTime = Date.now(); open();
        const text = [...$$.typeahead].every(character => character === $$.typeahead[0]) ? $$.typeahead[0] : $$.typeahead, start = Math.max(0, index + 1), choices = visible();
        activate([...choices.slice(start), ...choices.slice(0, start)].find(item => item.dataset.fveOptionLabel.startsWith(text)) || document.getElementById($$.active));
      }
    }, options);
    const moved = event => event.pointerType !== 'touch' && (event.clientX !== pointerX || event.clientY !== pointerY);
    host.addEventListener('pointermove', event => { const item = event.target.closest('[data-fve-option-value]'); if (item && !item.disabled && ready() && moved(event)) $$.active = item.id; }, options);
    host.addEventListener('pointerout', event => { const item = event.target.closest('[data-fve-option-value]'); if (item && !item.contains(event.relatedTarget) && moved(event) && $$.active === item.id) $$.active = ''; }, options);
    window.addEventListener('pointermove', event => { pointerX = event.clientX; pointerY = event.clientY; }, options);
    host.addEventListener('beforetoggle', event => {
      if (event.target !== popup() || hidingEmpty) return;
      $$.open = event.newState === 'open';
      if (!$$.open) {
        highlightFirst = false; $$.active = ''; $$.typeahead = '';
        if (!settings.multiple && !suggesting) $$.query = '';
      }
      if (!suggesting) host.dispatchEvent(new CustomEvent($$.open ? 'fve-select-open' : 'fve-select-close', { bubbles: true, detail: { query: $$.query } }));
    }, { ...options, capture: true });
    window.addEventListener('resize', positionSoon, options);
    window.addEventListener('scroll', event => { if (!(event.target instanceof Node && popup()?.contains(event.target))) positionSoon(); }, { ...options, capture: true });
    const reconcile = () => {
      if (!host.isConnected) return;
      const next = readSettings();
      if (JSON.stringify(next.initial) !== JSON.stringify(settings.initial)) {
        baseline = next.initial; $$.selected = next.initial;
      }
      if (next.query !== settings.query) $$.query = next.query;
      settings = next;
      if (settings.unavailable) $$.open = false;
      if ($$.active && !listbox()?.contains(document.getElementById($$.active))) $$.active = '';
      synchronize();
      if ($$.open) positionSoon();
    };
    const observer = new MutationObserver(reconcile);
    if (suggesting) observer.observe(trigger(), { attributes: true, attributeFilter: ['readonly', 'disabled'] });
    observer.observe(host, { subtree: true, childList: true, attributes: true, attributeFilter: ['settings', 'data-filter', 'aria-label', 'aria-labelledby', 'data-fve-select-query', 'data-fve-select-loading', 'data-fve-option-disabled'] });
    host.addEventListener('datastar-scope-children', reconcile, options);
    const resetTarget = suggesting ? host.ownerDocument : host.closest('form');
    resetTarget?.addEventListener('reset', event => {
      if (suggesting && event.target !== trigger()?.form) return;
      queueMicrotask(() => {
        if (event.defaultPrevented || !host.isConnected) return;
        highlightFirst = false;
        if (suggesting) committed = trigger().value;
        $$.selected = baseline; $$.query = settings.query; $$.active = ''; $$.open = false; synchronize();
      });
    }, { ...options, capture: true });
    effect(synchronize);
    cleanup(() => { events.abort(); observer.disconnect(); cancelAnimationFrame(frame); });
}

rocket('fve-select', { mode: 'light', setup });
rocket('fve-input-suggestions', { mode: 'light', setup });
