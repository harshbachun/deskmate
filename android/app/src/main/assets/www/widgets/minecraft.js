import { API, api, h } from '../main.js';
import { W } from '../registry.js';

// ---------------------------------------------------------------- Minecraft
// The Live Map mod's viewer (a Fabric mod that serves the world map while Minecraft runs), relayed by the agent as
// /agent/api/minecraft/. It runs in a sandboxed frame: an opaque origin, so it gets no bridge key and no panel
// storage, and the Android shell lets it read only that path. The frame is loaded only while its page is on screen,
// so a page you are not looking at does not poll the PC twice a second.
const MC_PROBE_MS = 4000;

W.minecraft = {
  needs: [],
  create(box, { o }) {
    box.classList.add('mc-map');
    const frame = h('iframe', 'mc-frame');
    frame.setAttribute('sandbox', 'allow-scripts');
    frame.setAttribute('referrerpolicy', 'no-referrer');
    frame.title = 'Minecraft map';
    const wait = h('div', 'mc-wait');
    const title = h('div', 'mc-wait-title', 'Minecraft Map');
    const text = h('div', 'mc-wait-text', 'Waiting for Minecraft…');
    wait.append(h('div', 'mc-wait-icon', '⛏️'), title, text);
    box.append(frame, wait);

    let visible = false, loaded = false, timer = 0, probing = false;
    const params = () => {
      const q = new URLSearchParams({ via: 'DeskMate' });
      if (o.rotate) q.set('rotate', '1');
      if (o.rail === false) q.set('rail', '0');
      return q.toString();
    };
    const show = (on) => { wait.hidden = on; frame.hidden = !on; };
    const probe = async () => {
      if (!visible || loaded || probing) return;
      probing = true;
      try {
        const s = await api('/minecraft/api/state', 'GET', 3000);
        if (!visible) return;
        if (s && typeof s === 'object') {
          loaded = true;
          frame.src = API + '/minecraft/?' + params(); // API is read here, not at load: main.js is still loading then
          show(true);
          return;
        }
      } catch (e) {
        // 503: nothing listens on the port; 504: Windows takes ~2 s to refuse a closed local port, past the relay's
        // connect timeout. Both mean the game (or the mod) is not running.
        text.textContent = e.status >= 502 && e.status <= 504
          ? 'Start Minecraft with the Live Map mod to see your world here.'
          : 'Waiting for the PC…';
      } finally { probing = false; }
    };
    const start = () => { probe(); clearInterval(timer); timer = setInterval(probe, MC_PROBE_MS); };
    const stop = () => {
      clearInterval(timer);
      if (loaded) { frame.removeAttribute('src'); loaded = false; }
      show(false);
    };
    show(false);
    const io = new IntersectionObserver((entries) => {
      const now = entries.some((e) => e.isIntersecting && e.intersectionRatio > 0.5);
      if (now === visible) return;
      visible = now;
      if (visible) start(); else stop();
    }, { threshold: [0, 0.5, 1] });
    io.observe(box);
    return {
      destroy() { io.disconnect(); clearInterval(timer); frame.removeAttribute('src'); },
    };
  },
};
