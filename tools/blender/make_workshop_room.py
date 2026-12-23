"""
Builds room.blend for the winter update: the big multi-bay workshop, 28 x 13 m, with real window openings along the north
and east walls (the snowy world outside is drawn by the game and seen through them).

    blender --background --factory-startup --python make_workshop_room.py -- <out.blend>

Run make_models.py and make_winter_models.py first. Same structure as the old make_starter_room.py (which built the 23 x 9 m
cabin): a "Cabin" shell collection, "Props" (linked copies), and "Layout markers" that become room_layout.json.
Then: tools/blender/export.ps1 room

Bays (Blender x right, y away from the starting side; game z = -y):
  Kit loft          north-west: four bins under the windows, shelves between them, the supply sled on the west wall
  Assembly          the bench with the out tray beside it, in the middle
  Wrap alcove       north-east: the ribbon table under the windows, with its spool rack
  Furnace corner    west: the fireplace and coal in a stone-floored nook
  Courtyard doors   east wall, with the punch clock beside them; shipping and the tree in the south-east
"""
import math
import os
import random
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from helpers import box, cyl, light, save  # noqa: E402
from make_starter_room import PropPlacer  # noqa: E402
from make_winter_models import WINDOW_SILL, WINDOW_TOP, WINDOW_W  # noqa: E402

import bpy  # noqa: E402

X0, X1, Y0, Y1 = -14.0, 14.0, -6.0, 7.0
HEIGHT = 4.2
R = 0.15

NORTH_WINDOWS = [-11.0, -7.5, -4.0, -0.5, 4.5, 8.0, 11.5]
EAST_WINDOWS = [4.6, -4.0]
DOOR_Y, DOOR_W, DOOR_H = 1.0, 2.6, 2.7

# station id: (x, y, w, d, interact x, interact y, yaw)
STATIONS = {
    "kits_train": (-11.0, 6.4, 2.25, 1.0, -11.0, 5.5, 0),
    "kits_boat": (-7.5, 6.4, 2.25, 1.0, -7.5, 5.5, 0),
    "kits_bear": (-4.0, 6.4, 2.25, 1.0, -4.0, 5.5, 0),
    "kits_robot": (-0.5, 6.4, 2.25, 1.0, -0.5, 5.5, 0),
    "bench": (-3.6, 2.0, 3.0, 1.0, -3.6, 1.25, 0),
    "tray": (-0.6, 2.0, 1.7, 0.9, -0.6, 1.2, 0),
    "ribbon": (4.5, 5.7, 2.5, 1.0, 4.5, 4.9, 0),
    "recycle": (-8.4, 0.6, 1.25, 1.25, -7.25, 0.6, 0),
    "shipping": (9.6, -3.4, 1.75, 1.5, 8.35, -3.4, 0),
    "coal": (-12.85, -1.6, 0.6, 0.6, -11.9, -1.6, 0),
    "supply": (-13.1, 3.4, 1.2, 2.0, -11.95, 3.4, 90),
    "clock": (13.75, -1.9, 0.45, 1.0, 12.95, -1.9, -90),
}

NPC_BENCHES = [(-4.4, -4.3), (3.2, -4.3)]

