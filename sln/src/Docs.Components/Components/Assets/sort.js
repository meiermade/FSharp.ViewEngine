import {rocket} from './datastar-rocket.1.0.5.js';
import {collectionPanel} from './collection-panel.js';

rocket('fve-sort', {
  mode: 'light',
  setup: ({host, cleanup}) => {
    const {panel, options, count, visible, commit} = collectionPanel(host, cleanup);
    const rows = () => [...panel.querySelectorAll('[data-rule]')];
    const field = () => panel.querySelector('[data-rules]');
    const rules = () => field().value.split(',').filter(Boolean);
    // The submitted order can be ahead of the rendered rows until the next patch.
    const key = token => token.slice(0, token.lastIndexOf('-'));
    const indexOf = (values, row) => values.findIndex(token => key(token) === row.dataset.rule);
    let focus, dragging, over;
    const save = (values, selector) => {
      field().value = values.join(',');
      field().disabled = !values.length;
      focus = selector;
      count(values.length);
      commit({value: field().value, rules: values});
    };
    const move = (values, from, to) => {
      if (from < 0 || to < 0 || to >= values.length || to === from) return;
      values.splice(to, 0, ...values.splice(from, 1));
      save(values, [to, '[data-move]']);
    };
    panel.addEventListener('fve-select-change', event => {
      event.stopPropagation();
      const el = event.target, values = rules(), value = event.detail.value;
      if (el.matches('[data-add],[data-field]') && values.some(token => key(token) === value)) return;
      if (el.matches('[data-add]')) {
        values.push(value + '-asc');
        save(values, [values.length - 1, '[data-direction] button']);
      } else {
        const row = el.closest('[data-rule]');
        if (!row) return;
        const index = indexOf(values, row);
        if (index < 0) return;
        const changingField = el.matches('[data-field]');
        const previous = values[index];
        values[index] = changingField ? value + previous.slice(previous.lastIndexOf('-')) : row.dataset.rule + '-' + value;
        if (values[index] === previous) return;
        if (changingField) row.dataset.rule = value;
        save(values, [index, changingField ? '[data-field] button' : '[data-direction] button']);
      }
    }, options);
    panel.addEventListener('click', event => {
      if (event.target.closest('[data-clear]')) save([], [0, '[data-add]']);
      if (event.target.closest('[data-remove]')) {
        const values = rules(), index = indexOf(values, event.target.closest('[data-rule]'));
        if (index < 0) return;
        values.splice(index, 1);
        save(values, [Math.min(index, values.length - 1), '[data-remove]']);
      }
    }, options);
    panel.addEventListener('keydown', event => {
      if (!event.target.closest('[data-move]') || !['ArrowUp','ArrowDown'].includes(event.key)) return;
      event.preventDefault();
      const values = rules(), index = indexOf(values, event.target.closest('[data-rule]'));
      move(values, index, index + (event.key === 'ArrowUp' ? -1 : 1));
    }, options);
    const highlight = row => {
      over?.removeAttribute('data-over'); over = row; over?.setAttribute('data-over','');
    };
    const drop = () => {
      if (dragging && over) {
        const values = rules();
        move(values, indexOf(values, dragging), indexOf(values, over));
      }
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
