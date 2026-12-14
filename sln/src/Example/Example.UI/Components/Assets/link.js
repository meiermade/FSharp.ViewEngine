import './datastar-rocket.1.0.5.js';

// Keep the status outside the morphed shell. An aborted request may finish after its successor starts.
let pending = 0;
document.addEventListener('datastar-fetch', ({ detail: { type, el } }) => {
  if (!el.matches('[data-fve-link-navigation], [data-fve-page-navigation]')) return;
  if (type === 'started') pending++;
  else if (type === 'finished') pending = Math.max(0, pending - 1);
  else return;
  document.documentElement.toggleAttribute('data-fve-navigating', pending > 0);
});
