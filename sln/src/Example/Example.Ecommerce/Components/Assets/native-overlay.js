// Dialog and Drawer share native modality, opener/focus and contained-background lifecycle.
export function enhanceOverlay({ host, cleanup }) {
  const events = new AbortController();
  const options = { signal: events.signal };
  const dialog = () => host.querySelector('dialog');
  const background = () => host.querySelector('[data-fve-overlay-background]')?.dataset.fveOverlayBackground;
  let opener, backdropPressed = false;
  const synchronize = () => {
    const id = background();
    if (!id) return;
    const target = host.ownerDocument.getElementById(id);
    if (target) target.inert = [...host.ownerDocument.querySelectorAll('[data-fve-overlay-background]')].some(layer => layer.dataset.fveOverlayBackground === id && layer.querySelector('dialog[open]'));
  };
  const restore = (closed) => {
    const document = host.ownerDocument;
    const target = opener?.isConnected ? opener : document.getElementById(closed.id + '-trigger');
    opener = undefined;
    // Navigation owns destination focus even if the browser delivers close after the morph.
    if (closed.returnValue === 'fve-navigation') { closed.returnValue = ''; return; }
    target?.focus();
  };
  const cancel = () => {
    const current = dialog();
    if (current?.open && current.dispatchEvent(new Event('cancel', { cancelable: true }))) current.close();
  };
  host.ownerDocument.addEventListener('click', event => {
    const control = event.target.closest('[data-fve-overlay-target]');
    const current = dialog();
    if (!current || control?.dataset.fveOverlayTarget !== current.id || event.defaultPrevented || control.disabled || control.getAttribute('aria-disabled') === 'true') return;
    if (control.dataset.fveOverlayAction === 'close') { current.close(); return; }
    if (current.open) return;
    opener = control;
    current.hasAttribute('data-fve-contained') ? current.show() : current.showModal();
    const focus = control.dataset.fveOverlayFocus || current.dataset.fveInitialFocus;
    if (focus) queueMicrotask(() => { if (current.isConnected && current.open) current.ownerDocument.getElementById(focus)?.focus(); });
    synchronize();
  }, options);
  // Native modal tabbing can visit the document body between the last and first control.
  host.addEventListener('keydown', event => {
    const current = dialog();
    if (event.key !== 'Tab' || event.defaultPrevented || !current?.open || event.target.closest('fve-dialog,fve-drawer') !== host) return;
    const controls = [...current.querySelectorAll('a[href],button,input,select,textarea,summary,[tabindex],[contenteditable="true"]')]
      .filter(control => control.tabIndex >= 0 && !control.matches(':disabled') && !control.closest('[inert]') && control.getClientRects().length);
    const first = controls[0], last = controls.at(-1);
    if (event.shiftKey && current.ownerDocument.activeElement === first) { event.preventDefault(); last?.focus(); }
    else if (!event.shiftKey && current.ownerDocument.activeElement === last) { event.preventDefault(); first?.focus(); }
  }, options);
  host.addEventListener('close', event => {
    if (event.target !== dialog()) return;
    backdropPressed = false;
    synchronize(); restore(event.target);
  }, { ...options, capture: true });
  const onBackdrop = event => {
    const current = dialog();
    if (!current?.open || !host.hasAttribute('dismiss-on-backdrop') || event.target.closest('fve-dialog,fve-drawer') !== host) return false;
    const { clientX: x, clientY: y } = event;
    if (current.hasAttribute('data-fve-contained')) {
      const hit = current.ownerDocument.elementFromPoint(x, y);
      return hit?.closest('[data-fve-overlay-backdrop]')?.closest('fve-dialog,fve-drawer') === host;
    }
    // The native backdrop targets the dialog, as can a click after dragging out of its contents.
    const box = current.getBoundingClientRect();
    return event.target === current && (x < box.left || x >= box.right || y < box.top || y >= box.bottom);
  };
  host.addEventListener('pointerdown', event => {
    backdropPressed = event.isPrimary && event.button === 0 && onBackdrop(event);
  }, options);
  host.addEventListener('pointercancel', () => { backdropPressed = false; }, options);
  host.addEventListener('click', event => {
    const dismiss = backdropPressed && event.detail > 0 && !event.defaultPrevented && onBackdrop(event);
    backdropPressed = false;
    if (dismiss) cancel();
  }, options);
  window.addEventListener('keydown', event => {
    const current = dialog();
    if (event.key === 'Escape' && !event.defaultPrevented && current?.open && current.hasAttribute('data-fve-contained') && !host.ownerDocument.querySelector(':popover-open, dialog:modal')) { event.preventDefault(); cancel(); }
  }, options);
  const observer = new MutationObserver(synchronize);
  observer.observe(host, { childList: true, subtree: true, attributes: true, attributeFilter: ['open'] });
  host.addEventListener('datastar-scope-children', () => queueMicrotask(synchronize), options);
  synchronize();
  cleanup(() => { events.abort(); observer.disconnect(); synchronize(); });
}
