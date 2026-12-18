// Native buttons lose focus when a request temporarily disables them. Observe only
// the focused button, and never steal focus after the user moves elsewhere.
let focused;
const release = () => {
  if (focused?.dataset.fveKeyboardPressed === 'true') focused.dataset.fveKeyboardPressed = 'false';
};
const disabled = new MutationObserver(() => {
  if (!focused?.isConnected) return clear();
  if (focused.disabled) release();
  else if (document.activeElement === document.body && document.hasFocus()) focused.focus({ preventScroll: true });
});
function clear() {
  release();
  disabled.disconnect();
  focused = null;
}
const selector = 'button[data-fve-button-control]';
document.addEventListener('focusin', ({ target }) => {
  clear();
  if (target.matches(selector)) {
    focused = target;
    disabled.observe(target, { attributes: true, attributeFilter: ['disabled'] });
  }
}, true);
document.addEventListener('focusout', ({ target }) => {
  if (focused === target && !target.disabled) clear();
}, true);
document.addEventListener('pointerdown', ({ target }) => {
  const button = target.closest(selector);
  if (button !== focused) clear();
  if (button) delete button.dataset.fveKeyboardPressed;
}, true);
document.addEventListener('keydown', event => {
  if (event.target !== focused) return;
  if (event.key !== ' ' && event.key !== 'Enter') return release();
  if (!event.altKey && !event.ctrlKey && !event.metaKey && !focused.matches(':disabled,[aria-disabled=true],[aria-busy=true],[aria-haspopup]'))
    focused.dataset.fveKeyboardPressed = 'true';
}, true);
document.addEventListener('keyup', release, true);
window.addEventListener('blur', clear);
document.addEventListener('click', event => {
  if (event.target.closest('button[data-fve-button-control][aria-disabled=true]')) {
    event.preventDefault(); event.stopImmediatePropagation();
  }
}, true);
