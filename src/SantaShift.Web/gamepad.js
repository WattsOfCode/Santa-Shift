// How the browser's controllers reach Raylib. Emscripten copies each controller into a record that Raylib reads, and the two have to agree on
// where everything in it is. Raylib-cs 8.1.0 carries a Raylib compiled with a newer Emscripten than the 3.1.56 that .NET 10 links with. Between
// the two, "is this button held" and "is it connected" went from four bytes to one, so all that follows the first button had moved: Raylib looked
// for "connected" among the buttons, never found it, and no controller did anything. The longer record also ran 192 bytes past the end of Raylib's.
// This takes the place of Emscripten's own function and writes the record as Raylib reads it. When .NET's Emscripten catches up, drop this file
// and its line in SantaShift.Web.csproj.
mergeInto(LibraryManager.library, {
  $fillGamepadEventData__deps: ['$stringToUTF8'],
  $fillGamepadEventData: (record, pad) => {
    const axes = Math.min(pad.axes.length, 64), buttons = Math.min(pad.buttons.length, 64);
    HEAPF64[record >> 3] = pad.timestamp;
    HEAP32[(record + 8) >> 2] = axes;
    HEAP32[(record + 12) >> 2] = buttons;
    for (let i = 0; i < axes; i++) HEAPF64[(record + 16 + i * 8) >> 3] = pad.axes[i];
    for (let i = 0; i < buttons; i++) {
      HEAPF64[(record + 528 + i * 8) >> 3] = pad.buttons[i].value;
      HEAP8[record + 1040 + i] = pad.buttons[i].pressed ? 1 : 0;
    }
    HEAP8[record + 1104] = pad.connected ? 1 : 0;
    HEAP32[(record + 1108) >> 2] = pad.index;
    stringToUTF8(pad.id, record + 1112, 64);
    stringToUTF8(pad.mapping, record + 1176, 64);
  },
});
