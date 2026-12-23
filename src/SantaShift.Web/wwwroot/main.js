// Starts the game in the page: fetch, wait for a click (browsers only allow sound after one), then a frame whenever the screen wants one.
import { dotnet } from './_framework/dotnet.js';

const $ = id => document.getElementById(id);
const say = (text, part) => { $('status').textContent = text; if (part != null) $('fill').style.width = `${Math.round(part * 100)}%`; };
function fail(text) {
  $('cover').hidden = false; $('bar').hidden = true; $('play').hidden = true;
  $('status').textContent = 'Sorry, the game stopped. Reload the page to try again; your progress is saved.';
  $('error').textContent = text; $('error').hidden = false;
  console.error(text);
}

async function download(url, progress) {
  const answer = await fetch(url);
  if (!answer.ok) throw new Error(`${url}: ${answer.status}`);
  const total = +answer.headers.get('Content-Length') || 60e6, parts = [];
  let got = 0;
  for (const reader = answer.body.getReader(); ;) {
    const { done, value } = await reader.read();
    if (done) break;
    parts.push(value); got += value.length; progress(Math.min(1, got / total));
  }
  const all = new Uint8Array(got);
  let at = 0;
  for (const part of parts) { all.set(part, at); at += part.length; }
  return all;
}

// WebGL 2 has these built in and so stops listing them as extras, but the graphics library looks for them by name.
const listed = WebGL2RenderingContext.prototype.getSupportedExtensions;
WebGL2RenderingContext.prototype.getSupportedExtensions = function () {
  return [...(listed.call(this) ?? []), 'OES_vertex_array_object', 'OES_texture_npot', 'OES_element_index_uint', 'ANGLE_instanced_arrays', 'WEBGL_depth_texture'];
};

// The game looks at the keys and buttons once per picture, so on a slow computer a quick tap could come and go unseen. A release that comes
// before the press has been in a picture waits for the next one.
let pictures = 1;
const pressed = new Map();
for (const [down, up, Kind, name] of [['keydown', 'keyup', KeyboardEvent, e => e.code], ['mousedown', 'mouseup', MouseEvent, e => 'button' + e.button]]) {
  window.addEventListener(down, e => { if (!e.repeat) pressed.set(name(e), pictures); }, true);
  window.addEventListener(up, e => {
    if (!e.isTrusted || pressed.get(name(e)) !== pictures) return;
    e.stopImmediatePropagation(); e.preventDefault();
    const again = new Kind(up, { bubbles: true, cancelable: true, key: e.key, code: e.code, keyCode: e.keyCode, which: e.which, location: e.location, button: e.button, buttons: e.buttons, clientX: e.clientX, clientY: e.clientY, screenX: e.screenX, screenY: e.screenY });
    const target = e.target, seen = pictures;
    const wait = () => pictures > seen ? target.dispatchEvent(again) : requestAnimationFrame(wait);
    requestAnimationFrame(wait);
  }, true);
}

try {
  if (!document.createElement('canvas').getContext('webgl2')) throw new Error('This browser has no WebGL 2, which the game needs. Try an up-to-date Chrome, Edge or Firefox, or the download.');
  const [content, runtime] = await Promise.all([
    download('content.zip', part => say('Fetching the workshop…', part * 0.95)),
    dotnet.withModuleConfig({ canvas: $('canvas') }).create(),
  ]);
  runtime.Module.canvas = $('canvas');
  runtime.setModuleImports('store', {
    load: name => { try { return localStorage.getItem('santashift.' + name); } catch { return null; } },
    save: (name, text) => { try { localStorage.setItem('santashift.' + name, text); return true; } catch { return false; } },
  });
  const canvas = $('canvas');
  let running = false, wanted = false, held = false; // does the game want the mouse to itself, and does it have it
  let moved = [0, 0], at = 0.5, last = 0, hinting = 0, refused = false;
  const lock = async () => {
    try { await canvas.requestPointerLock(); }
    catch (e) { console.warn('The browser kept the mouse:', e?.message); } // too soon after Escape, or never allowed on this page: looking still works
    setTimeout(() => { refused = !document.pointerLockElement; $('hint').hidden = true; }, 300);
  };
  // Looking round without the mouse to itself: at the edge of the window, where the pointer can go no further, the view keeps turning.
  const edge = () => {
    const now = performance.now(), dt = Math.min(0.1, (now - last) / 1000); last = now;
    return document.pointerLockElement ? 0 : at < 0.06 ? -650 * dt : at > 0.94 ? 650 * dt : 0;
  };
  window.addEventListener('mousemove', e => { at = e.clientX / innerWidth; if (wanted) { moved[0] += e.movementX; moved[1] += e.movementY; } }, true);
  document.addEventListener('mouseleave', () => { at = 0.5; }); // out of the window: stop turning
  runtime.setModuleImports('page', {
    // The graphics library asks for the mouse and lets it go; a click asks again if that was refused.
    wantMouse: on => {
      wanted = on; moved = [0, 0]; clearTimeout(hinting); $('hint').hidden = true; canvas.style.cursor = on ? 'none' : '';
      if (!on) held = false;
      else if (!refused) hinting = setTimeout(() => { $('hint').hidden = !wanted || !!document.pointerLockElement; }, 900);
    },
    movedX: () => { const x = moved[0] + edge(); moved[0] = 0; return x; },
    movedY: () => { const y = moved[1]; moved[1] = 0; return y; },
    fullscreen: on => { if (on && !running) game.LeftFullscreen(); // saved from last time, but a page shouldn't jump to fullscreen by itself
      else if (on) document.documentElement.requestFullscreen?.().catch(() => { }); else if (document.fullscreenElement) document.exitFullscreen(); },
  });
  const game = (await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName)).SantaShift.Web.WebProgram;
  canvas.addEventListener('mousedown', () => { canvas.focus(); if (wanted && !document.pointerLockElement) lock(); });
  document.addEventListener('pointerlockchange', () => { if (document.pointerLockElement) { held = wanted; refused = false; $('hint').hidden = true; } else if (held && wanted) setTimeout(() => { if (held && wanted && !document.pointerLockElement) { held = false; game.MouseTaken(); } }, 120); });
  document.addEventListener('fullscreenchange', () => { if (!document.fullscreenElement) game.LeftFullscreen(); });
  const args = [...new URLSearchParams(location.search)].flatMap(([k, v]) => k.startsWith('--') ? (v ? [k, v] : [k]) : []);

  say('Ready when you are.', 1);
  $('bar').hidden = true; $('play').hidden = false; $('play').focus();
  if (!window.testing) await new Promise(go => $('play').addEventListener('click', go, { once: true }));
  $('play').hidden = true; say('Lighting the fire…');
  await new Promise(go => setTimeout(go, 50)); // let that show: the next step takes a moment

  const trouble = game.Load(content, args);
  if (trouble) throw new Error(trouble);
  $('cover').hidden = true; $('canvas').focus();
  const turn = () => {
    const end = game.Frame();
    running = true; pictures++;
    if (end) { if (end !== 'done') fail(end); return; }
    window.afterFrame?.();
    requestAnimationFrame(turn);
  };
  requestAnimationFrame(turn);
  const save = () => { try { game.SaveNow(); } catch { } };
  window.addEventListener('pagehide', save); document.addEventListener('visibilitychange', () => { if (document.hidden) save(); });
} catch (e) { fail(String(e?.stack ?? e)); }
