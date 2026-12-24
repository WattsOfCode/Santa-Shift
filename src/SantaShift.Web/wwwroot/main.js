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

// Controllers. A browser shows the page a controller only after one of its buttons is pressed, and says so once, with a "connected"
// signal. A press during the download or on the Play screen comes before the game is listening, so the game is told again once it runs.
const pads = () => { try { return [...(navigator.getGamepads?.() ?? [])].filter(p => p?.connected); } catch { return []; } };
const padsBlocked = (() => { try { navigator.getGamepads?.(); return document.featurePolicy?.allowsFeature?.('gamepad') === false; } catch { return true; } })();
let padNote = 0;
const noticePad = pad => {
  console.info(`Controller ${pad.index}: "${pad.id}", layout ${pad.mapping || 'unknown'}`);
  // Nintendo pads by product number (vendor 057e): 2009 is the Switch Pro Controller, 2069 the Switch 2 Pro Controller.
  const product = /(?<![0-9a-f])0?57e\W+(?:product:\s*)?([0-9a-f]{4})/i.exec(pad.id)?.[1]?.toLowerCase(), firefox = /firefox/i.test(navigator.userAgent);
  // The Switch 2 Pro Controller sends nothing until it is sent a greeting of its own, which browsers don't send (by Bluetooth it speaks
  // another language altogether), so no browser can read it yet.
  if (product === '2069') $('pad').textContent = 'Browsers can\'t read the Switch 2 Pro Controller properly yet. A Switch Pro Controller from the first Switch, or an Xbox or PlayStation controller, works in Chrome or Edge.';
  // Firefox reads a Switch Pro Controller fully only by cable on Windows (Mozilla bugs 1704419, 2082306): over Bluetooth its sticks and D-pad
  // send nothing there, and on a Mac nothing at all. Chrome and Edge read it either way.
  else if (product === '2009' && firefox) $('pad').textContent = 'Firefox reads a Switch Pro Controller fully only through a USB cable on Windows. Over Bluetooth its sticks and D-pad may not reach the game. Chrome or Edge read it either way.';
  // The game reads buttons by the browser's standard layout; without it the browser's own numbering is a guess, different for every pad.
  else if (pad.mapping !== 'standard') $('pad').textContent = `This browser doesn't know the layout of the controller "${pad.id}", so its buttons may be mixed up. Chrome and Edge recognise most Xbox, PlayStation and Switch Pro controllers.`;
  else return;
  $('pad').hidden = false; clearTimeout(padNote); padNote = setTimeout(() => { $('pad').hidden = true; }, 12000);
};
window.addEventListener('gamepadconnected', e => { if (e.isTrusted) noticePad(e.gamepad); });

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
  const padInfo = text => { $('padinfo').textContent = text; $('padinfo').hidden = false; };
  if (padsBlocked) padInfo('This page isn\'t allowed to read controllers here, so please play with the keyboard and mouse, or try the download.');
  // A controller can't press Play: browsers only allow sound after a click or a key. Say that it was seen, so nobody waits for it.
  const seen = () => { if (pads().some(p => p.buttons.some(b => b.pressed))) padInfo('Controller ready. Click Play (or press Enter) to start: the browser only allows sound after a click or a key.'); else if (!$('play').hidden) requestAnimationFrame(seen); };
  if (!padsBlocked) requestAnimationFrame(seen);
  if (!window.testing) await new Promise(go => $('play').addEventListener('click', go, { once: true }));
  $('play').hidden = true; say('Lighting the fire…');
  await new Promise(go => setTimeout(go, 50)); // let that show: the next step takes a moment

  const trouble = game.Load(content, args);
  if (trouble) throw new Error(trouble);
  $('cover').hidden = true; $('canvas').focus();
  for (const pad of pads()) try { window.dispatchEvent(new GamepadEvent('gamepadconnected', { gamepad: pad })); } catch (e) { console.warn('Could not pass on a controller:', e?.message); }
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
