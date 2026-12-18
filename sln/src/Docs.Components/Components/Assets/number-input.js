import { rocket } from './datastar-rocket.1.0.5.js';

rocket('fve-number-input', {
  mode: 'light',
  setup: ({ host, cleanup }) => {
    const update = () => {
      const field = host.querySelector('input');
      const [decrease, increase] = host.querySelectorAll('button');
      if (!field || !increase) return;
      const locked = field.matches(':disabled') || field.readOnly || field.step === 'any';
      decrease.toggleAttribute('disabled', locked || (field.min !== '' && field.valueAsNumber <= Number(field.min)));
      increase.toggleAttribute('disabled', locked || (field.max !== '' && field.valueAsNumber >= Number(field.max)));
    };
    const events = new AbortController();
    const options = { signal: events.signal };
    host.addEventListener('click', event => {
      const button = event.target.closest('button');
      if (!button || button.disabled) return;
      const field = host.querySelector('input');
      const before = field.value;
      if (button === host.querySelector('button')) field.stepDown(); else field.stepUp();
      if (field.value !== before) {
        field.dispatchEvent(new Event('input', { bubbles: true }));
        field.dispatchEvent(new Event('change', { bubbles: true }));
      }
    }, options);
    host.addEventListener('input', update, options);
    host.closest('form')?.addEventListener('reset', () => requestAnimationFrame(update), options);
    const observer = new MutationObserver(update);
    observer.observe(host, { childList: true, subtree: true, attributes: true, attributeFilter: ['min', 'max', 'step', 'value', 'readonly', 'disabled'] });
    cleanup(() => { events.abort(); observer.disconnect(); });
    update();
  },
});
