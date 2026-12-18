import { rocket } from './datastar-rocket.1.0.5.js';

rocket('fve-carousel', {
  mode: 'light',
  setup: ({ host, cleanup }) => {
    const sync = () => {
      const [track, controls] = host.children;
      if (!controls || !track.clientWidth) return;
      const index = Math.round(Math.abs(track.scrollLeft) / track.clientWidth);
      [...controls.children[1].children].forEach((dot, i) => {
        if (i === index) dot.setAttribute('aria-current', 'true');
        else dot.removeAttribute('aria-current');
      });
    };
    const navigate = event => {
      const [track, controls] = host.children;
      if (!controls?.contains(event.target)) return;
      const [previous, dots, next] = controls.children;
      const direction = getComputedStyle(track).direction === 'rtl' ? -1 : 1;
      const count = track.childElementCount;
      let target = Math.round(Math.abs(track.scrollLeft) / track.clientWidth);
      if (event.type === 'keydown') {
        if (event.key !== 'ArrowLeft' && event.key !== 'ArrowRight') return;
        event.preventDefault();
        target += (event.key === 'ArrowRight' ? 1 : -1) * direction;
      } else {
        const button = event.target.closest('button');
        if (!button) return;
        if (button === previous) target--;
        else if (button === next) target++;
        else target = [...dots.children].indexOf(button);
      }
      track.scrollTo({ left: direction * track.clientWidth * ((target + count) % count) });
    };
    const events = new AbortController();
    const options = { signal: events.signal };
    host.addEventListener('click', navigate, options);
    host.addEventListener('keydown', navigate, options);
    host.addEventListener('scroll', event => { if (event.target === host.firstElementChild) sync(); }, { ...options, capture: true });
    const observer = new MutationObserver(sync);
    observer.observe(host, { childList: true, subtree: true });
    cleanup(() => { events.abort(); observer.disconnect(); });
    sync();
  },
});
