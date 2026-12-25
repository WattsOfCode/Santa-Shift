// Starts the game in the page: fetch, wait for a click (browsers only allow sound after one), then a frame whenever the screen wants one.
import { dotnet } from './_framework/dotnet.js';
import { thrift } from './thrift.js';

const $ = id => document.getElementById(id), stage = $('stage'), canvas = $('canvas'), glass = $('glass');
const phone = matchMedia('(pointer: coarse)').matches && navigator.maxTouchPoints > 0; // or a tablet: made to be used with a finger
const apple = phone && /iPhone|iPad|Macintosh/.test(navigator.userAgent); // an iPad says it is a Mac
const say = (text, part) => { $('status').textContent = text; if (part != null) $('fill').style.width = `${Math.round(part * 100)}%`; };
function fail(text, why = 'Sorry, the game stopped. Your progress is saved.') {
  $('cover').hidden = false; $('bar').hidden = true; $('play').hidden = true;
  $('status').textContent = why;
  $('error').textContent = text; $('error').hidden = !text;
  $('again').hidden = false; $('again').onclick = () => location.reload(); // on itch.io a phone shows no button of its own for that
  console.error(text || why);
}
class Unfit extends Error { } // this browser can't run the game: say why, without the details of a crash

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
if (phone) thrift(WebGL2RenderingContext.prototype);

// The picture on the glass. The page decides how big the canvas is and tells the game, which makes its picture that size. On a phone held upright
// the picture lies on its side, so it is right the moment the phone is turned, even when the phone's own rotation is locked.
let game = null, running = false, turned = false, across = 0, point = 1, told = '';
const fit = () => {
  const box = glass.getBoundingClientRect(), style = getComputedStyle(glass);
  const [top, right, bottom, left] = ['Top', 'Right', 'Bottom', 'Left'].map(side => parseFloat(style['padding' + side]) || 0);
  turned = phone && box.height > box.width; across = box.width;
  const w = turned ? box.height : box.width, h = turned ? box.width : box.height;
  stage.style.width = w + 'px'; stage.style.height = h + 'px';
  stage.style.transform = turned ? `translateX(${across}px) rotate(90deg)` : '';
  point = phone ? Math.min(devicePixelRatio || 1, 2) : 1; // sharp words on a phone; three pixels to a point would cost more than it shows
  const edges = (turned ? [top, right, bottom, left] : [left, top, right, bottom]).map(edge => edge * point);
  const now = [Math.round(w * point), Math.round(h * point), point, ...edges];
  if (game && w && h && now.join() !== told) { told = now.join(); game.Fit(...now); }
};
new ResizeObserver(fit).observe(glass); window.addEventListener('resize', fit); fit();
// Emscripten would make the canvas the screen's size in points, not pixels, whenever the page fills the screen. It asks these whether it does.
for (const name of ['fullscreen', 'fullScreen', 'webkitIsFullScreen', 'mozFullScreen']) Object.defineProperty(document, name, { value: false });

// Fingers go straight to the game, which knows what each is for. The graphics library would misread them (see gamepad.js), and the browser would
// scroll, zoom or select with them.
const place = t => turned ? [t.clientY * point, (across - t.clientX) * point] : [t.clientX * point, t.clientY * point];
for (const [name, move] of [['touchstart', 0], ['touchmove', 1], ['touchend', 2], ['touchcancel', 2]])
  window.addEventListener(name, e => {
    if (name === 'touchend') { wakeSound(); if (owed) fill(false); }
    if (!running || !$('cover').hidden) return; // the page's own buttons
    if (e.cancelable) e.preventDefault();
    e.stopImmediatePropagation();
    if (move === 0 && document.activeElement !== canvas) canvas.focus({ preventScroll: true });
    for (const t of e.changedTouches) game.Finger(move, t.identifier, ...place(t));
  }, { capture: true, passive: false });
// Phones hold a page's sound back until a finger has been lifted, and again after a call or a look at another app.
const wakeSound = () => { for (const d of window.miniaudio?.devices ?? []) if (d?.webaudio && d.webaudio.state !== 'running') d.webaudio.resume().catch(() => { }); };
// The screen stays on: someone playing with a controller never touches it.
const stayAwake = () => { if (phone) navigator.wakeLock?.request('screen').catch(() => { }); };

// Filling the screen. The browser's own bars take a good part of a phone's, so there Play does it too, and keeps the picture sideways: not on an
// iPhone, which won't, nor an iPad, which leaves again at the first swipe down. Turned off in the game's settings, it stays off.
const root = document.documentElement, canFill = !!root.requestFullscreen && document.fullscreenEnabled !== false;
const playFills = phone && canFill && !apple;
let owed = false; // asked for as a finger landed, but browsers wait for it to lift
const fill = async again => {
  owed = false;
  try { await root.requestFullscreen({ navigationUI: 'hide' }); if (phone) await screen.orientation?.lock?.('landscape').catch(() => { }); }
  catch { if (again && phone) owed = true; else game?.FullscreenIs(!!document.fullscreenElement); }
};
document.addEventListener('fullscreenchange', () => game?.FullscreenIs(!!document.fullscreenElement));

