const MIN_PRESS_MS = 150;

// Every press of an .action button is visible: the button goes down for at least 150 ms, so a
// short tap shows too, and three rings leave the place of the click (the middle for the keyboard).
// The shell calls this for pointerdown and click on the whole document.
export function showPress(event: PointerEvent | MouseEvent): void {
  const fromKeyboard = event.type === 'click';
  // A click with the mouse was already handled by its pointerdown.
  if (fromKeyboard && event.detail !== 0) return;
  const button = event.target instanceof Element ? event.target.closest('.action') : null;
  if (!button) return;

  const pressedAt = performance.now();
  button.classList.add('pressed');
  const release = () => {
    window.removeEventListener('pointerup', release);
    window.removeEventListener('pointercancel', release);
    const rest = Math.max(0, MIN_PRESS_MS - (performance.now() - pressedAt));
    setTimeout(() => button.classList.remove('pressed'), rest);
  };
  if (fromKeyboard) {
    release();
  } else {
    window.addEventListener('pointerup', release);
    window.addEventListener('pointercancel', release);
  }

  if (window.matchMedia('(prefers-reduced-motion: reduce)').matches) return;
  const box = button.getBoundingClientRect();
  const rings = document.createElement('span');
  rings.className = 'action-rings';
  rings.setAttribute('aria-hidden', 'true');
  for (let index = 0; index < 3; index++) {
    const ring = document.createElement('i');
    ring.style.left = `${fromKeyboard ? box.width / 2 : event.clientX - box.left}px`;
    ring.style.top = `${fromKeyboard ? box.height / 2 : event.clientY - box.top}px`;
    rings.append(ring);
  }
  button.append(rings);
  setTimeout(() => rings.remove(), 1000);
}
