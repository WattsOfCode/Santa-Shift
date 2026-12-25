# Santa Shift

Finish your shift in Santa's workshop while your boss keeps shifting the rules.
A small third-person 3D time-management game for **Game Off 2026** (theme: SHIFT).
Meet each round's quota to move on to a harder round; miss it and the run is over. Round 1 is easy going; from round 2
the letters keep coming (up to ten on the board), from round 3 the quota climbs, and every third round from round 4 is
a rush shift where every order is RUSH.

Built in C# with .NET 10 and [Raylib-cs](https://github.com/ChrisDill/Raylib-cs). No engine. Models are made in Blender.

## Controls

| Keyboard | Controller | Action |
|---|---|---|
| Mouse | Right stick | Look around (the camera follows behind the elf) |
| WASD / Arrows | Left stick / D-pad | Move (relative to the camera) |
| E / Space | A | Collect, start building, add ribbon, ship, recycle |
| 1 / 2 / 3 | X / Y / RB | At the bench: hammer on the part on that key. Follow the order shown; a wrong part or running out of time botches the toy (scrap it in the barrel) |
| Esc | Start | Pause (Esc also cancels the recycle prompt) |
| Arrows, Enter, Esc, or the mouse (click; right click backs out) | D-pad, A, B | Menus |

| Left Shift (hold) | Left stick click | Run, on breaks and in the village |
| F | X | On the sled: drift (hold while steering), or brake |
| Left click / V | RB | At the snowball range: hold to aim, let go to throw |

On a phone or tablet: your left thumb has a stick to walk (push it past its ring to run on breaks), your right thumb drags to look round and
has the USE button, and everything else is tapped: menus, toy parts, ribbons, the prompt at the bottom, and the clock to pause. Settings >
Controls swaps the sides for the left-handed.

Every key and button above (except pause and the menu keys) can be changed in **Settings > Controls**, from the
title screen or the pause menu; prompts show whatever you bound. Settings also has volumes (master, music, effects,
mute), reduced motion and look speed for the mouse and the stick. The pause menu lists your current controls.

Building gets harder each round: less time, then the parts go on in a random order, then they move to different keys.

Each run starts with **Santa's naughty and nice list**. A few children are naughty: their orders want a lump of coal
instead of a toy. Shovel coal from the scuttle at the fireplace (E, hold still for a moment) and ship it like a toy.

