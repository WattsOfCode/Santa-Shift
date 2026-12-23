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
  const lock = async () => { try { await canvas.requestPointerLock(); } catch { /* too soon after Escape: the next click will do it */ } };
  runtime.setModuleImports('page', {
    wantMouse: on => { wanted = on; if (!on) held = false; }, // the graphics library asks for it and lets it go; a click asks again if that was refused
    fullscreen: on => { if (on && !running) game.LeftFullscreen(); // saved from last time, but a page shouldn't jump to fullscreen by itself
      else if (on) document.documentElement.requestFullscreen?.().catch(() => { }); else if (document.fullscreenElement) document.exitFullscreen(); },
  });
  const game = (await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName)).SantaShift.Web.WebProgram;
  canvas.addEventListener('mousedown', () => { canvas.focus(); if (wanted && !document.pointerLockElement) lock(); });
  document.addEventListener('pointerlockchange', () => { if (document.pointerLockElement) held = wanted; else if (held && wanted) { held = false; game.MouseTaken(); } });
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
    running = true;
    if (end) { if (end !== 'done') fail(end); return; }
    window.afterFrame?.();
    requestAnimationFrame(turn);
  };
  requestAnimationFrame(turn);
} catch (e) { fail(String(e?.stack ?? e)); }