# Decorations (room_decor.py): model, x, y, turn, height, scale. Only flat carpets and things on walls, sills and beams, so nothing
# new stands in anybody's way and the obstacles stay as they were.
DECOR = [
    ("arch_workshop", 0, 0, 0, 0, 1),
    # carpets: by the bench and tray, the wrap table, the kits, the furnace, shipping and the courtyard doors
    ("deco_carpet_runner", -2.5, 0.72, 90, 0, 1), ("deco_carpet_fair", 4.5, 3.7, 0, 0, 1), ("deco_carpet_snowflake", -5.75, 4.15, 0, 0, 1),
    ("deco_carpet_runner", -10.0, 4.55, 90, 0, 1), ("deco_carpet_braided", -10.05, -1.6, 90, 0, 1), ("deco_carpet_star", 7.35, -3.4, 0, 0, 1),
    ("deco_carpet_runner", 11.3, 1.0, 90, 0, 1),
    # garland along the tops of the walls
    *[("deco_swag", x, Y1, 0, 3.85, 1) for x in NORTH_WINDOWS],
    *[("deco_swag", -11.7 + k * 2.6, Y0, 180, 3.72, 1) for k in range(10)],
    ("deco_swag", X0, 5.5, 90, 3.72, 1), ("deco_swag", X0, 2.9, 90, 3.72, 1), ("deco_swag", X0, -4.6, 90, 3.72, 1),
    *[("deco_swag", X1, y, -90, 3.85, 1) for y in EAST_WINDOWS],
    # windows: greenery over the small ones, candles and flowers on the big sills
    *[("deco_window_dress", x, Y0, 180, 2.62, 0.62) for x in (-8.5, 0.0, 7.2)],
    *[(("deco_candle_bridge", "deco_poinsettia")[k % 2], x, Y1 - 0.12, 0, WINDOW_SILL + 0.02, (1.2, 0.8)[k % 2]) for k, x in enumerate(NORTH_WINDOWS)],
    *[("deco_candle_bridge", X1 - 0.12, y, -90, WINDOW_SILL + 0.02, 1.2) for y in EAST_WINDOWS],
    # walls
    ("deco_banner_deer", -11.4, Y0, 180, 3.0, 1), ("deco_banner_tree", -6.2, Y0, 180, 3.0, 1), ("deco_banner_deer", 9.7, Y0, 180, 3.2, 1),
    ("deco_stockings", 5.4, Y0, 180, 1.95, 0.8), ("deco_cards", -2.5, Y0, 180, 1.92, 0.75), ("deco_bells", 1.95, Y0, 180, 2.7, 0.9),
    ("deco_wreath_grand", X0, 3.4, 90, 2.75, 1.1), ("deco_wreath_grand", X1 - 0.12, DOOR_Y, -90, 3.32, 0.5), ("deco_garland_post", 1.75, 6.5, 0, 0, 1.2), ("deco_garland_post", 7.0, 6.5, 0, 0, 1.2),
    # overhead, clear of the camera
    *[("deco_paper_chain", x, 0.5, 0, 3.92, 1) for x in (-7.0, 0.0, 7.0)],
    *[("deco_baubles", x, 0.5, 0, 3.9, 0.8) for x in (-5.25, 1.75, 8.75)], *[("deco_snowflakes", x, 0.5, 40, 3.9, 0.8) for x in (-8.75, -1.75, 5.25)],
]



def spans(a, b, holes):
    """The parts of a..b left when the (lo, hi) holes are cut out."""
    out, at = [], a
    for lo, hi in sorted(holes):
        if lo > at:
            out.append((at, lo))
        at = max(at, hi)
    if at < b:
        out.append((at, b))
    return out


def log_wall(name, axis, fixed, a, b, holes, col, outward):
    """A log wall along X or Y with openings: holes are (centre, width, bottom, top)."""
    z, course = R, 0
    while z < HEIGHT - R * 0.5:
        cut = [(c - w / 2, c + w / 2) for c, w, lo, hi in holes if z + R > lo and z - R < hi]
        out = 0.35 if course % 2 == (0 if axis == "X" else 1) else 0
        for k, (p, q) in enumerate(spans(a - R - out, b + R + out, cut)):
            mid, length = (p + q) / 2, q - p
            x, y = (mid, fixed) if axis == "X" else (fixed, mid)
            cyl(f"{name}.{course:02d}.{k}", x, y, z, R, length, axis, "log" if course % 3 else "log_dark", col)
        z += R * 1.9
        course += 1
    # Filler between the logs, behind them, cut the same way in bands.
    levels = sorted({0.0, HEIGHT, *[h[2] for h in holes], *[h[3] for h in holes]})
    for lo, hi in zip(levels, levels[1:]):
        cut = [(c - w / 2, c + w / 2) for c, w, zlo, zhi in holes if zlo < hi - 0.001 and zhi > lo + 0.001]
        for k, (p, q) in enumerate(spans(a - 0.4, b + 0.4, cut)):
            mid, length = (p + q) / 2, q - p
            at = fixed + outward * R
            if axis == "X":
                box(f"{name} filler.{lo:.2f}.{k}", mid, at, lo, length, 0.05, hi - lo, "chinking", col)
            else:
                box(f"{name} filler.{lo:.2f}.{k}", at, mid, lo, 0.05, length, hi - lo, "chinking", col)


