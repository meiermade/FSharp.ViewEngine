if (!customElements.get('fve-number-input')) customElements.define('fve-number-input', class extends HTMLElement {
  connectedCallback() {
    const field = this.querySelector('input');
    const buttons = this.querySelectorAll('fve-button');
    const update = () => {
      const locked = field.matches(':disabled') || field.readOnly || field.step === 'any';
      buttons[0].toggleAttribute('disabled', locked || (field.min !== '' && field.valueAsNumber <= Number(field.min)));
      buttons[1].toggleAttribute('disabled', locked || (field.max !== '' && field.valueAsNumber >= Number(field.max)));
    };
    buttons.forEach((button, index) => {
      button.onclick = () => {
        const before = field.value;
        if (index) field.stepUp(); else field.stepDown();
        if (field.value !== before) {
          field.dispatchEvent(new Event('input', { bubbles: true }));
          field.dispatchEvent(new Event('change', { bubbles: true }));
        }
      };
    });
    this.oninput = update;
    this.controller = new AbortController();
    field.form?.addEventListener('reset', () => requestAnimationFrame(update), { signal: this.controller.signal });
    this.observer = new MutationObserver(update);
    this.observer.observe(field, { attributes: true });
    update();
  }
  disconnectedCallback() {
    this.controller.abort();
    this.observer.disconnect();
  }
});