// What a page inside another page saves (on itch.io the game is one) Safari keeps only until it is closed. In a tab of its own it stays.
if (apple && window.top !== window) { $('own').href = location.href; $('keep').hidden = false; }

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
  if (!document.createElement('canvas').getContext('webgl2')) throw new Unfit(`This browser has no WebGL 2, which the game needs. Try an up-to-date Chrome, Edge or Firefox${phone ? '' : ', or the download'}.`);
  // .NET needs two later parts of WebAssembly, sums done four at a time and exceptions: these are the smallest programs that use them.
  const sums = [0, 97, 115, 109, 1, 0, 0, 0, 1, 5, 1, 96, 0, 1, 123, 3, 2, 1, 0, 10, 10, 1, 8, 0, 65, 0, 253, 15, 253, 98, 11];
  const exceptions = [0, 97, 115, 109, 1, 0, 0, 0, 1, 4, 1, 96, 0, 0, 3, 2, 1, 0, 10, 8, 1, 6, 0, 6, 64, 25, 11, 11];
  if (![sums, exceptions].every(bytes => WebAssembly.validate(new Uint8Array(bytes))))
    throw new Unfit('This browser is too old for the game. An iPhone or iPad needs iOS 16.4 or newer; anything else an up-to-date Chrome, Edge or Firefox.');
  const fetching = phone ? 'Fetching the workshop (26 MB the first time)…' : 'Fetching the workshop…';
  let [content, runtime] = await Promise.all([
    download('content.zip', part => say(fetching, part * 0.95)),
    dotnet.withModuleConfig({ canvas }).create(),
  ]);
  runtime.Module.canvas = canvas;
  runtime.setModuleImports('store', {
    load: name => { try { return localStorage.getItem('santashift.' + name); } catch { return null; } },
    save: (name, text) => { try { localStorage.setItem('santashift.' + name, text); return true; } catch { return false; } },
  });
  let wanted = false, held = false; // does the game want the mouse to itself, and does it have it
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
    fullscreen: on => {
      if (on && !running) { game.FullscreenIs(!!document.fullscreenElement); return; } // saved from last time, but a page shouldn't jump to fullscreen by itself
      try { localStorage.setItem('santashift.fill', on ? 'yes' : 'no'); } catch { }
      if (on) fill(true); else if (document.fullscreenElement) document.exitFullscreen();
    },
  });
  game = (await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName)).SantaShift.Web.WebProgram;
  canvas.addEventListener('mousedown', () => { canvas.focus(); if (wanted && !document.pointerLockElement) lock(); });
  document.addEventListener('pointerlockchange', () => { if (document.pointerLockElement) { held = wanted; refused = false; $('hint').hidden = true; } else if (held && wanted) setTimeout(() => { if (held && wanted && !document.pointerLockElement) { held = false; game.MouseTaken(); } }, 120); });
  const args = [...new URLSearchParams(location.search)].flatMap(([k, v]) => k.startsWith('--') ? (v ? [k, v] : [k]) : []);

  say('Ready when you are.', 1);
  $('bar').hidden = true; $('play').hidden = false; $('play').focus();
  const padInfo = text => { $('padinfo').textContent = text; $('padinfo').hidden = false; };
  if (padsBlocked) padInfo('This page isn\'t allowed to read controllers here, so please play with the keyboard and mouse, or try the download.');
  // A controller can't press Play: browsers only allow sound after a click or a key. Say that it was seen, so nobody waits for it.
  const seen = () => { if (pads().some(p => p.buttons.some(b => b.pressed))) padInfo(phone ? 'Controller ready. Tap Play to start: the browser only allows sound after a tap.' : 'Controller ready. Click Play (or press Enter) to start: the browser only allows sound after a click or a key.'); else if (!$('play').hidden) requestAnimationFrame(seen); };
  if (!padsBlocked) requestAnimationFrame(seen);
  if (!window.testing) await new Promise(go => $('play').addEventListener('click', go, { once: true }));
  if (playFills && (() => { try { return localStorage.getItem('santashift.fill') !== 'no'; } catch { return true; } })()) fill(false);
  $('play').hidden = true; $('padinfo').hidden = true; $('bar').hidden = false;
  fit();
  game.Load(content, args, phone, canFill); content = null; // it is the game's now
  for (let step = '0'; step !== 'done'; step = game.LoadMore()) {
    if (!(step >= 0)) throw new Error(step); // not how far it has got, so what went wrong
    say('Lighting the fire…', +step);
    await new Promise(go => setTimeout(go, 20)); // let that show: each step takes a moment
  }
  $('cover').hidden = true; canvas.focus();
  for (const pad of pads()) try { window.dispatchEvent(new GamepadEvent('gamepadconnected', { gamepad: pad })); } catch (e) { console.warn('Could not pass on a controller:', e?.message); }
  let lost = false;
  canvas.addEventListener('webglcontextlost', e => { e.preventDefault(); lost = true; fail('', 'The picture was lost: that happens when a phone runs short of memory. Your progress is saved.'); });
  stayAwake();
  const turn = () => {
    if (lost) return;
    const end = game.Frame();
    running = true; pictures++;
    if (end) { if (end !== 'done') fail(end); return; }
    window.afterFrame?.();
    requestAnimationFrame(turn);
  };
  requestAnimationFrame(turn);
  const save = () => { try { game.SaveNow(); } catch { } };
  window.addEventListener('pagehide', save);
  document.addEventListener('visibilitychange', () => { if (document.hidden) { save(); game.WentAway(); } else stayAwake(); });
} catch (e) { if (e instanceof Unfit) fail('', e.message); else fail(String(e?.stack ?? e)); }