def plank_floor(col):
    box("Floor base", (X0 + X1) / 2, (Y0 + Y1) / 2, -0.03, X1 - X0 + 0.4, Y1 - Y0 + 0.4, 0.025, "floor_gap", col)
    width, y, row = 0.36, Y0 + 0.18, 0
    while y < Y1:
        x = X0
        seg = 0
        while x < X1 - 0.05:
            length = min(random.uniform(2.4, 4.8), X1 - x)
            box(f"Plank.{row:02d}.{seg}", x + length / 2, y, -0.02, length - 0.015, width - 0.02, 0.02,
                random.choice(("plank_a", "plank_b", "plank_c")), col)
            x += length
            seg += 1
        y += width
        row += 1


def ceiling(col):
    cx, cy = (X0 + X1) / 2, (Y0 + Y1) / 2
    box("Ceiling", cx, cy, HEIGHT, X1 - X0 + 1, Y1 - Y0 + 1, 0.08, "ceiling", col)
    for y in (cy - 2.6, cy + 2.6):
        box(f"Long beam.{y:.1f}", cx, y, HEIGHT - 0.36, X1 - X0 + 0.6, 0.3, 0.3, "beam", col)
    for n in range(8):
        bx = X0 + 1.75 + n * 3.5
        box(f"Beam.{n}", bx, cy, HEIGHT - 0.3, 0.26, Y1 - Y0 + 0.6, 0.3, "beam", col)


def skirting(col):
    """A board along the foot of each wall: the round logs leave a gap there that the snow outside would show through."""
    for n, (a, b, y) in enumerate(((X0, X1, Y0 + 0.02), (X0, X1, Y1 - 0.02))):
        box(f"Skirting x.{n}", (a + b) / 2, y, -0.02, b - a, 0.05, 0.2, "log_dark", col)
    door = (DOOR_Y - DOOR_W / 2 - 0.1, DOOR_Y + DOOR_W / 2 + 0.1)
    for n, (x, a, b) in enumerate(((X0 + 0.02, Y0, Y1), (X1 - 0.02, Y0, door[0]), (X1 - 0.02, door[1], Y1))):
        box(f"Skirting y.{n}", x, (a + b) / 2, -0.02, 0.05, b - a, 0.2, "log_dark", col)


def posts(col):
    """Timber posts that mark the bays without closing them off: the aisles between are 3 m or wider."""
    for n, (x, y) in enumerate(((1.75, 6.5), (7.0, 6.5))):  # either side of the wrap alcove
        box(f"Bay post.{n}", x, y, 0, 0.28, 0.28, HEIGHT - 0.3, "beam", col)
        box(f"Bay brace.{n}", x, y - 0.3, HEIGHT - 1.0, 0.16, 0.16, 0.9, "beam", col, rot=(0.7, 0, 0))
        for k in range(6):  # a candy stripe round each post
            box(f"Bay stripe.{n}.{k}", x, y, 0.4 + k * 0.5, 0.3, 0.3, 0.12, "berry", col)


def marker_empty(name, x, y, col, rot=0.0):
    bpy.ops.object.empty_add(type="SINGLE_ARROW", location=(x, y, 0), rotation=(0, 0, rot))
    e = bpy.context.active_object
    e.name = name
    e.empty_display_size = 0.4
    for c in list(e.users_collection):
        c.objects.unlink(e)
    col.objects.link(e)