The camera swings round behind the elf once it has faced one way for 2 seconds with the mouse left alone (smoothly,
and trackpad jitter doesn't count). On a trackpad, set Settings > Game > Camera follows the elf to Always, or turn it
with Z / C (the triggers on a controller).

The elf holds whatever it carries up on its right hand, beside its head, so you can always see it from behind.

**Ribbons come in colours.** A ribbon order asks for red, gold or green (shown on its card). At the ribbon station the
camera leans in over the spools: click the one you want, or press its key (1 / 2 / 3, X / Y / RB on a controller),
then hold still while it is tied. A toy with the wrong colour won't ship to that child. Colours are in tuning.json.

**Perks between rounds.** After each round you pass, Santa offers three perk cards (four if you beat the quota by 2 or
more) and you keep one for the rest of the run: walk faster, more time at the bench, quicker ribbons and shovelling,
bigger supply crates, longer deadlines, more points. Each can stack a few times. They are listed in `perks.json`.

**Guided first round.** Round 1 of every run is a lesson: glowing arrows on the floor lead from the
elf to the next station (around the furniture), with a hint under Santa's strip and a small card in the bottom-left corner showing how to move and look, and that
every control can be changed in Settings > Controls. The first six orders show every job:
plain toys, one lump of coal for a naughty child, one ribbon and one trip to the supply sled. Know the job already? Turn it off
with the Tutorial button on Santa's list (Tab, or Y on a controller), or in Settings > Game > Tutorial helpers.

**Christmas Spirit.** The star bar under the clock lasts the whole run. Deliveries raise it; missed orders and botched
toys lower it, and it recovers a little between rounds. Keep it above 75% for JOLLY: 10% more points. If it runs out,
the shift ends there and so does the run. Tuned in tuning.json > spirit.

**Unlocks.** Lifetime totals (toys and coal delivered, furthest round, runs played) unlock more perks for Santa to
offer, hat colours for your elf (pick one in **Unlocks** on the title screen), and a Head Start perk before round 1.
They are listed in `unlocks.json` and saved in progress.json next to your settings. To start from scratch, use
**Settings > Game > Start over** on the title screen (press it twice): it erases unlocks, best scores and totals, and
keeps your settings and controls.

**Kit bins run out.** When a shift starts, Santa fills the bins once with one kit for every toy the shift's letters
will ask for (the label says how many are left). Nothing tops them up during the shift. Botch or scrap a kit and that
bin comes up short: its label turns red, and you have to fetch a supply crate from the **supply sled** against the west
wall and carry it to the bin (E) to restock it (2 kits per crate, `resupplyKits` in tuning.json). The guided first round
is one kit short on purpose, so its last lesson order teaches the sled. Without a supply station in `stations.json`, bins
never run out. Every kit crate and bin sign shows its toy's picture (painted at startup from the order-card icons).

**Helper elves.** From round 2 Pip the runner works for you: leave finished toys and coal on the **out tray** beside the bench
and Pip ships them. Perk cards hire more (a ribbon elf ties ribbons on toys waiting on the tray, a stocker refills bins and
shovels coal), make them faster or double them up, and three lifetime unlocks put them on your crew from round 1. Santa's rule
changes throw them: a rush sends them running in circles, a new ribbon colour leaves the ribbon elf tying the old one. Press use
beside one to set it straight. The list on the right of the screen shows who needs you. Tuned in `tuning.json > helpers`; names
and mutterings in `helpers.json`; the aisles they walk in `waypoints.json`.

**Santa's memos.** From round 2 some of a shift's four rule changes are swapped for memos: every order in one ribbon colour, one
toy in demand, a coal audit, a bench with no instructions, or a cocoa break when no deadline moves. The pool is in `events.json`.

**Winter breaks.** After you pick a perk, the courtyard doors open. Ring the bell beside them to go straight to the next shift,
or stay out as long as you like: a sled run with gates, ramps and medals, a snowball range, hot cocoa (Warm Mittens for the next
shift), snowmen that are still there next time, and a village with a tavern, a hat shop and a very full post office.
Further up the lane: **Elf Row** (knock on the doors), the **Reindeer Quarters**, where a carrot a break makes friends of the team and
meeting all nine gets you a flight over the village, and **Santa's house**, where the big man talks, a present waits after each shift
and Mrs Claus will let you bake (cut, bake, ice). There may also be some very large footprints.
At the **Tipsy Reindeer** the patrons gossip about the shift you just worked. Gift tokens buy hats, beards, coats, wings, sleds and lights for
the village, and the **advent calendar** has 24 doors with goals that count on shifts and breaks alike. **Visit the village** on
the title screen is the same place with no clock at all. Settings > Game > Winter breaks turns breaks off. Everything out there
is data: `yard.json`, `tavern.json`, `advent.json`, `shop.json`, `northpole.json`.

**Punch out early.** The punch clock on the east wall, by the courtyard doors, ends the shift: press E there, then E again
to confirm (move or Esc to cancel), or click Punch out / Keep working. The shift is scored as if time had run out, so with the quota met it's a safe pass;
short of it, the run ends.

**Display.** Settings > Display has the frame rate (match my monitor, which new players start with, 30 to 360, or unlimited), fullscreen
(also F11 or Alt+Enter), graphics quality, 3D resolution, edge smoothing and a frame rate counter. The rules step at 60 Hz whatever the
frame rate, with movement smoothed between steps. On a laptop running on battery, NVIDIA
Battery Boost can hold games to 30 fps: plug in or turn it off.

## Player downloads (Windows and Mac)

Players don't need this repository or .NET. Double-click **`tools\release\make_player_download.cmd`** (needs the .NET
10 SDK and Python) to make three downloads in `publish\`, about 60 MB each:

| Download | For | First launch |
|---|---|---|
| `SantaShift.exe` | Windows 10 and 11 | The whole game in one file: double-click it. On "Windows protected your PC", More info > Run anyway |
| `SantaShift-macOS-AppleSilicon.zip` | Macs with M1 or later | Drag the app to Applications, then paste the two Terminal lines from the note (`xattr -cr` and `codesign --sign -`) |
| `SantaShift-macOS-Intel.zip` | Intel Macs | Drag the app to Applications, open it once, then Privacy & Security > Open Anyway |

None of them is signed: Windows signing needs a code-signing certificate, and Mac signing an Apple Developer ID
($99 a year) plus notarization. Apple Silicon Macs won't start an app with no signature at all, so that note has the
player give it a local one. `tools/release/make_mac_apps.py` builds the Mac apps and zips them with Unix permissions
(a zip made with Windows tools would drop the executable bit). The `publish` folder isn't committed; attach the zips
to a GitHub release or the jam page.

## Browser version

`py tools/web/make_web.py` makes `publish/SantaShift-Web.zip`, ready for itch.io ("This file will be played in the browser"). It is the same
game: `src/SantaShift.Web` compiles the desktop project's own source files to WebAssembly and draws with WebGL 2. It needs the `wasm-tools`
workload (`dotnet workload install wasm-tools`), so it isn't part of the solution. Saves live in the browser, separate from the desktop
game's. No Quit, no frame rate setting, and the shift's tune isn't muffled outside; everything else is the same.

It also plays on phones and tablets (iOS 16.4 or newer, or an up-to-date Android browser). `Core/Rules/TouchPad.cs` decides what each finger
does, a screen asks for its buttons with `IScreen.Touch`, and a message in dialogue.json can have a `_touch` version for players with no keys.

## Build and run

Requires the .NET 10 SDK. Double-click **`Play Santa Shift.cmd`** (Windows) or **`Play Santa Shift.command`** (Mac) to
build the latest code and play. On Windows the build runs in a minimised window that closes when the game starts, and
the game has no console window; if the build fails, a message says so and the details open in Notepad. On Windows, double-click **`Add Desktop Shortcut.cmd`** once for a Santa Shift
shortcut on your desktop with the game's candy cane icon. On a Mac, macOS blocks a downloaded script the first time: open System Settings >
Privacy & Security and click Open Anyway, or run `bash "Play Santa Shift.command"` in Terminal from the game folder.
If double-clicking says it can't be run, run `chmod +x "Play Santa Shift.command"` once. Tested on an Intel Mac
(macOS 15). Or, on any system:

```
dotnet build
dotnet run --project src/SantaShift.Game
dotnet test
```

Release packaging (`dotnet publish`) is not set up yet.

## Project layout

```
src/SantaShift.Core/    Models and rules. Plain C#, no Raylib, fully unit-tested.
  Models/               Data: Item, Order, Toy, ChildLetter, Station, RunState, Settings...
  Rules/                Simulation (one 60 Hz step; drawn at up to 120+ fps), OrderSystem, CraftingSystem, EventSystem, Scoring
  Content/              Loads and validates the JSON data files
  Persistence/          Settings and best scores (JSON in %AppData%/SantaShift)
