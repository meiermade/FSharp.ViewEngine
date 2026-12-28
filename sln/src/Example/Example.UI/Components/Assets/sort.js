import {rocket} from './datastar-rocket.1.0.5.js';
import {collectionPanel} from './collection-panel.js';

rocket('fve-sort', {
  mode: 'light',
  setup: ({host, cleanup}) => {
    const {panel, options, count, visible, commit} = collectionPanel(host, cleanup);
    const rows = () => [...panel.querySelectorAll('[data-rule]')];
    const field = () => panel.querySelector('[data-rules]');
    const rules = () => field().value.split(',').filter(Boolean);
    let focus, dragging, over;
    const save = (values, selector) => {
      if (new Set(values.map(token => token.slice(0, token.lastIndexOf('-')))).size !== values.length) return;
      field().value = values.join(',');
      field().disabled = !values.length;
      focus = selector;
      count(values.length);
      commit();
    };
    const move = (from, to) => {
      const values = rules();
      if (from < 0 || to < 0 || to >= values.length || to === from) return;
      values.splice(to, 0, ...values.splice(from, 1));
      save(values, [to, '[data-move]']);
    };
    panel.addEventListener('fve-select-change', event => {
      const el = event.target, values = rules(), value = event.detail.value;
      if (el.matches('[data-add]')) {
        values.push(value + '-asc');
        save(values, [values.length - 1, '[data-direction] button']);
      } else {
        const row = el.closest('[data-rule]'), index = rows().indexOf(row);
        if (index < 0) return;
        const changingField = el.matches('[data-field]');
        const previous = values[index];
        values[index] = changingField ? value + previous.slice(previous.lastIndexOf('-')) : row.dataset.rule + '-' + value;
        if (values[index] !== previous) save(values, [index, changingField ? '[data-field] button' : '[data-direction] button']);
      }
    }, options);
    panel.addEventListener('click', event => {
      if (event.target.closest('[data-clear]')) save([], [0, '[data-add]']);
      if (event.target.closest('[data-remove]')) {
        const values = rules(), index = rows().indexOf(event.target.closest('[data-rule]'));
        values.splice(index, 1);
        save(values, [Math.min(index, values.length - 1), '[data-remove]']);
      }
    }, options);
    panel.addEventListener('keydown', event => {
      if (!event.target.closest('[data-move]') || !['ArrowUp','ArrowDown'].includes(event.key)) return;
      event.preventDefault();
      const index = rows().indexOf(event.target.closest('[data-rule]'));
      move(index, index + (event.key === 'ArrowUp' ? -1 : 1));
    }, options);
    const highlight = row => {
      over?.removeAttribute('data-over'); over = row; over?.setAttribute('data-over','');
    };
    const drop = () => {
      if (dragging && over) move(rows().indexOf(dragging), rows().indexOf(over));
      dragging = null; highlight(null);
    };
    panel.addEventListener('dragstart', event => {
      if (!event.target.closest('[data-move]')) return;
      dragging = event.target.closest('[data-rule]');
      event.dataTransfer.setData('text/plain', dragging.dataset.rule);
    }, options);
    panel.addEventListener('dragover', event => {
      if (dragging) { event.preventDefault(); highlight(event.target.closest('[data-rule]')); }
    }, options);
    panel.addEventListener('drop', event => { if (dragging) { event.preventDefault(); drop(); } }, options);
    const cancel = () => { dragging = null; highlight(null); };
    panel.addEventListener('dragend', cancel, options);
    panel.addEventListener('pointerdown', event => {
      const handle = event.target.closest('[data-move]');
      if (!handle || event.pointerType === 'mouse') return;
      handle.setPointerCapture(event.pointerId);
      dragging = handle.closest('[data-rule]');
    }, options);
    panel.addEventListener('pointermove', event => {
      if (dragging && event.pointerType !== 'mouse') highlight(document.elementFromPoint(event.clientX,event.clientY)?.closest('[data-rule]'));
    }, options);
    panel.addEventListener('pointerup', event => { if (event.pointerType !== 'mouse') drop(); }, options);
    // Native dragstart cancels its mouse pointer before the first dragover.
    panel.addEventListener('pointercancel', event => { if (event.pointerType !== 'mouse') cancel(); }, options);
    const observer = new MutationObserver(() => {
      count(rules().length);
      if (focus && visible()) (rows()[focus[0]]?.querySelector(focus[1]) ?? panel.querySelector('[data-add] [data-fve-select-trigger-control]'))?.focus({preventScroll:true});
      focus = null;
    });
    observer.observe(panel, {subtree:true, attributes:true, attributeFilter:['data-sort-content']});
    cleanup(() => observer.disconnect());
  }
});