def main():
    out_path = os.path.abspath(sys.argv[sys.argv.index("--") + 1])
    bpy.ops.wm.read_factory_settings(use_empty=True)
    random.seed(11)
    save(out_path)  # first, so linked props get paths relative to room.blend
    shell, props, markers = (bpy.data.collections.new(n) for n in ("Cabin", "Props", "Layout markers"))
    for c in (shell, props, markers):
        bpy.context.scene.collection.children.link(c)

    plank_floor(shell)
    windows = [(x, WINDOW_W, WINDOW_SILL, WINDOW_TOP) for x in NORTH_WINDOWS]
    east = [(y, WINDOW_W, WINDOW_SILL, WINDOW_TOP) for y in EAST_WINDOWS] + [(DOOR_Y, DOOR_W, 0.0, DOOR_H)]
    log_wall("Log north", "X", Y1 + R, X0, X1, windows, shell, +1)
    log_wall("Log south", "X", Y0 - R, X0, X1, [], shell, -1)
    log_wall("Log west", "Y", X0 - R, Y0, Y1, [], shell, -1)
    log_wall("Log east", "Y", X1 + R, Y0, Y1, east, shell, +1)
    ceiling(shell)
    posts(shell)
    skirting(shell)

    # Wall props face into the room: north 0, south 180, west 90, east -90 degrees.
    p = PropPlacer(os.path.dirname(out_path), props)
    for x in NORTH_WINDOWS:
        p.place("prop_window_arched", x, Y1, 0)
    for y in EAST_WINDOWS:
        p.place("prop_window_arched", X1, y, -90)
    p.place("prop_double_door", X1, DOOR_Y, -90)
    p.place("prop_fireplace", X0, -1.6, 90)
    p.place("prop_furnace_nook", X0, -1.6, 90)
    p.place("prop_firewood", X0 + 0.4, -3.95)
    p.place("prop_barrels", X0 + 0.55, Y0 + 0.95)
    for x in (-12.85, -9.25, -5.75, -2.25):
        p.place("prop_kit_shelves", x, Y1, 0)
    p.place("prop_ribbon_rack", 4.5, 6.55, 0)
    p.place("prop_tree", 12.3, -4.75)
    p.place("prop_sled", 13.3, 6.1 - 0.35, 0)
    p.place("prop_rug", 0.2, -1.6)
    for x in (-8.5, 0.0, 7.2):
        p.place("prop_window", x, Y0, 180)
    for x, y, yaw in ((-9.25, Y0, 180), (4.2, Y0, 180), (X0, 5.6, 90), (9.75, Y1, 0)):
        p.place("prop_lantern", x, y, yaw)
    p.place("prop_wreath", 3.0, Y0, 180)
    p.place("prop_shelf", -2.5, Y0, 180)
    p.place("prop_shelf", 5.4, Y0, 180)
    p.place("prop_clock", X0, 1.2, 90)
    for n, (bx, by) in enumerate(NPC_BENCHES):
        p.place("prop_npc_bench", bx, by, 0)
        marker_empty(f"npc_{n}", bx - 0.15, by - 0.82, markers, math.pi)
    for model, x, y, yaw, z, scale in DECOR:
        p.place(model, x, y, yaw, z, scale)
    # Moonlight through the big windows (a light for every other one: the shader takes 16 in all).
    for n, x in enumerate((-9.2, -2.2, 6.2)):
        light(f"window north {n}", x, Y1 - 1.0, 2.2, (0.50, 0.62, 0.98), 0.75, 6.5, 0.0, shell)
    light("window east", X1 - 1.0, 4.2, 2.2, (0.50, 0.62, 0.98), 0.65, 6.0, 0.0, shell)
    light("workshop lantern middle", 0.5, 0.8, 3.2, (1.0, 0.78, 0.48), 0.9, 8.5, 0.04, shell)

    # Layout markers
    box("floor_bounds", (X0 + X1) / 2, (Y0 + Y1) / 2, 0, X1 - X0, Y1 - Y0, 0.05, None, markers)
    marker_empty("player_start", 0.2, -1.9, markers)
    for sid, (x, y, w, d, ix, iy, yaw) in STATIONS.items():
        ob = box("st_" + sid, x, y, 0, w, d, 0.5, None, markers)
        # The marker keeps the turn for the model without turning its footprint: the export reads the world box and this yaw.
        ob["yaw"] = yaw
        marker_empty("ip_" + sid, ix, iy, markers)
    for n, (x, y) in enumerate(((1.75, 6.5), (7.0, 6.5))):
        box(f"col_bay_post_{n}", x, y, 0, 0.3, 0.3, 1, None, markers)
    box("col_doors", X1 - 0.02, DOOR_Y, 0, 0.3, DOOR_W, 1, None, markers)
    for ob in markers.objects:
        ob.display_type = "WIRE"
        ob.hide_render = True

    save(out_path)
    print(f"RESULT workshop room saved ({len(shell.objects)} shell pieces, {len(props.objects)} props, {len(STATIONS)} stations)")


if __name__ == "__main__":
    try:
        main()
    except Exception as ex:
        import traceback
        traceback.print_exc()
        print(f"ERROR {ex}")
        sys.exit(1)