src/SantaShift.Game/    Views and controllers. All Raylib code lives here.
  App/                  Window, fixed-step game loop, screen switching
  Controllers/          Title, Workshop, Results screens, and player / interaction / pause input
  Views/World/          3D drawing: room, stations, elf, toys (Blender model or grey-box fallback)
  Views/UI/             HUD, order cards, Santa strip, menus, results
  Services/             Input, audio, asset library (each behind an interface, so it can be swapped)
  Content/data/         All tunable data: tuning, toys, letters, stations, events, dialogue, render
  Content/models/       Exported .glb files from Blender
tests/SantaShift.Tests/ xUnit tests for Core, including the GDD's scoring examples
docs/                   Design document, decision log, Blender export rules
source-assets/blender/  .blend source files (not shipped)
```

**MVC rule:** views only read state, controllers turn input into commands, and only `Core/Rules` changes the game.

## Changing content without code

Everything in `src/SantaShift.Game/Content/data/` is plain JSON (comments allowed):

- **letters.json**: add or remove children's letters. A letter for an unknown toy is skipped with a warning.
- **audio/**: `music_menu.mp3` (title, list, results) and `music_workshop.mp3` (the shift) loop and crossfade; `.ogg` or
  `.wav` work too. Volume is the Music setting (`MusicVolume`, 0.25 by default). Missing files just mean silence.
  The sound effects (`<id>.wav`, listed in GDD section 17) are synthesised by `py tools/audio/make_sfx.py`; edit a
  sound's recipe there and rerun it, or drop in your own `.wav` with the same name.
- **perks.json**: the perks Santa offers between rounds (effect, amount, how many times each can stack).
- **unlocks.json**: what lifetime totals unlock (a perk, a hat colour, or the head start).
- **tuning.json**: deadlines, quotas, speeds, spawn times, score values.
- **toys.json / stations.json**: add a toy, give it a dispenser, move fixtures.
- **events.json / dialogue.json**: Santa's schedule and every line of text.
- **render.json**: window size, internal resolution (lower it for weak devices), camera.

The tests load the real data files, so `dotnet test` catches a broken edit.

## Adding Blender models

The room itself is `source-assets/blender/room.blend`; see "Designing the room" in the export guide.
For other models, save the `.blend` in `source-assets/blender/` named after the model, then run `.\tools\blender\export.ps1`.
It exports to `Content/models/` and checks the rules in [docs/blender-export.md](docs/blender-export.md).
Or export by hand and drop the `.glb` into `Content/models/`
with the name used in `toys.json` / `stations.json` (or `elf.glb`, `kit_crate.glb`, `ribbon_bow.glb`).
A missing model simply shows the grey-box shape.

## Credits and licenses

Music: "Toy Factory Jingle" and "Cozy Christmas Game Ambience" by **blueeyedmonkey** (free to use; credit requested).
Sound effects: made for the game, synthesised from scratch by `tools/audio/make_sfx.py`.

Interface font: Barlow SemiBold (SIL Open Font License, `Content/fonts/OFL.txt`), shipped so text looks the same on
Windows and macOS. To try another, put a font whose licence allows shipping it at `Content/fonts/ui.ttf`.

The credits are in the game under **Settings > Credits** (edit `Content/data/credits.json`).
See [ASSET_CREDITS.md](ASSET_CREDITS.md) and [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).

**License: all rights reserved.** Santa Shift is source-available, not open source: you may play it, read the code
here, and stream or record it, but not copy, modify, redistribute or reuse any of it without written permission from
WattsOfCode. Donations are welcome and buy no rights. Full terms in [LICENSE.txt](LICENSE.txt).
