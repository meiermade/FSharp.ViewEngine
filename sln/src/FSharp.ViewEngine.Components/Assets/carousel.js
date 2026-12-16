if (!customElements.get('fve-carousel')) customElements.define('fve-carousel', class extends HTMLElement {
  connectedCallback() {
    const [track, controls] = this.children;
    if (!controls) return;
    const [previous, dots, next] = controls.children;
    const slides = [...track.children];
    const rtl = getComputedStyle(track).direction === 'rtl';
    let index = 0;
    const show = target => {
      index = (target + slides.length) % slides.length;
      track.scrollTo({ left: (rtl ? -1 : 1) * track.clientWidth * index });
    };
    const sync = () => {
      if (!track.clientWidth) return;
      index = Math.round(Math.abs(track.scrollLeft) / track.clientWidth);
      [...dots.children].forEach((dot, i) => {
        if (i === index) dot.setAttribute('aria-current', 'true');
        else dot.removeAttribute('aria-current');
      });
    };
    previous.onclick = () => show(index - 1);
    next.onclick = () => show(index + 1);
    [...dots.children].forEach((dot, i) => { dot.onclick = () => show(i); });
    controls.onkeydown = event => {
      if (event.key !== 'ArrowLeft' && event.key !== 'ArrowRight') return;
      event.preventDefault();
      show(index + ((event.key === 'ArrowRight') !== rtl ? 1 : -1));
    };
    track.onscroll = sync;
    sync();
  }
});
