// Leaves out the graphics calls that change nothing. Raylib sets everything up afresh for each model it draws and clears it all away again
// after: some 5,800 calls for one picture of the village, of which two thirds put back what was there. Each is checked and passed on by the
// browser, and that takes a phone about as long as moving the elves.
//
// What is bound (the shader, the vertices, the pictures) is only noted down, and passed on when something is drawn or anything else that depends
// on it is called. A number a shader already has isn't sent again.
export function thrift(gl) {
  const real = {}, ARRAY = 34962, ELEMENTS = 34963, UNIT0 = 33984;
  const state = c => c.thrift ??= { shader: null, shaderNow: null, vertices: null, verticesNow: null, unit: UNIT0, unitNow: UNIT0, pictures: new Map(), array: null, stale: false };
  const useShader = (c, s) => { if (s.shader !== s.shaderNow) real.useProgram.call(c, s.shaderNow = s.shader); };
  const useVertices = (c, s) => { if (s.vertices !== s.verticesNow) real.bindVertexArray.call(c, s.verticesNow = s.vertices); };
  const useUnit = (c, s, unit) => { if (s.unitNow !== unit) real.activeTexture.call(c, s.unitNow = unit); };
  const usePictures = (c, s) => {
    if (!s.stale) return;
    s.stale = false;
    for (const slot of s.pictures.values()) if (slot.want !== slot.now) { useUnit(c, s, slot.unit); real.bindTexture.call(c, slot.target, slot.now = slot.want); }
  };
  const settle = c => { const s = state(c); useShader(c, s); useVertices(c, s); usePictures(c, s); useUnit(c, s, s.unit); };

  const mine = {
    useProgram(shader) { state(this).shader = shader; },
    bindVertexArray(vertices) { state(this).vertices = vertices; },
    activeTexture(unit) { state(this).unit = unit; },
    bindTexture(target, picture) {
      const s = state(this), key = (s.unit - UNIT0) * 65536 + target;
      let slot = s.pictures.get(key);
      if (!slot) s.pictures.set(key, slot = { unit: s.unit, target, want: null, now: null });
      if (slot.want !== picture) { slot.want = picture; s.stale = true; }
    },
    bindBuffer(target, buffer) {
      const s = state(this);
      if (target === ARRAY) { if (s.array === buffer) return; s.array = buffer; }
      else if (target === ELEMENTS) { if (!buffer && !s.vertices) return; useVertices(this, s); } // the list of corners belongs to the vertices
      real.bindBuffer.call(this, target, buffer);
    },
    drawElements(mode, count, type, offset) { settle(this); real.drawElements.call(this, mode, count, type, offset); },
    drawArrays(mode, first, count) { settle(this); real.drawArrays.call(this, mode, first, count); },
    // What is thrown away is no longer bound to anything.
    deleteTexture(picture) { for (const slot of state(this).pictures.values()) { if (slot.want === picture) slot.want = null; if (slot.now === picture) slot.now = null; } real.deleteTexture.call(this, picture); },
    deleteVertexArray(vertices) { const s = state(this); if (s.vertices === vertices) s.vertices = null; if (s.verticesNow === vertices) s.verticesNow = null; real.deleteVertexArray.call(this, vertices); },
    deleteBuffer(buffer) { const s = state(this); if (s.array === buffer) s.array = null; real.deleteBuffer.call(this, buffer); },
  };
  // Numbers for a shader: each place in one remembers what it was last sent.
  const known = (place, numbers, at, count) => {
    const last = place.last;
    if (last?.length !== count) { place.last = numbers.slice(at, at + count); return false; }
    let i = 0;
    while (i < count && last[i] === numbers[at + i]) i++;
    if (i === count) return true;
    for (; i < count; i++) last[i] = numbers[at + i];
    return false;
  };
  for (const name of ['uniform1iv', 'uniform4fv']) mine[name] = function (place, numbers, at = 0, count = numbers.length) {
    if (!place || known(place, numbers, at, count)) return;
    useShader(this, state(this)); real[name].call(this, place, numbers, at, count);
  };
  mine.uniformMatrix4fv = function (place, turned, numbers, at = 0, count = numbers.length) {
    if (!place || known(place, numbers, at, count)) return;
    useShader(this, state(this)); real.uniformMatrix4fv.call(this, place, turned, numbers, at, count);
  };

  for (const name in mine) { real[name] = gl[name]; gl[name] = mine[name]; }
  // Everything else first has what was noted down passed on, except what plainly has nothing to do with it.
  const apart = /^(blend|depth|cull|enable$|disable$|clear|viewport$|scissor|colorMask|frontFace|get(Error|Extension|SupportedExtensions|ContextAttributes)$|isContextLost$)/;
  for (const name of Object.getOwnPropertyNames(gl)) {
    const call = Object.getOwnPropertyDescriptor(gl, name).value;
    if (typeof call !== 'function' || name === 'constructor' || name in mine || apart.test(name)) continue;
    gl[name] = function (...given) { settle(this); return call.apply(this, given); };
  }
}
