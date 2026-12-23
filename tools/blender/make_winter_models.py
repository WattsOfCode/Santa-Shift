"""
Builds the winter update's .blend files: the bigger workshop's fixtures, the courtyard, the village and the tavern.

    blender --background --factory-startup --python make_winter_models.py -- <output folder> [model names...]

Same rules as make_models.py (1 unit = 1 m, front faces -Y, origin on the floor or on the wall). Re-running OVERWRITES the
files it builds, so pass model names once you've started editing by hand. Export with tools/blender/export.ps1 <names>.
"""
import math
import os
import random
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from helpers import box, cone, cyl, disc, new_file, save, sphere, torus  # noqa: E402
from make_models import limb  # noqa: E402

import bpy  # noqa: E402
import tavern_details  # noqa: E402

TAU = math.pi * 2


# ================================================================ inside the workshop

# The arched window: the hole in the wall is this wide, from SILL to TOP (make_workshop_room.py cuts the same hole, and
# the game draws the frosted glass in it: Views/World/WindowGlass.cs).
WINDOW_W, WINDOW_SILL, WINDOW_TOP = 2.4, 0.95, 3.45


def prop_window_arched(c):
    """Tall timber window with an arched top and small panes. Wall-mounted and open: you can see out through it."""
    w, z0, z1, t = WINDOW_W, WINDOW_SILL, WINDOW_TOP, 0.12
    y, d = 0.12, 0.34
    for s in (-1, 1):
        box(f"Post.{s}", s * (w / 2 - t / 2), y, z0, t, d, z1 - z0, "frame", c)
    box("Head", 0, y, z1 - t, w, d, t, "frame", c)
    box("Sill", 0, -0.06, z0 - 0.08, w + 0.24, 0.5, 0.09, "frame", c)
    # The arch: short timbers following a half ellipse, with boards filling the corners above it.
    rise, half = 0.75, w / 2 - t
    n = 9
    for k in range(n):
        a0, a1 = math.pi * k / n, math.pi * (k + 1) / n
        x0, x1 = math.cos(a0) * half, math.cos(a1) * half
        h0, h1 = math.sin(a0) * rise, math.sin(a1) * rise
        mx, mh = (x0 + x1) / 2, (h0 + h1) / 2
        base = z1 - t - rise
        length = math.hypot(x1 - x0, h1 - h0) + 0.03
        cube = box(f"Arch.{k}", mx, y, base + mh - 0.05, length, d - 0.06, 0.1, "log_dark", c,
                   rot=(0, -math.atan2(h1 - h0, x1 - x0), 0))
        cube.name = f"Arch.{k}"
        top = z1 - t
        if top - (base + mh) > 0.05:
            box(f"Spandrel.{k}", mx, y + 0.02, base + mh, abs(x1 - x0) + 0.01, 0.1, top - (base + mh), "log_dark", c)
    for x in (-0.38, 0.38):
        box(f"Mullion.{x}", x, y, z0, 0.045, 0.1, z1 - z0 - t - 0.1, "frame", c)
    for z in (1.62, 2.3):
        box(f"Bar.{z}", 0, y, z, w - t, 0.1, 0.045, "frame", c)
    # A swag of pine and berries under the arch top, and a drift of snow on the outer sill.
    for k in range(7):
        x = -0.9 + k * 0.3
        sphere(f"Swag.{k}", x, -0.08, z1 + 0.02 - 0.1 * math.cos((k - 3) / 3 * 1.4), 0.1, "pine", c, segments=7, rings=5, scale=(1.7, 0.8, 0.8))
        if k % 2:
            sphere(f"Swag berry.{k}", x, -0.17, z1 - 0.08, 0.035, "berry", c, segments=6, rings=4)
    box("Sill snow", 0, 0.34, z0 - 0.01, w - 0.1, 0.16, 0.08, "snow", c)


def prop_double_door(c):
    """The courtyard doors' frame, 2.6 m wide and 2.7 high, wall-mounted: the leaves are their own model (door_leaf), so the
    game can swing them open at break time."""
    w, h = 2.6, 2.7
    for s in (-1, 1):
        box(f"Jamb.{s}", s * (w / 2 + 0.1), 0.05, 0, 0.22, 0.42, h + 0.1, "frame", c)
        # A lantern on each side; the game lights them up when the quota bell rings.
        box(f"Lantern plate.{s}", s * (w / 2 + 0.42), -0.02, 1.75, 0.12, 0.05, 0.34, "iron", c)
        box(f"Lantern cap.{s}", s * (w / 2 + 0.42), -0.16, 2.06, 0.2, 0.2, 0.05, "iron", c)
        box(f"Lantern glass.{s}", s * (w / 2 + 0.42), -0.16, 1.8, 0.15, 0.15, 0.26, "glass", c)
        box(f"Lantern base.{s}", s * (w / 2 + 0.42), -0.16, 1.75, 0.19, 0.19, 0.05, "iron", c)
    box("Lintel", 0, 0.05, h, w + 0.5, 0.46, 0.24, "frame", c)
    box("Threshold", 0, 0.05, 0, w, 0.5, 0.025, "log_dark", c)
    for k in range(11):
        x = -1.35 + k * 0.27
        sphere(f"Garland.{k}", x, -0.24, h + 0.12 - 0.07 * math.sin(k * 1.3), 0.12, "pine", c, segments=7, rings=5, scale=(1.4, 0.9, 0.9))
        sphere(f"Garland light.{k}", x, -0.34, h + 0.08 - 0.07 * math.sin(k * 1.3), 0.034,
               ("bulb_yellow", "lamp_red", "lamp_green")[k % 3], c, segments=6, rings=4)
    for s in (-1, 1):
        box(f"Bow.{s}", s * 0.13, -0.36, h + 0.06, 0.22, 0.06, 0.16, "berry", c, rot=(0, s * 0.35, 0))
    sphere("Bow knot", 0, -0.38, h + 0.14, 0.06, "berry", c, segments=7, rings=5)


def door_leaf(c):
    """One leaf of the courtyard doors, 1.3 x 2.7, hinged at its origin and reaching towards +X, with a frosted pane."""
    w, h = 1.29, 2.66
    for n in range(4):
        x = w / 8 + n * w / 4
        if n in (1, 2):
            box(f"Low plank.{n}", x, 0, 0.02, w / 4 - 0.01, 0.08, 1.15, ("plank_a", "plank_c")[n % 2], c)
            box(f"High plank.{n}", x, 0, 2.2, w / 4 - 0.01, 0.08, h - 2.2, ("plank_a", "plank_c")[n % 2], c)
        else:
            box(f"Plank.{n}", x, 0, 0.02, w / 4 - 0.01, 0.08, h - 0.02, "plank_b", c)
    box("Pane", w / 2, 0, 1.17, w / 2, 0.03, 1.03, "ice", c)
    box("Pane bar v", w / 2, 0, 1.17, 0.05, 0.1, 1.03, "frame", c)
    box("Pane bar h", w / 2, 0, 1.66, w / 2, 0.1, 0.05, "frame", c)
    for z in (0.25, 1.05, 2.25):
        for s in (-1, 1):
            box(f"Ledge.{z}.{s}", w / 2, s * 0.055, z, w - 0.08, 0.035, 0.13, "log_dark", c)
        for s in (-1, 1):
            box(f"Strap.{z}.{s}", 0.3, s * 0.08, z + 0.04, 0.55, 0.014, 0.05, "iron", c)
    for s in (-1, 1):
        torus(f"Ring.{s}", w - 0.14, s * 0.1, 1.12, 0.07, 0.014, "gold", c, rot=(math.pi / 2, 0, 0), segments=(12, 4))
        torus(f"Wreath.{s}", w / 2, s * 0.1, 1.72, 0.25, 0.07, "pine", c, rot=(math.pi / 2, 0, 0), segments=(14, 6))
        for k in range(6):
            a = k * TAU / 6
            sphere(f"Berry.{s}.{k}", w / 2 + math.cos(a) * 0.25, s * 0.17, 1.72 + math.sin(a) * 0.25, 0.03, "berry", c, segments=6, rings=4)


def station_tray(c):
    """The out tray, 1.7 x 0.9, top at 0.6 m: a table with four pads where finished toys and coal wait for the runner elf."""
    w, d, h = 1.7, 0.9, 0.6
    box("Top", 0, 0, h - 0.08, w, d, 0.08, "bench_top", c)
    for x in (-1, 1):
        for y in (-1, 1):
            box(f"Leg.{x}.{y}", x * (w / 2 - 0.09), y * (d / 2 - 0.09), 0, 0.1, 0.1, h - 0.08, "log", c)
        box(f"Rail.{x}", x * (w / 2 - 0.02), 0, h, 0.04, d, 0.07, "log_dark", c)
    box("Rail back", 0, d / 2 - 0.02, h, w, 0.04, 0.07, "log_dark", c)
    box("Shelf", 0, 0, 0.16, w - 0.24, d - 0.24, 0.03, "plank_b", c)
    for k in range(4):
        box(f"Pad.{k}", -0.6 + k * 0.4, 0, h, 0.34, 0.6, 0.012, ("berry", "pine")[k % 2], c)
    box("Sign", 0, -d / 2 - 0.02, h - 0.2, 0.8, 0.03, 0.2, "berry", c)
    box("Sign arrow", -0.05, -d / 2 - 0.04, h - 0.125, 0.4, 0.02, 0.05, "snow", c)
    cone("Sign tip", 0.22, -d / 2 - 0.04, h - 0.1, 0.08, 0.0, 0.14, "snow", c, verts=3, rot=(0, math.pi / 2, 0))


def prop_ribbon_rack(c):
    """A standing rack behind the ribbon table: three pegs, one per ribbon colour, where the game hangs the spare spools."""
    for s in (-1, 1):
        box(f"Upright.{s}", s * 0.95, 0, 0, 0.09, 0.12, 2.0, "log_dark", c)
        box(f"Foot.{s}", s * 0.95, 0, 0, 0.12, 0.5, 0.08, "log_dark", c)
    box("Crown", 0, 0, 1.96, 2.1, 0.16, 0.12, "berry", c)
    box("Crown trim", 0, -0.09, 1.99, 2.0, 0.02, 0.05, "gold", c)
    for z in (0.95, 1.3, 1.65):
        cyl(f"Rod.{z}", 0, 0, z, 0.018, 1.86, "X", "steel", c, verts=6)


def prop_furnace_nook(c):
    """The coal corner's stone floor and its spilled coal, 3.6 m along the wall (X), 2.6 out from it. Wall-mounted: the wall is at y = 0.
    (It had stone pillars and a beam until players asked what they were.)"""
    rng = random.Random(5)
    for ix in range(8):
        for iy in range(6):
            box(f"Flag.{ix}.{iy}", -1.6 + ix * 0.46, -0.22 - iy * 0.45, -0.012, 0.43, 0.42, 0.022,
                rng.choice(("stone_a", "stone_b", "stone_c")), c)
    for k in range(10):
        a = rng.uniform(0, TAU)
        r = rng.uniform(0, 0.34)
        sphere(f"Coal.{k}", -1.3 + math.cos(a) * r, -0.45 + math.sin(a) * r * 0.7, 0.08 + 0.1 * (1 - r / 0.34), 0.1, "coal", c, segments=6, rings=4)


def prop_kit_shelves(c):
    """Tall shelves of boxed toys for the kit loft, 1.0 wide, against the wall."""
    rng = random.Random(9)
    for s in (-1, 1):
        box(f"Side.{s}", s * 0.48, -0.2, 0, 0.06, 0.4, 3.1, "log_dark", c)
    for n in range(6):
        z = 0.12 + n * 0.58
        box(f"Board.{n}", 0, -0.2, z, 0.94, 0.4, 0.05, "plank_b", c)
        if n == 5:
            continue
        x = -0.4
        while x < 0.3:
            w = rng.uniform(0.18, 0.3)
            h = rng.uniform(0.2, 0.42)
            m = rng.choice(("gift_a", "berry", "pine", "gold", "burlap", "crate_edge"))
            box(f"Box.{n}.{x:.2f}", x + w / 2, -0.22, z + 0.05, w - 0.02, 0.28, h, m, c)
            box(f"Tape.{n}.{x:.2f}", x + w / 2, -0.22, z + 0.05, 0.03, 0.288, h + 0.006, "snow", c)
            x += w + 0.02


# ================================================================ outdoors: small things

def yard_lamp(c):
    """Candy-cane street lamp, 2.6 m."""
    for k in range(9):
        cyl(f"Pole.{k}", 0, 0, 0.13 + k * 0.26, 0.055, 0.26, "Z", "berry" if k % 2 else "snow", c, verts=8)
    for k in range(6):
        a0, a1 = math.pi * k / 6, math.pi * (k + 1) / 6
        r = 0.24
        limb(f"Hook.{k}", (r - math.cos(a0) * r, 0, 2.34 + math.sin(a0) * r), (r - math.cos(a1) * r, 0, 2.34 + math.sin(a1) * r),
             0.055, 0.055, "snow" if k % 2 else "berry", c)
    cyl("Chain", 0.48, 0, 2.28, 0.01, 0.14, "Z", "iron", c, verts=4)
    box("Cap", 0.48, 0, 2.18, 0.26, 0.26, 0.05, "iron", c)
    box("Glow", 0.48, 0, 1.92, 0.19, 0.19, 0.26, "lamp_glow", c)
    box("Base", 0.48, 0, 1.88, 0.23, 0.23, 0.04, "iron", c)
    sphere("Cap snow", 0.48, 0, 2.24, 0.13, "snow", c, segments=8, rings=5, scale=(1, 1, 0.5))
    sphere("Foot snow", 0, 0, 0, 0.26, "snow", c, segments=9, rings=5, scale=(1, 1, 0.5))
    box("Bow", 0, -0.08, 1.4, 0.3, 0.05, 0.16, "pine", c)


def yard_fence(c):
    """A 2 m length of low picket fence with snow on its rails."""
    for k in range(5):
        x = -0.8 + k * 0.4
        box(f"Picket.{k}", x, 0, 0, 0.12, 0.05, 0.62, "berry" if k % 2 else "white", c)
        cone(f"Tip.{k}", x, 0, 0.68, 0.085, 0.0, 0.12, "berry" if k % 2 else "white", c, verts=4, rot=(0, 0, math.pi / 4))
    for z in (0.2, 0.46):
        box(f"Rail.{z}", 0, 0.04, z, 2.0, 0.04, 0.07, "white", c)
        box(f"Rail snow.{z}", 0, 0.045, z + 0.07, 2.0, 0.05, 0.03, "snow", c)


def yard_bell(c):
    """The punch-in bell on a post beside the doors: ring it to start the next shift. 1.7 m."""
    box("Post", 0, 0, 0, 0.14, 0.14, 1.65, "log_dark", c)
    box("Arm", 0.24, 0, 1.48, 0.6, 0.1, 0.1, "log_dark", c)
    box("Brace", 0.16, 0, 1.24, 0.06, 0.06, 0.36, "log_dark", c, rot=(0, 0.8, 0))
    cone("Bell", 0.44, 0, 1.28, 0.17, 0.07, 0.26, "gold", c, verts=14)
    torus("Bell lip", 0.44, 0, 1.16, 0.165, 0.02, "gold", c, segments=(14, 5))
    sphere("Clapper", 0.44, 0, 1.12, 0.045, "iron", c, segments=7, rings=5)
    cyl("Rope", 0.44, 0, 0.9, 0.012, 0.42, "Z", "berry", c, verts=5)
    sphere("Rope knot", 0.44, 0, 0.68, 0.04, "berry", c, segments=6, rings=4)
    box("Sign", 0, -0.09, 0.8, 0.62, 0.04, 0.34, "bench_top", c)
    box("Sign trim", 0, -0.085, 0.77, 0.68, 0.03, 0.4, "berry", c)
    sphere("Snow", 0, 0, 1.66, 0.13, "snow", c, segments=8, rings=5, scale=(1, 1, 0.5))
    sphere("Foot snow", 0, 0, 0, 0.28, "snow", c, segments=9, rings=5, scale=(1, 1, 0.45))


def yard_advent(c):
    """The advent calendar: a standing house front with 24 little doors (6 x 4). The game draws the numbers and open doors.
    2.7 m wide, doors from 0.62 m up in cells of 0.4 x 0.4."""
    w = 2.7
    box("Back", 0, 0, 0.35, w, 0.16, 2.0, "wall_red", c)
    for s in (-1, 1):
        box(f"Post.{s}", s * (w / 2 + 0.05), 0, 0, 0.14, 0.24, 2.4, "frame", c)
        box(f"Roof.{s}", s * 0.76, 0, 2.62, 1.78, 0.5, 0.09, "log_dark", c, rot=(0, s * 0.42, 0))
        box(f"Roof snow.{s}", s * 0.76, 0, 2.71, 1.76, 0.52, 0.09, "snow", c, rot=(0, s * 0.42, 0))
    box("Gable", 0, 0, 2.3, 1.7, 0.12, 0.3, "wall_red", c)
    cone("Star", 0, -0.1, 2.55, 0.2, 0.0, 0.05, "star_glow", c, verts=5, rot=(math.pi / 2, 0, 0))
    for r in range(4):
        for k in range(6):
            x, z = -1.05 + k * 0.42, 0.52 + (3 - r) * 0.43
            box(f"Cell.{r}.{k}", x, -0.085, z, 0.36, 0.03, 0.37, ("gift_b", "pine", "gold")[(r + k) % 3], c)
    box("Shelf snow", 0, -0.05, 2.33, w, 0.3, 0.05, "snow", c)


def yard_cocoa_stand(c):
    """Hot cocoa booth, 2.4 wide, counter at 0.75 m, striped awning. Front -Y."""
    w, d = 2.4, 1.5
    box("Counter", 0, -d / 2 + 0.15, 0, w, 0.35, 0.72, "plank_a", c)
    box("Counter top", 0, -d / 2 + 0.1, 0.72, w + 0.12, 0.5, 0.06, "bench_top", c)
    box("Back", 0, d / 2, 0, w, 0.08, 2.1, "plank_b", c)
    for s in (-1, 1):
        box(f"Side.{s}", s * w / 2, 0.15, 0, 0.08, d - 0.3, 0.72, "plank_c", c)
        for y in (-d / 2, d / 2):
            box(f"Post.{s}.{y}", s * w / 2, y, 0, 0.1, 0.1, 2.15, "log_dark", c)
    for k in range(8):
        x = -w / 2 - 0.05 + (k + 0.5) * (w + 0.1) / 8
        box(f"Awning.{k}", x, -0.05, 2.12, (w + 0.1) / 8 - 0.005, d + 0.6, 0.06, "berry" if k % 2 else "snow", c, rot=(0.24, 0, 0))
        cone(f"Scallop.{k}", x, -d / 2 - 0.3, 1.86, 0.17, 0.0, 0.2, "berry" if k % 2 else "snow", c, verts=4, rot=(math.pi, 0, math.pi / 4))
    box("Awning snow", 0, 0.2, 2.26, w, 0.9, 0.08, "snow", c, rot=(0.24, 0, 0))
    cyl("Urn", 0.65, -0.52, 1.0, 0.2, 0.44, "Z", "gold", c, verts=12)
    sphere("Urn lid", 0.65, -0.52, 1.22, 0.19, "gold", c, segments=10, rings=5, scale=(1, 1, 0.5))
    cyl("Tap", 0.65, -0.75, 0.92, 0.022, 0.12, "Y", "iron", c, verts=6)
    for k in range(4):
        cyl(f"Mug.{k}", -0.85 + k * 0.26, -0.62, 0.84, 0.065, 0.12, "Z", ("berry", "snow", "pine", "gold")[k], c, verts=10)
        disc(f"Cocoa.{k}", -0.85 + k * 0.26, -0.62, 0.895, 0.055, 0.055, 0.01, "stout", c, verts=10)
    box("Menu", -0.6, d / 2 - 0.06, 1.2, 0.9, 0.03, 0.5, "ink", c)
    for k in range(3):
        box(f"Menu line.{k}", -0.6, d / 2 - 0.08, 1.3 + k * 0.12, 0.6 - 0.1 * k, 0.01, 0.03, "snow", c)


def yard_mug(c):
    """A mug to hold: 14 cm, with foam."""
    cyl("Mug", 0, 0, 0.07, 0.06, 0.14, "Z", "plank_c", c, verts=10)
    for z in (0.025, 0.115):
        cyl(f"Band.{z}", 0, 0, z, 0.063, 0.018, "Z", "gold", c, verts=10)
    torus("Handle", 0.075, 0, 0.07, 0.035, 0.011, "gold", c, rot=(math.pi / 2, 0, 0), segments=(10, 4))
    for k, (x, y, r) in enumerate(((0, 0, 0.05), (0.03, 0.02, 0.032), (-0.03, 0.015, 0.034), (0.0, -0.035, 0.03))):
        sphere(f"Foam.{k}", x, y, 0.145, r, "snow", c, segments=7, rings=5, scale=(1, 1, 0.7))


def yard_moustache(c):
    """A foam moustache, placed against the elf's face (elf rest pose, head bone)."""
    for s in (-1, 1):
        sphere(f"Curl.{s}", s * 0.05, -0.215, 0.665, 0.042, "white", c, segments=8, rings=5, scale=(1.5, 0.7, 0.75))
        sphere(f"Tip.{s}", s * 0.115, -0.185, 0.685, 0.026, "white", c, segments=7, rings=5, scale=(1.3, 0.8, 0.9))


def elf_scarf(c):
    """A scarf round the elf's neck (elf rest pose, chest bone). Near-white: the game tints it."""
    torus("Loop", 0, -0.01, 0.635, 0.095, 0.036, "ribbon_white", c, segments=(12, 6))
    box("Tail.0", 0.07, -0.13, 0.44, 0.075, 0.03, 0.19, "ribbon_white", c, rot=(0.12, 0.12, 0))
    box("Tail.1", 0.0, 0.12, 0.4, 0.08, 0.03, 0.24, "ribbon_shade", c, rot=(-0.25, -0.1, 0))
    for k in range(3):
        box(f"Fringe.{k}", 0.055 + k * 0.024, -0.142, 0.4, 0.012, 0.018, 0.05, "ribbon_shade", c)


def elf_vest(role_mat, badge):
    """A coworker's vest and badge over the tunic (elf rest pose, chest bone), so each helper's job shows from afar."""
    def build(c):
        cone("Vest", 0, 0.0, 0.525, 0.165, 0.108, 0.215, role_mat, c, verts=12)
        box("Vest opening", 0, -0.13, 0.43, 0.05, 0.05, 0.18, "tunic", c, rot=(-0.22, 0, 0))
        for s in (-1, 1):
            box(f"Stripe.{s}", s * 0.085, -0.112, 0.46, 0.022, 0.03, 0.13, "snow", c, rot=(-0.24, 0, s * 0.45))
        if badge == "bag":  # the runner's satchel
            box("Satchel", 0.17, 0.05, 0.33, 0.1, 0.2, 0.17, "burlap", c)
            box("Satchel flap", 0.18, 0.05, 0.43, 0.11, 0.21, 0.07, "boot", c)
            box("Strap", -0.0, -0.12, 0.5, 0.24, 0.03, 0.035, "boot", c, rot=(0, 0.75, 0))
        elif badge == "spool":  # the ribbon elf's spools
            for k, m in enumerate(("berry", "gold", "pine")):
                cyl(f"Spool.{k}", -0.1 + k * 0.1, -0.19, 0.38, 0.042, 0.06, "X", m, c, verts=10)
            box("Belt", 0, -0.165, 0.365, 0.34, 0.025, 0.03, "boot", c)
        else:  # the stocker's lamp and coal smudges
            cyl("Lamp", 0.0, -0.17, 0.5, 0.045, 0.05, "Y", "iron", c, verts=10)
            cyl("Lamp glass", 0.0, -0.2, 0.5, 0.034, 0.02, "Y", "lamp_glow", c, verts=10)
            for k, (x, z) in enumerate(((-0.08, 0.44), (0.09, 0.48), (-0.06, 0.57))):
                sphere(f"Smudge.{k}", x, -0.13, z, 0.025, "soot", c, segments=6, rings=4)
    return build


def yard_sled(c):
    """The racing sled, 1.3 m long, pointing -Y. The seat is near-white: the game tints it."""
    for s in (-1, 1):
        box(f"Runner.{s}", s * 0.26, 0, 0, 0.05, 1.15, 0.05, "steel", c)
        torus(f"Curl.{s}", s * 0.26, -0.58, 0.14, 0.13, 0.026, "gold", c, rot=(0, math.pi / 2, 0), segments=(12, 5))
        for y in (-0.35, 0.05, 0.42):
            box(f"Strut.{s}.{y}", s * 0.26, y, 0.05, 0.04, 0.04, 0.14, "log_dark", c)
    for k in range(5):
        box(f"Slat.{k}", -0.22 + k * 0.11, 0.02, 0.18, 0.095, 1.15, 0.035, "ribbon_white" if k % 2 == 0 else "ribbon_shade", c)
    box("Front bar", 0, -0.5, 0.2, 0.62, 0.06, 0.05, "gold", c)
    box("Back rest", 0, 0.57, 0.2, 0.52, 0.05, 0.24, "ribbon_white", c, rot=(-0.2, 0, 0))
    cyl("Rope", 0, -0.42, 0.32, 0.012, 0.4, "X", "burlap", c, verts=5)
    for s in (-1, 1):
        sphere(f"Bell.{s}", s * 0.2, -0.54, 0.22, 0.035, "gold", c, segments=7, rings=5)


def yard_sled_gate(c):
    """One pole of a slalom gate, 1.7 m, with a pennant (near-white: tinted red or green)."""
    cyl("Pole", 0, 0, 0.85, 0.035, 1.7, "Z", "steel", c, verts=8)
    box("Pennant", 0.26, 0, 1.24, 0.46, 0.02, 0.32, "ribbon_white", c)
    sphere("Knob", 0, 0, 1.73, 0.06, "gold", c, segments=8, rings=5)
    sphere("Foot", 0, 0, 0, 0.24, "snow", c, segments=8, rings=5, scale=(1, 1, 0.5))


def yard_ramp(c):
    """A wooden launch ramp, 2.4 wide and 2.6 long, rising towards -Y (the way the sled goes) to 0.75 m."""
    length, rise = 2.6, 0.75
    a = math.atan2(rise, length)
    for k in range(6):
        x = -1.0 + k * 0.4
        box(f"Board.{k}", x, 0, rise / 2 - 0.02, 0.38, math.hypot(length, rise), 0.05, ("plank_a", "plank_c")[k % 2], c, rot=(-a, 0, 0))
    for s in (-1, 1):
        box(f"Edge.{s}", s * 1.2, 0, rise / 2 - 0.01, 0.07, math.hypot(length, rise), 0.1, "berry", c, rot=(-a, 0, 0))
        box(f"Prop.{s}", s * 1.0, -length / 2 + 0.12, 0, 0.12, 0.12, rise - 0.04, "log_dark", c)
    for k in range(3):
        cone(f"Arrow.{k}", 0, 0.7 - k * 0.6, 0.25 + k * 0.175, 0.28, 0.0, 0.02, "gold", c, verts=3, rot=(-a, 0, -math.pi / 2 - math.pi / 3 * 2))


def yard_sled_hut(c):
    """The sled run's start: an arch with a banner, 3.4 wide; also marks the finish."""
    for s in (-1, 1):
        for k in range(8):
            cyl(f"Pole.{s}.{k}", s * 2.6, 0, 0.2 + k * 0.4, 0.1, 0.4, "Z", "berry" if k % 2 else "snow", c, verts=10)
        sphere(f"Ball.{s}", s * 2.6, 0, 3.3, 0.18, "gold", c, segments=10, rings=6)
        sphere(f"Snow.{s}", s * 2.6, 0, 0, 0.5, "snow", c, segments=10, rings=5, scale=(1, 1, 0.45))
    box("Banner", 0, 0, 2.45, 5.0, 0.05, 0.6, "berry", c)
    box("Banner trim", 0, 0.0, 2.4, 5.1, 0.04, 0.06, "gold", c)
    box("Banner top", 0, 0.0, 3.02, 5.1, 0.04, 0.06, "gold", c)
    for k in range(9):
        sphere(f"Bulb.{k}", -2.2 + k * 0.55, -0.05, 3.12, 0.06, ("bulb_yellow", "lamp_green", "lamp_red")[k % 3], c, segments=6, rings=4)


def yard_sled_sign(c):
    """The sign by the courtyard where you start a sled run: a sled on a post with an arrow uphill."""
    box("Post", 0, 0, 0, 0.12, 0.12, 1.6, "log_dark", c)
    box("Board", 0, -0.07, 1.05, 1.15, 0.05, 0.42, "wall_blue", c)
    box("Trim", 0, -0.06, 1.01, 1.23, 0.04, 0.5, "snow", c)
    box("Shaft", -0.1, -0.11, 1.22, 0.55, 0.02, 0.08, "gold", c, rot=(0, -0.35, 0))
    cone("Tip", 0.24, -0.11, 1.385, 0.13, 0.0, 0.2, "gold", c, verts=3, rot=(0, math.pi / 2 - 0.35, 0))
    sphere("Snow", 0, 0, 1.62, 0.12, "snow", c, segments=8, rings=5, scale=(1.2, 1, 0.5))
    sphere("Foot", 0, 0, 0, 0.3, "snow", c, segments=9, rings=5, scale=(1, 1, 0.45))
    for n, (x, turn) in enumerate(((0.75, 0.18), (1.05, 0.3))):  # spare sleds leaning in the snow
        box(f"Spare deck.{n}", x, 0.12, 0.05, 0.36, 0.05, 1.05, ("berry", "pine")[n], c, rot=(turn, 0, 0))
        for s in (-1, 1):
            box(f"Spare runner.{n}.{s}", x + s * 0.17, 0.05, 0.02, 0.04, 0.05, 1.1, "steel", c, rot=(turn, 0, 0))


def yard_token(c):
    """A gift token: a little wrapped present with a bow, floating and spinning in the game. Centred at its origin + 0.18."""
    box("Gift", 0, 0, 0.04, 0.28, 0.28, 0.26, "berry", c)
    box("Band x", 0, 0, 0.035, 0.29, 0.07, 0.27, "gold", c)
    box("Band y", 0, 0, 0.035, 0.07, 0.29, 0.27, "gold", c)
    for s in (-1, 1):
        torus(f"Bow.{s}", s * 0.06, 0, 0.345, 0.05, 0.018, "gold", c, rot=(math.pi / 2, 0, 0), segments=(10, 4))


def yard_candy_ring(c):
    """A candy ring to sled through, 1.6 m across, standing."""
    n = 14
    for k in range(n):
        a0, a1 = k * TAU / n, (k + 1) * TAU / n
        limb(f"Ring.{k}", (math.cos(a0) * 0.8, 0, 0.95 + math.sin(a0) * 0.8), (math.cos(a1) * 0.8, 0, 0.95 + math.sin(a1) * 0.8),
             0.07, 0.07, "lamp_red" if k % 2 else "white", c)


def yard_target_elf(c):
    """A flat painted wooden elf on a stick for the snowball range: 1.5 m."""
    box("Stick", 0, 0.03, 0, 0.08, 0.05, 0.6, "log_dark", c)
    box("Body", 0, 0, 0.5, 0.46, 0.05, 0.45, "elf_green", c)
    box("Belt", 0, -0.03, 0.62, 0.47, 0.02, 0.07, "gold", c)
    cyl("Face", 0, 0, 1.08, 0.2, 0.05, "Y", "skin", c, verts=16)
    for s in (-1, 1):
        cone(f"Ear.{s}", s * 0.26, 0, 1.1, 0.07, 0.0, 0.18, "skin", c, verts=4, rot=(0, s * math.pi / 2, 0))
        cyl(f"Eye.{s}", s * 0.075, -0.03, 1.12, 0.025, 0.02, "Y", "ink", c, verts=8)
    cone("Hat", 0, 0, 1.4, 0.21, 0.0, 0.34, "berry", c, verts=4, rot=(0, 0, math.pi / 4))
    sphere("Bobble", 0, 0, 1.58, 0.05, "snow", c, segments=7, rings=5)
    for k, (r, m) in enumerate(((0.17, "snow"), (0.115, "berry"), (0.055, "snow"))):
        cyl(f"Bull.{k}", 0, -0.032 - k * 0.006, 0.79, r, 0.012, "Y", m, c, verts=16)


def yard_target_deer(c):
    """A mechanical reindeer on wheels for the snowball range, side-on: 1.5 m."""
    box("Cart", 0, 0, 0.1, 0.9, 0.3, 0.08, "log_dark", c)
    for x in (-0.32, 0.32):
        for s in (-1, 1):
            cyl(f"Wheel.{x}.{s}", x, s * 0.17, 0.1, 0.1, 0.05, "Y", "gold", c, verts=12)
        box(f"Leg.{x}", x, 0, 0.18, 0.08, 0.1, 0.4, "deer", c)
    box("Body", 0, 0, 0.55, 0.85, 0.24, 0.34, "deer", c)
    box("Rug", 0, 0, 0.6, 0.36, 0.26, 0.31, "berry", c)
    box("Neck", -0.42, 0, 0.75, 0.16, 0.16, 0.42, "deer", c, rot=(0, -0.35, 0))
    box("Head", -0.62, 0, 1.08, 0.34, 0.18, 0.18, "deer_light", c)
    sphere("Nose", -0.8, 0, 1.17, 0.05, "lamp_red", c, segments=8, rings=5)
    for s in (-1, 1):
        limb(f"Antler.{s}", (-0.52, s * 0.05, 1.24), (-0.46, s * 0.18, 1.56), 0.022, 0.015, "antler", c, verts=5)
        limb(f"Tine.{s}", (-0.49, s * 0.12, 1.42), (-0.62, s * 0.17, 1.54), 0.016, 0.01, "antler", c, verts=5)
    cyl("Key shaft", 0.05, -0.18, 0.74, 0.02, 0.14, "Y", "steel", c, verts=6)
    torus("Key", 0.05, -0.27, 0.74, 0.07, 0.018, "steel", c, rot=(math.pi / 2, 0, 0), segments=(10, 4))


def yard_range(c):
    """The snowball range's stand: a counter with a pile of snowballs, 3 m wide. Front (the throwing side) is +Y."""
    box("Counter", 0, 0, 0, 3.0, 0.4, 0.55, "wall_green", c)
    box("Top", 0, 0, 0.55, 3.1, 0.5, 0.06, "bench_top", c)
    for k in range(6):
        box(f"Stripe.{k}", -1.25 + k * 0.5, -0.205, 0, 0.12, 0.02, 0.55, "snow", c)
    for s in (-1, 1):
        n = 0
        for row, count in enumerate((4, 3, 2)):
            for k in range(count):
                sphere(f"Ball.{s}.{row}.{k}", s * 1.05 + (k - (count - 1) / 2) * 0.15, 0, 0.68 + row * 0.12, 0.08, "snow", c, segments=7, rings=5)
                n += 1
        box(f"Post.{s}", s * 1.5, 0, 0, 0.1, 0.1, 2.3, "log_dark", c)
    box("Sign", 0, 0, 2.05, 3.1, 0.08, 0.4, "berry", c)
    box("Sign snow", 0, 0, 2.45, 3.1, 0.16, 0.07, "snow", c)
    for k in range(5):
        sphere(f"Dot.{k}", -1.0 + k * 0.5, -0.06, 2.25, 0.09, "snow", c, segments=8, rings=5)


def yard_snowball(c):
    """A rolled ball of snow, radius 0.5 (the game scales it): for snowmen, and thrown small."""
    sphere("Ball", 0, 0, 0.5, 0.5, "snow", c, segments=14, rings=9)
    rng = random.Random(3)
    for k in range(9):
        a, b = rng.uniform(0, TAU), rng.uniform(-0.9, 0.9)
        r = 0.47
        sphere(f"Lump.{k}", math.cos(a) * math.cos(b) * r, math.sin(a) * math.cos(b) * r, 0.5 + math.sin(b) * r, 0.09, "snow_shade", c, segments=6, rings=4)


def yard_snowman_face(c):
    """What goes on a finished snowman's head (radius 0.22, its centre at the origin): eyes, carrot, smile."""
    for s in (-1, 1):
        sphere(f"Eye.{s}", s * 0.075, -0.2, 0.06, 0.026, "coal", c, segments=6, rings=4)
    cone("Carrot", 0, -0.31, 0.0, 0.035, 0.0, 0.24, "carrot", c, verts=7, rot=(math.pi / 2, 0, 0))
    for k in range(5):
        a = -2.4 + k * 0.42
        sphere(f"Smile.{k}", math.cos(a) * 0.1 + 0.0, -0.2, -0.0 + math.sin(a) * 0.1, 0.016, "coal", c, segments=5, rings=4)


def yard_snowman_hat(kind):
    """Snowman hats, sitting on a head whose top is at the origin."""
    def build(c):
        if kind == "top":
            cyl("Brim", 0, 0, 0.0, 0.24, 0.03, "Z", "ink", c, verts=14)
            cyl("Crown", 0, 0, 0.14, 0.15, 0.27, "Z", "ink", c, verts=14)
            cyl("Band", 0, 0, 0.05, 0.155, 0.05, "Z", "berry", c, verts=14)
        elif kind == "santa":
            torus("Trim", 0, 0, -0.02, 0.18, 0.05, "snow", c, segments=(12, 6))
            cone("Hat", 0, 0, 0.18, 0.18, 0.03, 0.36, "berry", c, verts=12, rot=(0.15, 0.12, 0))
            sphere("Bobble", 0.05, -0.05, 0.38, 0.06, "snow", c, segments=8, rings=5)
        else:
            cyl("Bucket", 0, 0, 0.1, 0.17, 0.26, "Z", "steel", c, verts=12)
            torus("Rim", 0, 0, -0.02, 0.175, 0.016, "iron", c, segments=(12, 4))
    return build


# ================================================================ animals and vehicles

def yard_reindeer(c):
    """A reindeer standing, 1.7 m to the antler tips, facing -Y."""
    for x in (-0.14, 0.14):
        for y in (-0.36, 0.36):
            limb(f"Leg.{x}.{y}", (x, y, 0.62), (x * 1.05, y - 0.02, 0.05), 0.06, 0.036, "deer", c)
            cyl(f"Hoof.{x}.{y}", x * 1.05, y - 0.02, 0.035, 0.045, 0.07, "Z", "ink", c, verts=7)
    sphere("Body", 0, 0, 0.78, 0.27, "deer", c, segments=12, rings=8, scale=(0.9, 1.95, 0.95))
    sphere("Chest", 0, -0.4, 0.78, 0.22, "deer_light", c, segments=10, rings=7, scale=(0.9, 0.9, 1.1))
    limb("Neck", (0, -0.42, 0.85), (0, -0.62, 1.16), 0.14, 0.1, "deer", c)
    sphere("Head", 0, -0.74, 1.22, 0.13, "deer", c, segments=10, rings=7, scale=(0.85, 1.35, 0.9))
    sphere("Muzzle", 0, -0.9, 1.17, 0.075, "deer_light", c, segments=8, rings=6, scale=(1, 1.1, 0.9))
    sphere("Nose", 0, -0.985, 1.19, 0.035, "ink", c, segments=7, rings=5)
    for s in (-1, 1):
        sphere(f"Eye.{s}", s * 0.095, -0.79, 1.27, 0.02, "ink", c, segments=6, rings=4)
        cone(f"Ear.{s}", s * 0.16, -0.63, 1.3, 0.045, 0.0, 0.15, "deer", c, verts=5, rot=(0, s * 1.2, 0))
        limb(f"Antler.{s}", (s * 0.06, -0.66, 1.32), (s * 0.24, -0.56, 1.6), 0.022, 0.016, "antler", c, verts=5)
        limb(f"Antler up.{s}", (s * 0.24, -0.56, 1.6), (s * 0.2, -0.62, 1.8), 0.016, 0.008, "antler", c, verts=5)
        limb(f"Tine.{s}", (s * 0.17, -0.6, 1.49), (s * 0.18, -0.76, 1.62), 0.014, 0.007, "antler", c, verts=5)
    sphere("Tail", 0, 0.54, 0.88, 0.06, "snow", c, segments=7, rings=5)
    torus("Collar", 0, -0.5, 0.98, 0.125, 0.025, "berry", c, rot=(0.85, 0, 0), segments=(12, 5))
    sphere("Bell", 0, -0.62, 0.87, 0.04, "gold", c, segments=7, rings=5)


def yard_deer_shape(c):
    """A running reindeer as a flat dark shape seen side-on (faces -X): for the ridge and the sky. Very few triangles."""
    m = "ink"
    box("Body", 0, 0, 0.62, 0.95, 0.08, 0.3, m, c)
    box("Neck", -0.52, 0, 0.8, 0.15, 0.08, 0.4, m, c, rot=(0, -0.55, 0))
    box("Head", -0.72, 0, 1.08, 0.3, 0.08, 0.14, m, c)
    for k, (x, a) in enumerate(((-0.4, 0.75), (-0.3, -0.35), (0.34, 0.5), (0.44, -0.7))):
        box(f"Leg.{k}", x - math.sin(a) * 0.26, 0, 0.12, 0.07, 0.06, 0.56, m, c, rot=(0, a, 0))
    for k, (x, z, a) in enumerate(((-0.58, 1.2, 0.3), (-0.48, 1.24, 0.8), (-0.66, 1.34, -0.4))):
        box(f"Antler.{k}", x, 0, z, 0.035, 0.05, 0.3, m, c, rot=(0, a, 0))


def yard_sleigh_shape(c):
    """The flying sleigh as a dark shape (faces -X), with a lantern."""
    box("Body", 0, 0, 0.25, 1.4, 0.1, 0.4, "ink", c)
    box("Back", 0.62, 0, 0.5, 0.2, 0.1, 0.6, "ink", c, rot=(0, 0.2, 0))
    box("Runner", 0, 0, 0.0, 1.7, 0.1, 0.06, "ink", c)
    sphere("Sack", 0.35, 0, 0.85, 0.35, "ink", c, segments=8, rings=5, scale=(1, 0.3, 1))
    sphere("Driver", -0.15, 0, 0.85, 0.24, "ink", c, segments=8, rings=5, scale=(0.8, 0.3, 1.2))
    cone("Hat", -0.12, 0, 1.25, 0.15, 0.0, 0.3, "ink", c, verts=6)
    sphere("Lantern", -0.75, 0, 0.6, 0.09, "lamp_glow", c, segments=7, rings=5)


def yard_sleigh(c):
    """Santa's sleigh, parked: 2.8 m long, pointing -Y, loaded with sacks."""
    for s in (-1, 1):
        box(f"Runner.{s}", s * 0.6, 0, 0, 0.07, 2.5, 0.07, "gold", c)
        torus(f"Curl.{s}", s * 0.6, -1.25, 0.28, 0.27, 0.045, "gold", c, rot=(0, math.pi / 2, 0), segments=(14, 5))
        for y in (-0.7, 0.1, 0.85):
            box(f"Strut.{s}.{y}", s * 0.58, y, 0.06, 0.06, 0.06, 0.3, "gold", c)
        box(f"Side.{s}", s * 0.62, 0.15, 0.4, 0.09, 1.9, 0.55, "berry", c)
        box(f"Side top.{s}", s * 0.62, 0.15, 0.94, 0.12, 1.95, 0.06, "gold", c)
        # flickering lantern posts (the glow is drawn by the game)
        cyl(f"Lamp post.{s}", s * 0.66, -0.95, 0.95, 0.025, 0.7, "Z", "iron", c, verts=6)
        box(f"Lamp.{s}", s * 0.66, -0.95, 1.28, 0.15, 0.15, 0.2, "lamp_glow", c)
        box(f"Lamp cap.{s}", s * 0.66, -0.95, 1.48, 0.19, 0.19, 0.04, "iron", c)
    box("Floor", 0, 0.1, 0.34, 1.25, 2.1, 0.08, "wall_red", c)
    box("Front", 0, -0.86, 0.38, 1.25, 0.1, 0.5, "berry", c, rot=(0.35, 0, 0))
    box("Back", 0, 1.1, 0.4, 1.3, 0.1, 0.85, "berry", c, rot=(-0.15, 0, 0))
    box("Seat", 0, -0.05, 0.42, 1.12, 0.5, 0.3, "burlap", c)
    box("Seat back", 0, 0.22, 0.7, 1.12, 0.12, 0.42, "burlap", c)
    for k, (x, y, r, m) in enumerate(((-0.25, 0.72, 0.36, "burlap"), (0.28, 0.68, 0.33, "pine"), (0.0, 0.85, 0.34, "burlap"))):
        sphere(f"Sack.{k}", x, y, 0.72 + 0.12 * k, r, m, c, segments=9, rings=6, scale=(1, 0.9, 1.15))
    for k, (x, y, m) in enumerate(((-0.3, 0.5, "gift_a"), (0.2, 0.45, "gold"), (0.0, 0.62, "gift_b"))):
        box(f"Gift.{k}", x, y, 1.02 + 0.06 * k, 0.22, 0.22, 0.2, m, c, rot=(0.2, 0.1 * k, 0.4 * k))


# ================================================================ buildings (front -Y, about elf size: doors 1.7 m)

def gable_roof(c, name, w, d, z, rise, over=0.45, tile="log_dark", snow=0.16):
    """A pitched roof with its ridge along Y, a blanket of snow on top and icicles at the front eaves."""
    half = w / 2 + over
    a = math.atan2(rise, w / 2)
    slope = half / math.cos(a)
    for s in (-1, 1):
        cx, cz = s * half / 2, z + rise - math.tan(a) * half / 2
        box(f"{name} tiles.{s}", cx, 0, cz - 0.06, slope, d + over * 2, 0.12, tile, c, rot=(0, s * a, 0))
        box(f"{name} snow.{s}", cx + s * 0.02, 0, cz + 0.05, slope - 0.12, d + over * 2 - 0.12, snow, "snow", c, rot=(0, s * a, 0))
        for k in range(5):
            x = s * (0.4 + k * (half - 0.5) / 4.4)
            zz = z + rise - math.tan(a) * abs(x) - 0.1
            cone(f"{name} icicle.{s}.{k}", x, -d / 2 - over + 0.03, zz - 0.12, 0.035, 0.0, 0.2 + 0.1 * (k % 3), "ice", c, verts=5, rot=(math.pi, 0, 0))
    sphere(f"{name} ridge snow", 0, 0, z + rise + 0.04, 0.16, "snow", c, segments=8, rings=5, scale=(1.5, (d + over * 2) / 0.33, 0.8))


def gable_wall(c, name, w, y, z, rise, t, mat):
    """The triangle of wall under a gable, as stacked boards."""
    n = 7
    for k in range(n):
        width = w * (1 - (k + 0.5) / n)
        box(f"{name}.{k}", 0, y, z + k * rise / n, width, t, rise / n + 0.005, mat, c)


def timbered(c, w, d, h, rise, wall, trim="frame"):
    """A half-timbered house: walls, corner posts, beams and gables."""
    box("Walls", 0, 0, 0, w, d, h, wall, c)
    box("Plinth", 0, 0, 0, w + 0.1, d + 0.1, 0.3, "stone_b", c)
    for sx in (-1, 1):
        for sy in (-1, 1):
            box(f"Corner.{sx}.{sy}", sx * w / 2, sy * d / 2, 0, 0.18, 0.18, h, trim, c)
    for y in (-d / 2 - 0.02, d / 2 + 0.02):
        gable_wall(c, f"Gable.{y:.1f}", w, y * 0.99, h, rise, 0.12, wall)
        box(f"Beam.{y:.1f}", 0, y, h - 0.1, w + 0.2, 0.12, 0.18, trim, c)
    gable_roof(c, "Roof", w, d, h, rise)


def lit_window(c, name, x, y, z, w, h, side=False):
    """A glowing window with a cross frame, on the front (-Y) or a side wall (side = +1 / -1)."""
    if side:
        box(name + " glow", x + side * 0.03, y, z, 0.04, w, h, "window_glow", c)
        box(name + " frame v", x + side * 0.055, y, z, 0.03, 0.05, h, "frame", c)
        box(name + " frame h", x + side * 0.055, y, z + h / 2, 0.03, w, 0.05, "frame", c)
        box(name + " sill", x + side * 0.08, y, z - 0.06, 0.16, w + 0.16, 0.07, "frame", c)
        box(name + " snow", x + side * 0.09, y, z + 0.01, 0.12, w + 0.1, 0.05, "snow", c)
        return
    box(name + " glow", x, y - 0.03, z, w, 0.04, h, "window_glow", c)
    for s in (-1, 1):
        box(name + f" jamb.{s}", x + s * (w / 2 + 0.03), y - 0.05, z, 0.07, 0.06, h, "frame", c)
        box(name + f" shutter.{s}", x + s * (w / 2 + 0.2), y - 0.04, z, 0.24, 0.04, h, "pine_dark", c)
    box(name + " frame v", x, y - 0.055, z, 0.05, 0.03, h, "frame", c)
    box(name + " frame h", x, y - 0.055, z + h / 2, w, 0.03, 0.05, "frame", c)
    box(name + " sill", x, y - 0.1, z - 0.06, w + 0.24, 0.18, 0.07, "frame", c)
    box(name + " snow", x, y - 0.1, z + 0.01, w + 0.16, 0.14, 0.05, "snow", c)


def house_door(c, x, y, mat="wall_red", w=0.95, h=1.75):
    box("Door", x, y - 0.04, 0.02, w, 0.08, h, mat, c)
    box("Door pane", x, y - 0.09, 1.1, w * 0.5, 0.03, 0.42, "window_glow", c)
    for s in (-1, 1):
        box(f"Door jamb.{s}", x + s * (w / 2 + 0.06), y - 0.05, 0, 0.13, 0.12, h + 0.06, "frame", c)
    box("Door head", x, y - 0.05, h + 0.04, w + 0.3, 0.14, 0.14, "frame", c)
    torus("Door wreath", x, y - 0.11, 0.78, 0.17, 0.045, "pine", c, rot=(math.pi / 2, 0, 0), segments=(12, 5))
    sphere("Door knob", x + w * 0.38, y - 0.11, 0.86, 0.035, "gold", c, segments=7, rings=5)
    box("Step", x, y - 0.3, 0, w + 0.4, 0.5, 0.06, "stone_c", c)


def chimney(c, x, y, z, h):
    box("Chimney", x, y, z, 0.55, 0.55, h, "stone_a", c)
    box("Chimney cap", x, y, z + h, 0.68, 0.68, 0.1, "stone_c", c)
    box("Chimney snow", x, y, z + h + 0.1, 0.62, 0.62, 0.08, "snow", c)


def string_lights(c, name, x0, x1, y, z, sag, n=9):
    """Coloured bulbs along a sagging wire on a front."""
    for k in range(n):
        t = k / (n - 1)
        sphere(f"{name}.{k}", x0 + (x1 - x0) * t, y, z - sag * 4 * t * (1 - t), 0.055,
               ("bulb_yellow", "lamp_red", "bulb_blue", "lamp_green")[k % 4], c, segments=6, rings=4)


def village_tavern(c):
    """The Tipsy Reindeer: 7.4 x 5.4, two gables, a hanging sign with a reindeer that has had a few. Front -Y."""
    w, d, h = 7.4, 5.4, 2.6
    timbered(c, w, d, h, 2.5, "wall_cream")
    for k, x in enumerate((-2.4, -1.3, 1.3, 2.4)):
        box(f"Timber.{k}", x, -d / 2 - 0.03, 0.3, 0.13, 0.08, h - 0.4, "frame", c)
    for s in (-1, 1):
        box(f"Cross.{s}", s * 3.05, -d / 2 - 0.03, 0.25, 0.11, 0.06, 1.5, "frame", c, rot=(0, s * 0.6, 0))
        lit_window(c, f"Window.{s}", s * 1.95, -d / 2, 1.0, 0.95, 1.05)
        lit_window(c, f"Side.{s}", s * w / 2, 0.6, 1.0, 1.1, 1.0, side=s)
    house_door(c, 0, -d / 2, "wall_green", w=1.15, h=1.95)
    lit_window(c, "Attic", 0, -d / 2 - 0.05, 3.2, 0.8, 0.75)
    chimney(c, 2.3, 1.0, 3.2, 2.1)
    string_lights(c, "Lights", -w / 2, w / 2, -d / 2 - 0.5, h + 0.02, 0.35, 15)
    # The sign: a swinging board on an iron arm.
    box("Sign arm", -1.0, -d / 2 - 0.55, 2.75, 0.06, 1.1, 0.06, "iron", c)
    for y in (-0.35, -0.95):
        cyl(f"Sign chain.{y}", -1.0, -d / 2 + y, 2.65, 0.012, 0.2, "Z", "iron", c, verts=4)
    box("Sign", -1.0, -d / 2 - 0.65, 1.88, 0.07, 0.85, 0.68, "wall_red", c)
    box("Sign rim", -1.0, -d / 2 - 0.65, 1.84, 0.05, 0.93, 0.76, "gold", c)
    for s in (-1, 1):
        x = -1.0 + s * 0.05
        sphere(f"Sign deer.{s}", x, -d / 2 - 0.65, 2.16, 0.17, "deer", c, segments=9, rings=6, scale=(0.2, 1, 1.1))
        sphere(f"Sign nose.{s}", x + s * 0.03, -d / 2 - 0.68, 2.07, 0.06, "lamp_red", c, segments=7, rings=5, scale=(0.6, 1, 1))
        for t in (-1, 1):
            box(f"Sign antler.{s}.{t}", x, -d / 2 - 0.65 + t * 0.13, 2.28, 0.03, 0.03, 0.2, "antler", c, rot=(t * 0.6, 0, 0))
    # Barrels and a bench outside.
    for k, (x, y) in enumerate(((3.1, -d / 2 - 0.5), (3.75, -d / 2 - 0.45))):
        cyl(f"Barrel.{k}", x, y, 0.42, 0.3, 0.84, "Z", "log", c, verts=12)
        for z in (0.15, 0.68):
            cyl(f"Hoop.{k}.{z}", x, y, z, 0.31, 0.05, "Z", "iron", c, verts=12)
        disc(f"Barrel snow.{k}", x, y, 0.84, 0.29, 0.29, 0.07, "snow", c, verts=12)
    box("Bench", -2.6, -d / 2 - 0.5, 0.32, 1.3, 0.36, 0.06, "bench_top", c)
    for s in (-1, 1):
        box(f"Bench leg.{s}", -2.6 + s * 0.5, -d / 2 - 0.5, 0, 0.09, 0.32, 0.32, "log_dark", c)
    tavern_details.front(c)


def village_hat_shop(c):
    """Elf Outfitters: 5 x 4.4, blue, with a bay window of hats and a giant hat on the roof. Front -Y."""
    w, d, h = 5.0, 4.4, 2.4
    timbered(c, w, d, h, 2.0, "wall_blue")
    house_door(c, 1.35, -d / 2, "wall_red")
    # Bay window with hats on stands.
    box("Bay base", -0.85, -d / 2 - 0.35, 0, 2.3, 0.7, 0.62, "plank_b", c)
    box("Bay floor", -0.85, -d / 2 - 0.35, 0.62, 2.4, 0.8, 0.06, "frame", c)
    box("Bay glow", -0.85, -d / 2 - 0.06, 0.68, 2.2, 0.06, 1.15, "window_glow", c)
    box("Bay roof", -0.85, -d / 2 - 0.35, 1.85, 2.5, 0.86, 0.1, "log_dark", c)
    box("Bay snow", -0.85, -d / 2 - 0.35, 1.95, 2.44, 0.8, 0.1, "snow", c)
    for s in (-1, 1):
        for y in (-0.68, -0.05):
            box(f"Bay post.{s}.{y}", -0.85 + s * 1.13, -d / 2 + y, 0.68, 0.07, 0.07, 1.18, "frame", c)
    for k, m in enumerate(("berry", "gold", "pine", "gift_a")):
        x = -1.65 + k * 0.53
        cyl(f"Stand.{k}", x, -d / 2 - 0.38, 0.82, 0.025, 0.28, "Z", "log_dark", c, verts=6)
        torus(f"Hat trim.{k}", x, -d / 2 - 0.38, 1.0, 0.12, 0.035, "snow", c, segments=(10, 5))
        cone(f"Hat.{k}", x, -d / 2 - 0.38, 1.17, 0.13, 0.015, 0.32, m, c, verts=10, rot=(0, 0.12, 0))
        sphere(f"Hat bobble.{k}", x + 0.03, -d / 2 - 0.38, 1.35, 0.04, "snow", c, segments=6, rings=4)
    box("Sign", 0, -d / 2 - 0.12, 2.5, 2.6, 0.08, 0.42, "ink", c)
    box("Sign trim", 0, -d / 2 - 0.1, 2.46, 2.7, 0.06, 0.5, "gold", c)
    cone("Sign hat", 0, -d / 2 - 0.2, 2.72, 0.13, 0.0, 0.28, "berry", c, verts=8)
    box("Sign hat trim", 0, -d / 2 - 0.2, 2.55, 0.3, 0.08, 0.06, "snow", c)
    # The giant hat on the ridge.
    torus("Giant trim", 0, -0.6, 4.45, 0.62, 0.17, "snow", c, segments=(16, 7))
    cone("Giant hat", 0, -0.6, 5.1, 0.62, 0.2, 1.3, "berry", c, verts=16)
    cone("Giant tip", 0.3, -0.6, 5.85, 0.22, 0.05, 0.75, "berry", c, verts=12, rot=(0, 1.0, 0))
    sphere("Giant bobble", 0.72, -0.6, 5.95, 0.2, "snow", c, segments=10, rings=6)
    string_lights(c, "Lights", -w / 2, w / 2, -d / 2 - 0.5, h, 0.3, 11)
    lit_window(c, "Side.1", w / 2, 0.3, 0.9, 1.0, 0.95, side=1)
    lit_window(c, "Side.-1", -w / 2, 0.3, 0.9, 1.0, 0.95, side=-1)


def village_post_office(c):
    """The letter drop: 4.6 x 4, green, with a giant mail slot and letters piling up out of it. Front -Y."""
    w, d, h = 4.6, 4.0, 2.4
    timbered(c, w, d, h, 1.9, "wall_green")
    house_door(c, -1.4, -d / 2, "gift_a")
    box("Slot plate", 0.75, -d / 2 - 0.06, 0.75, 1.9, 0.1, 1.05, "berry", c)
    box("Slot", 0.75, -d / 2 - 0.12, 1.25, 1.5, 0.05, 0.2, "soot", c)
    box("Slot rim", 0.75, -d / 2 - 0.11, 1.47, 1.6, 0.08, 0.06, "gold", c)
    box("Slot letters", 0.75, -d / 2 - 0.17, 1.28, 1.3, 0.18, 0.12, "white", c)
    rng = random.Random(12)
    for k in range(70):  # the pile
        r = abs(rng.gauss(0, 0.62))
        x = 0.75 + rng.choice((-1, 1)) * min(r, 1.6)
        y = -d / 2 - 0.35 - abs(rng.gauss(0, 0.5))
        z = max(0.02, 0.75 * math.exp(-((x - 0.75) ** 2) * 0.9 - (y + d / 2 + 0.35) ** 2 * 1.2) * rng.uniform(0.7, 1.0))
        m = rng.choice(("white", "white", "crate_light", "gift_b"))
        ob = box(f"Letter.{k}", x, y, z, 0.26, 0.18, 0.015, m, c, rot=(rng.uniform(-0.5, 0.5), rng.uniform(-0.5, 0.5), rng.uniform(0, 3)))
        if k % 4 == 0:
            sphere(f"Seal.{k}", x, y, z + 0.02, 0.028, "berry", c, segments=5, rings=4)
        ob.name = f"Letter.{k}"
    box("Sign", 0, -d / 2 - 0.12, 2.5, 2.3, 0.08, 0.42, "wall_red", c)
    box("Sign trim", 0, -d / 2 - 0.1, 2.46, 2.4, 0.06, 0.5, "gold", c)
    box("Sign letter", 0, -d / 2 - 0.18, 2.58, 0.42, 0.03, 0.26, "white", c)
    for s in (-1, 1):
        box(f"Sign flap.{s}", s * 0.1, -d / 2 - 0.2, 2.72, 0.24, 0.02, 0.025, "berry", c, rot=(0, s * 0.6, 0))
    chimney(c, -1.3, 0.8, 2.9, 1.6)
    string_lights(c, "Lights", -w / 2, w / 2, -d / 2 - 0.5, h, 0.3, 11)
    lit_window(c, "Side.1", w / 2, 0.2, 0.9, 1.0, 0.95, side=1)
    lit_window(c, "Side.-1", -w / 2, 0.2, 0.9, 1.0, 0.95, side=-1)


def village_stable(c):
    """The reindeer stable: 8 x 4.6, open at the front with three stalls and hay. Front -Y."""
    w, d, h = 8.0, 4.6, 2.5
    box("Back wall", 0, d / 2 - 0.08, 0, w, 0.16, h, "wall_red", c)
    for s in (-1, 1):
        box(f"Side wall.{s}", s * (w / 2 - 0.08), 0, 0, 0.16, d, h, "wall_red", c)
    for k in range(4):
        x = -w / 2 + 0.12 + k * (w - 0.24) / 3
        box(f"Post.{k}", x, -d / 2 + 0.1, 0, 0.2, 0.2, h, "frame", c)
        if 0 < k < 3:
            box(f"Stall.{k}", x, 0.2, 0, 0.1, d - 0.8, 1.05, "plank_b", c)
            box(f"Stall rail.{k}", x, 0.2, 1.05, 0.14, d - 0.8, 0.07, "frame", c)
    for k in range(3):
        x = -w / 2 + w / 6 + k * w / 3
        box(f"Hay.{k}", x, 1.6, 0, 1.7, 0.7, 0.35, "straw", c)
        for j in range(3):
            sphere(f"Hay tuft.{k}.{j}", x - 0.5 + j * 0.5, 1.4, 0.36, 0.22, "straw", c, segments=7, rings=5, scale=(1.2, 1, 0.6))
        disc(f"Straw floor.{k}", x, 0, 0.0, 1.05, 1.5, 0.015, "straw", c, verts=14)
    box("Lintel", 0, -d / 2 + 0.1, h - 0.15, w + 0.1, 0.24, 0.24, "frame", c)
    for y in (-d / 2 + 0.05, d / 2 - 0.08):
        gable_wall(c, f"Gable.{y:.1f}", w, y, h, 2.2, 0.12, "wall_red")
    gable_roof(c, "Roof", w, d, h, 2.2)
    box("Sign", 0, -d / 2 - 0.1, h + 0.35, 2.2, 0.07, 0.45, "bench_top", c)
    box("Sign trim", 0, -d / 2 - 0.08, h + 0.31, 2.3, 0.05, 0.53, "frame", c)
    for s in (-1, 1):  # antlers over the sign
        limb(f"Big antler.{s}", (s * 0.15, -d / 2 - 0.15, h + 0.9), (s * 0.75, -d / 2 - 0.2, h + 1.45), 0.05, 0.03, "antler", c, verts=6)
        limb(f"Big tine.{s}", (s * 0.45, -d / 2 - 0.17, h + 1.15), (s * 0.4, -d / 2 - 0.3, h + 1.6), 0.035, 0.015, "antler", c, verts=6)
    string_lights(c, "Lights", -w / 2, w / 2, -d / 2 - 0.4, h, 0.4, 17)
    cyl("Trough", 2.6, -d / 2 - 0.65, 0.22, 0.26, 1.3, "X", "plank_c", c, verts=8)
    for k in range(5):
        cone(f"Carrot.{k}", 2.2 + k * 0.2, -d / 2 - 0.65, 0.5, 0.045, 0.0, 0.24, "carrot", c, verts=6, rot=(1.2, 0, k * 0.9))


def village_workshop(c):
    """The workshop from outside: east front with the courtyard doors' opening, log walls and the great snowy roof.
    Built around the room (x -14..14, y -6..7 in Blender axes); its origin is the room's. Walls stand just outside the
    room's own, so the game draws one or the other."""
    x0, x1, y0, y1, h = -14.75, 14.75, -6.75, 7.75, 4.3
    r = 0.19
    rows = int(h / (r * 1.9)) + 1
    # East front: logs either side of the doors (y 1 +- 1.5) and above them.
    door_y, dw, dh = 1.0, 1.55, 2.95
    for k in range(rows):
        z = r + k * r * 1.9
        m = "log" if k % 3 else "log_dark"
        out = 0.4 if k % 2 else 0
        if z < dh:
            a, b = y0 - out, door_y - dw
            cyl(f"East low.{k}", x1, (a + b) / 2, z, r, b - a, "Y", m, c)
            a, b = door_y + dw, y1 + out
            cyl(f"East high.{k}", x1, (a + b) / 2, z, r, b - a, "Y", m, c)
        else:
            cyl(f"East.{k}", x1, (y0 + y1) / 2, z, r, y1 - y0 + 2 * out, "Y", m, c)
        out = 0.4 - out
        for name, y in (("South", y0), ("North", y1)):
            cyl(f"{name}.{k}", 0, y, z, r, x1 - x0 + 2 * out, "X", m, c)
    # Glowing windows on the outside of the east front and the north side.
    for k, y in enumerate((5.0, -4.2)):
        lit_window(c, f"East window.{k}", x1 + r, y, 1.0, 2.0, 1.9, side=1)
    for k in range(6):
        x = -11 + k * 4.4
        box(f"North window.{k}", x, y1 + r + 0.02, 1.0, 1.9, 0.05, 1.9, "window_glow", c)
        box(f"North frame.{k}", x, y1 + r + 0.05, 1.9, 1.9, 0.04, 0.08, "frame", c)
        box(f"North frame v.{k}", x, y1 + r + 0.05, 1.0, 0.08, 0.04, 1.9, "frame", c)
    # The roof: ridge along X, the gable facing east.
    d = y1 - y0
    rise, over = 3.6, 0.9
    a = math.atan2(rise, d / 2)
    half = d / 2 + over
    slope = half / math.cos(a)
    cy = (y0 + y1) / 2
    for s in (-1, 1):
        y, z = cy + s * half / 2, h + rise - math.tan(a) * half / 2
        box(f"Roof.{s}", 0, y, z - 0.08, x1 - x0 + 2 * over, slope, 0.16, "log_dark", c, rot=(-s * a, 0, 0))
        box(f"Roof snow.{s}", 0, y, z + 0.06, x1 - x0 + 2 * over - 0.2, slope - 0.15, 0.26, "snow", c, rot=(-s * a, 0, 0))
        for k in range(9):
            yy = cy + s * (0.5 + k * (half - 0.7) / 8)
            zz = h + rise - math.tan(a) * abs(yy - cy) - 0.12
            cone(f"Icicle.{s}.{k}", x1 + over - 0.05, yy, zz - 0.18, 0.05, 0.0, 0.3 + 0.14 * (k % 3), "ice", c, verts=5, rot=(math.pi, 0, 0))
    n = 9
    for k in range(n):
        width = d * (1 - (k + 0.5) / n)
        box(f"Gable.{k}", x1 - 0.05, cy, h + k * rise / n, 0.2, width, rise / n + 0.01, "plank_b" if k % 2 else "plank_a", c)
    cyl("Clock face", x1 + 0.12, cy, h + 1.35, 0.75, 0.1, "X", "snow", c, verts=20)
    cyl("Clock rim", x1 + 0.08, cy, h + 1.35, 0.87, 0.1, "X", "gold", c, verts=20)
    box("Clock hand a", x1 + 0.2, cy, h + 1.35, 0.03, 0.07, 0.6, "ink", c)
    box("Clock hand b", x1 + 0.2, cy + 0.2, h + 1.32, 0.03, 0.42, 0.07, "ink", c)
    # A porch over the doors, with a garland.
    box("Porch", x1 + 0.75, door_y, 3.15, 1.7, 4.0, 0.12, "log_dark", c, rot=(0, 0.2, 0))
    box("Porch snow", x1 + 0.75, door_y, 3.27, 1.66, 3.96, 0.16, "snow", c, rot=(0, 0.2, 0))
    for s in (-1, 1):
        box(f"Porch post.{s}", x1 + 1.4, door_y + s * 1.85, 0, 0.18, 0.18, 3.0, "frame", c)
    for k in range(13):
        y = door_y - 1.9 + k * 3.8 / 12
        sphere(f"Porch pine.{k}", x1 + 1.5, y, 2.95 - 0.14 * math.sin(k * math.pi / 6) ** 2, 0.15, "pine", c, segments=7, rings=5)
        sphere(f"Porch bulb.{k}", x1 + 1.64, y, 2.88 - 0.14 * math.sin(k * math.pi / 6) ** 2, 0.055,
               ("bulb_yellow", "lamp_red", "lamp_green")[k % 3], c, segments=6, rings=4)
    chimney(c, -9.0, -1.0, 6.2, 2.6)
    # Snow banked against the walls.
    for k in range(10):
        y = y0 + 0.6 + k * (d - 1.2) / 9
        if abs(y - door_y) > 2.2:
            sphere(f"Bank.{k}", x1 + 0.35, y, 0, 0.75, "snow", c, segments=9, rings=5, scale=(0.9, 1.4, 0.5 + 0.12 * (k % 3)))


def village_big_tree(c):
    """The village tree, 8 m tall, bare: the village's lights and star are bought at the shop (big_tree_lights, big_tree_star)."""
    cyl("Trunk", 0, 0, 0.5, 0.32, 1.0, "Z", "log_dark", c, verts=10)
    for k in range(7):
        z = 0.9 + k * 0.98
        r = 2.6 * (1 - k / 7.6)
        cone(f"Bough.{k}", 0, 0, z + 0.65, r, r * 0.3, 1.35, "pine_dark" if k % 2 else "pine", c, verts=14, rot=(0, 0, k * 0.4))
        for j in range(8):
            a = j * TAU / 8 + k * 0.5
            sphere(f"Snow.{k}.{j}", math.cos(a) * r * 0.86, math.sin(a) * r * 0.86, z + 0.18, 0.2, "snow", c, segments=6, rings=4, scale=(1.3, 1.3, 0.45))
    cone("Tip", 0, 0, 7.9, 0.4, 0.0, 0.9, "pine", c, verts=10)
    torus("Pot", 0, 0, 0.12, 0.9, 0.22, "stone_c", c, segments=(16, 6))
    sphere("Pot snow", 0, 0, 0, 1.2, "snow", c, segments=14, rings=6, scale=(1, 1, 0.25))


def bough_radius(z):
    """How far out the big tree's branches reach at a height (see village_big_tree), so what hangs on it touches it."""
    best = 0.12
    for k in range(7):
        foot, r = 0.875 + k * 0.98, 2.6 * (1 - k / 7.6)
        if foot <= z <= foot + 1.35:
            best = max(best, r * (1 - 0.7 * (z - foot) / 1.35))
    return best


def village_tree_lights(c):
    """The big tree's string of bulbs, on its wire, and its baubles (same origin as village_big_tree). They sit on the branches."""
    n, last = 190, None
    for k in range(n):
        t = k / (n - 1)
        z, a = 1.0 + t * 6.75, t * TAU * 7
        r = bough_radius(z) + 0.035
        p = (math.cos(a) * r, math.sin(a) * r, z)
        if last:
            limb(f"Wire.{k}", last, p, 0.02, 0.02, "light_wire", c, verts=3)
        if k % 2 == 0:
            sphere(f"Bulb.{k}", math.cos(a) * (r + 0.05), math.sin(a) * (r + 0.05), z, 0.085,
                   ("bulb_yellow", "lamp_red", "bulb_blue", "lamp_green", "bulb_pink")[(k // 2) % 5], c, segments=6, rings=4)
        last = p
    for k in range(7):  # baubles hang from the tips of the branches, tier by tier
        foot, r = 0.875 + k * 0.98, 2.6 * (1 - k / 7.6)
        m = max(3, 7 - k)
        for j in range(m):
            a = j * TAU / m + k * 0.7
            x, y = math.cos(a) * r * 0.97, math.sin(a) * r * 0.97
            limb(f"Loop.{k}.{j}", (x, y, foot + 0.05), (x, y, foot - 0.08), 0.012, 0.012, "gold", c, verts=4)
            sphere(f"Bauble.{k}.{j}", x, y, foot - 0.2, 0.15, ("berry", "gold", "silver", "gift_a")[(j + k) % 4], c, segments=9, rings=6)


def village_tree_star(c):
    """The star for the top of the big tree (its base at the origin)."""
    for k in range(5):
        a = math.pi / 2 + k * TAU / 5
        for s in (-1, 1):
            cone(f"Point.{k}.{s}", math.cos(a) * 0.36, s * 0.04, 0.6 + math.sin(a) * 0.36, 0.2, 0.0, 0.55, "star_glow", c, verts=4,
                 rot=(0, math.pi / 2 - a, 0))
    sphere("Heart", 0, 0, 0.6, 0.24, "star_glow", c, segments=10, rings=6)
    cyl("Stem", 0, 0, 0.12, 0.04, 0.4, "Z", "gold", c, verts=6)


def village_arch(c):
    """A candy-cane arch over the lane, 5 m wide and 3.4 m high, with a gold star."""
    for s in (-1, 1):
        for k in range(8):
            cyl(f"Pole.{s}.{k}", s * 2.5, 0, 0.16 + k * 0.32, 0.13, 0.32, "Z", "berry" if k % 2 else "white", c, verts=10)
        sphere(f"Snow.{s}", s * 2.5, 0, 0, 0.5, "snow", c, segments=9, rings=5, scale=(1, 1, 0.45))
    n = 14
    for k in range(n):
        a0, a1 = math.pi * k / n, math.pi * (k + 1) / n
        limb(f"Arch.{k}", (math.cos(a0) * 2.5, 0, 2.55 + math.sin(a0) * 0.95), (math.cos(a1) * 2.5, 0, 2.55 + math.sin(a1) * 0.95),
             0.13, 0.13, "white" if k % 2 else "berry", c, verts=10)
        if k % 2:
            sphere(f"Bulb.{k}", math.cos(a0) * 2.64, 0, 2.55 + math.sin(a0) * 1.1, 0.07, "bulb_yellow", c, segments=6, rings=4)
    cone("Star", 0, -0.18, 3.5, 0.34, 0.0, 0.1, "star_glow", c, verts=5, rot=(math.pi / 2, 0, 0))


def village_snow_lantern(c):
    """A little pyramid of snowballs with a candle inside, 0.45 m."""
    for row, (n, r) in enumerate(((9, 0.27), (7, 0.2), (4, 0.11))):
        for k in range(n):
            a = k * TAU / n + row * 0.35
            sphere(f"Ball.{row}.{k}", math.cos(a) * r, math.sin(a) * r, 0.08 + row * 0.135, 0.083, "snow", c, segments=6, rings=5)
    sphere("Glow", 0, 0, 0.16, 0.12, "lamp_glow", c, segments=7, rings=5)


def village_ice_deer(c):
    """An ice sculpture of a rearing reindeer on a block, 2.4 m."""
    box("Block", 0, 0, 0, 1.1, 1.5, 0.45, "ice", c)
    box("Block snow", 0, 0, 0.45, 1.14, 1.54, 0.06, "snow", c)
    limb("Body", (0, 0.45, 0.95), (0, -0.2, 1.55), 0.25, 0.2, "ice", c, verts=10)
    limb("Neck", (0, -0.2, 1.55), (0, -0.42, 2.0), 0.14, 0.09, "ice", c)
    sphere("Head", 0, -0.55, 2.05, 0.12, "ice", c, segments=9, rings=6, scale=(0.85, 1.6, 0.9))
    for s in (-1, 1):
        limb(f"Back leg.{s}", (s * 0.13, 0.4, 0.95), (s * 0.15, 0.35, 0.48), 0.1, 0.05, "ice", c)
        limb(f"Front leg.{s}", (s * 0.12, -0.25, 1.45), (s * 0.13, -0.65, 1.3 + s * 0.12), 0.065, 0.03, "ice", c)
        limb(f"Antler.{s}", (s * 0.05, -0.48, 2.13), (s * 0.28, -0.38, 2.42), 0.025, 0.01, "ice", c, verts=5)
        limb(f"Tine.{s}", (s * 0.17, -0.43, 2.28), (s * 0.18, -0.6, 2.42), 0.018, 0.006, "ice", c, verts=5)


def village_carol_stand(c):
    """Where the carollers stand: a low stage with a music stand and lanterns, 2.6 m."""
    box("Stage", 0, 0, 0, 2.6, 1.5, 0.16, "plank_b", c)
    for k in range(6):
        box(f"Board.{k}", -1.08 + k * 0.43, 0, 0.16, 0.41, 1.48, 0.03, ("plank_a", "plank_c")[k % 2], c)
    cyl("Stand", 0, -0.62, 0.42, 0.02, 0.5, "Z", "iron", c, verts=6)
    box("Music", 0, -0.62, 0.64, 0.4, 0.04, 0.26, "white", c, rot=(0.4, 0, 0))
    for s in (-1, 1):
        box(f"Lamp.{s}", s * 1.18, -0.62, 0.19, 0.16, 0.16, 0.24, "lamp_glow", c)
        box(f"Lamp cap.{s}", s * 1.18, -0.62, 0.43, 0.2, 0.2, 0.05, "iron", c)


def village_light_string(c):
    """
    A string of coloured lights across the lane, 6 m between two candy-striped posts of its own, 2.5 m high: it hangs from hooks, so it
    needs no roof to hang from. Along X, standing on the ground at the origin.
    """
    top = 2.36
    for s in (-1, 1):
        for k in range(8):
            cyl(f"Post.{s}.{k}", s * 3.05, 0, 0.155 + k * 0.31, 0.055, 0.31, "Z", "berry" if k % 2 else "white", c, verts=9)
        cyl(f"Foot.{s}", s * 3.05, 0, -0.25, 0.055, 0.5, "Z", "white", c, verts=9)  # reaches down to uneven ground
        sphere(f"Knob.{s}", s * 3.05, 0, 2.53, 0.085, "gold", c, segments=9, rings=6)
        sphere(f"Heap.{s}", s * 3.05, 0, 0, 0.3, "snow", c, segments=9, rings=5, scale=(1, 1, 0.45))
        limb(f"Arm.{s}", (s * 3.05, 0, top + 0.06), (s * 2.9, 0, top + 0.06), 0.016, 0.016, "iron", c, verts=5)
        torus(f"Ring.{s}", s * 2.88, 0, top + 0.03, 0.028, 0.009, "iron", c, rot=(math.pi / 2, 0, 0), segments=(8, 4))
        for d in (-1, 1):
            box(f"Bow.{s}.{d}", s * 3.05 + d * 0.07, -0.06, 2.24, 0.12, 0.04, 0.08, "pine", c, rot=(0, d * 0.35, 0))
    n = 17
    at = [(-2.88 + 5.76 * k / (n - 1), 0, top - 0.52 * 4 * (k / (n - 1)) * (1 - k / (n - 1))) for k in range(n)]
    for k in range(n):
        if k < n - 1:
            limb(f"Wire.{k}", at[k], at[k + 1], 0.012, 0.012, "ink", c, verts=4)
        if 0 < k < n - 1:
            cyl(f"Cap.{k}", at[k][0], 0, at[k][2] - 0.025, 0.022, 0.05, "Z", "iron", c, verts=6)
            sphere(f"Bulb.{k}", at[k][0], 0, at[k][2] - 0.1, 0.07, ("bulb_yellow", "lamp_red", "bulb_blue", "lamp_green")[k % 4], c, segments=7, rings=5)


# ================================================================ the tavern, inside

TAVERN_W, TAVERN_D, TAVERN_H = 11.0, 8.0, 3.2


def tavern_room(c):
    """The Tipsy Reindeer's taproom, 11 x 8: x -5.5..5.5, back wall (hearth and bar) at y 4, the door at y -4."""
    w, d, h = TAVERN_W, TAVERN_D, TAVERN_H
    rng = random.Random(4)
    box("Floor base", 0, 0, -0.05, w, d, 0.03, "floor_gap", c)
    y = -d / 2 + 0.16
    row = 0
    while y < d / 2:
        x = -w / 2
        while x < w / 2 - 0.05:
            length = min(rng.uniform(1.6, 3.2), w / 2 - x)
            box(f"Plank.{row}.{x:.2f}", x + length / 2, y, -0.02, length - 0.012, 0.3, 0.02, rng.choice(("plank_a", "plank_b", "plank_c")), c)
            x += length
        y += 0.32
        row += 1
    for name, x, yy, ww, dd in (("Back", 0, d / 2 + 0.1, w + 0.4, 0.2), ("Front", 0, -d / 2 - 0.1, w + 0.4, 0.2),
                                ("Left", -w / 2 - 0.1, 0, 0.2, d), ("Right", w / 2 + 0.1, 0, 0.2, d)):
        box(f"{name} plaster", x, yy, 0, ww, dd, h, "wall_cream", c)
        box(f"{name} panel", x * 0.985, yy * 0.98, 0, ww if ww > 1 else 0.12, dd if dd > 1 else 0.12, 1.1, "plank_b", c)
        box(f"{name} rail", x * 0.98, yy * 0.975, 1.1, ww if ww > 1 else 0.16, dd if dd > 1 else 0.16, 0.09, "frame", c)
    for k in range(6):
        x = -w / 2 + 0.1 + k * (w - 0.2) / 5
        for s in (-1, 1):
            box(f"Wall post.{k}.{s}", x, s * (d / 2 - 0.04), 1.1, 0.16, 0.1, h - 1.1, "frame", c)
        box(f"Ceiling beam.{k}", x, 0, h - 0.24, 0.22, d, 0.24, "beam", c)
    box("Ceiling", 0, 0, h, w + 0.4, d + 0.4, 0.08, "ceiling", c)
    # The hearth, left of the back wall.
    hx = -3.4
    box("Hearth body", hx, d / 2 - 0.42, 0, 2.3, 0.84, h, "stone_b", c)
    z, r = 0.0, 0
    while z < h - 0.15:
        hh = rng.uniform(0.22, 0.32)
        x = hx - 1.15 + (0.12 if r % 2 else 0)
        while x < hx + 1.12:
            sw = min(rng.uniform(0.3, 0.5), hx + 1.15 - x)
            box(f"Hearth stone.{r}.{x:.2f}", x + sw / 2, d / 2 - 0.87, z, sw - 0.03, 0.08, hh - 0.03, rng.choice(("stone_a", "stone_b", "stone_c")), c)
            x += sw
        z += hh
        r += 1
    box("Firebox", hx, d / 2 - 0.93, 0, 1.2, 0.06, 0.95, "soot", c)
    for k, x in enumerate((-0.15, 0.12)):
        cyl(f"Fire log.{k}", hx + x, d / 2 - 1.08 - k * 0.08, 0.1, 0.075, 0.8, "X", "log_dark", c)
    for k, (x, hh) in enumerate(((-0.28, 0.42), (-0.05, 0.62), (0.2, 0.5), (0.36, 0.34))):
        cone(f"Flame.{k}", hx + x, d / 2 - 1.08, 0.14 + hh / 2, 0.12, 0, hh, "flame", c, verts=6)
        cone(f"Flame core.{k}", hx + x, d / 2 - 1.12, 0.12 + hh * 0.3, 0.065, 0, hh * 0.6, "flame_core", c, verts=6)
    box("Mantel", hx, d / 2 - 1.0, 1.32, 2.6, 0.32, 0.13, "beam", c)
    for k in range(5):
        x = hx - 0.95 + k * 0.48
        box(f"Stocking.{k}", x, d / 2 - 1.14, 0.92, 0.17, 0.06, 0.36, ("berry", "pine", "gold", "berry", "gift_a")[k], c)
        box(f"Cuff.{k}", x, d / 2 - 1.14, 1.22, 0.19, 0.07, 0.08, "snow", c)
    sphere("Trophy", hx, d / 2 - 0.95, 2.1, 0.2, "deer", c, segments=10, rings=7, scale=(0.9, 1.1, 1.1))  # a carved reindeer head
    sphere("Trophy nose", hx, d / 2 - 1.18, 2.04, 0.07, "lamp_red", c, segments=8, rings=5)
    for s in (-1, 1):
        limb(f"Trophy antler.{s}", (hx + s * 0.1, d / 2 - 0.95, 2.26), (hx + s * 0.45, d / 2 - 0.95, 2.7), 0.03, 0.018, "antler", c, verts=5)
        limb(f"Trophy tine.{s}", (hx + s * 0.28, d / 2 - 0.95, 2.48), (hx + s * 0.2, d / 2 - 1.05, 2.75), 0.022, 0.012, "antler", c, verts=5)
    # The bar along the back right, with barrels behind it.
    bx0, bx1, by = -0.6, 5.2, d / 2 - 1.75
    box("Bar", (bx0 + bx1) / 2, by, 0, bx1 - bx0, 0.55, 0.78, "plank_a", c)
    for k in range(9):
        box(f"Bar panel.{k}", bx0 + 0.35 + k * 0.64, by - 0.285, 0.08, 0.5, 0.03, 0.6, "plank_c", c)
    box("Bar top", (bx0 + bx1) / 2, by - 0.04, 0.78, bx1 - bx0 + 0.16, 0.78, 0.07, "bench_top", c)
    cyl("Foot rail", (bx0 + bx1) / 2, by - 0.42, 0.14, 0.025, bx1 - bx0, "X", "gold", c, verts=6)
    for k in range(4):
        x = 0.35 + k * 1.35
        cyl(f"Cask.{k}", x, d / 2 - 0.42, 1.55, 0.42, 0.75, "Y", "log", c, verts=16)
        for yy in (-0.68, -0.18):
            cyl(f"Cask hoop.{k}.{yy}", x, d / 2 + yy, 1.55, 0.435, 0.05, "Y", "gold", c, verts=16)
        cyl(f"Cask head.{k}", x, d / 2 - 0.8, 1.55, 0.36, 0.03, "Y", "lamp_glow" if k == 1 else "plank_c", c, verts=16)
        cyl(f"Cask tap.{k}", x, d / 2 - 0.88, 1.33, 0.025, 0.16, "Y", "gold", c, verts=6)
        box(f"Cask rest.{k}", x, d / 2 - 0.42, 1.02, 0.7, 0.75, 0.12, "beam", c)
        box(f"Cask plate.{k}", x, d / 2 - 0.83, 1.56, 0.42, 0.02, 0.13, "ink", c)
    box("Back counter", 2.4, d / 2 - 0.3, 0, 5.4, 0.55, 1.0, "plank_b", c)
    for k in range(9):  # bottles and mugs over the casks
        cyl(f"Bottle.{k}", 0.0 + k * 0.58, d / 2 - 0.16, 2.42, 0.055, 0.28, "Z", ("jar", "berry", "pine", "gold")[k % 4], c, verts=8)
    box("Bottle shelf", 2.4, d / 2 - 0.17, 2.22, 5.3, 0.3, 0.05, "beam", c)
    # The counter bell and its card.
    cone("Counter bell", 0.0, by - 0.2, 0.9, 0.09, 0.03, 0.1, "gold", c, verts=12)
    sphere("Bell button", 0.0, by - 0.2, 0.965, 0.018, "gold", c, segments=6, rings=4)
    box("Bell card", 0.28, by - 0.22, 0.85, 0.3, 0.02, 0.16, "white", c, rot=(-0.3, 0, 0))
    for k in range(4):
        x = 1.0 + k * 1.05
        cyl(f"Bar mug.{k}", x + 0.45, by - 0.12, 0.92, 0.06, 0.13, "Z", ("berry", "pine", "gold", "snow")[k], c, verts=9)
    # Notice board on the right wall.
    box("Board", w / 2 - 0.05, -0.6, 1.05, 0.06, 2.2, 1.25, "burlap", c)
    box("Board frame", w / 2 - 0.02, -0.6, 1.0, 0.06, 2.34, 1.36, "frame", c)
    for k, (yy, z, m) in enumerate(((-1.35, 1.75, "white"), (-0.75, 1.72, "crate_light"), (-0.1, 1.78, "white"), (-1.2, 1.2, "gift_b"),
                                   (-0.45, 1.18, "white"), (0.2, 1.22, "crate_light"))):
        box(f"Notice.{k}", w / 2 - 0.09, yy, z, 0.012, 0.44, 0.42, m, c, rot=((k % 3 - 1) * 0.06, 0, 0))
        sphere(f"Pin.{k}", w / 2 - 0.1, yy, z + 0.39, 0.02, "berry", c, segments=5, rings=4)
    # Windows (glowing blue from the snow outside) and the door.
    for x in (-3.2, 3.2):
        box(f"Window.{x}", x, -d / 2 + 0.02, 1.25, 1.5, 0.04, 1.2, "ice", c)
        for dx in (-0.38, 0, 0.38):
            box(f"Window v.{x}.{dx}", x + dx, -d / 2 + 0.05, 1.25, 0.05, 0.05, 1.2, "frame", c)
        box(f"Window h.{x}", x, -d / 2 + 0.05, 1.82, 1.5, 0.05, 0.05, "frame", c)
        box(f"Window rim.{x}", x, -d / 2 + 0.04, 1.17, 1.74, 0.14, 0.09, "frame", c)
        box(f"Window head.{x}", x, -d / 2 + 0.04, 2.42, 1.74, 0.12, 0.1, "frame", c)
    box("Door", 0, -d / 2 + 0.04, 0, 1.15, 0.09, 2.0, "wall_green", c)
    for s in (-1, 1):
        box(f"Door jamb.{s}", s * 0.66, -d / 2 + 0.05, 0, 0.16, 0.14, 2.08, "frame", c)
    box("Door head", 0, -d / 2 + 0.05, 2.04, 1.5, 0.16, 0.16, "frame", c)
    disc("Door mat", 0, -d / 2 + 0.75, 0, 0.7, 0.42, 0.015, "rug_a", c)
    # A long garland with lights around the room.
    for k in range(40):
        x = -w / 2 + 0.2 + k * (w - 0.4) / 39
        dip = 0.12 * abs(math.sin(k * math.pi / 8))
        for s in (-1, 1):
            if s > 0 and -4.7 < x < -2.1:
                continue
            sphere(f"Garland.{k}.{s}", x, s * (d / 2 - 0.12), 2.86 - dip, 0.1, "pine", c, segments=6, rings=4, scale=(1.6, 0.8, 0.8))
            if k % 2:
                sphere(f"Fairy.{k}.{s}", x, s * (d / 2 - 0.22), 2.8 - dip, 0.035, ("bulb_yellow", "lamp_red", "lamp_green")[k % 3], c, segments=5, rings=4)
    tavern_details.room(c)


def tavern_table(c):
    """A round table on a barrel with two mugs and a candle, 1.1 m across, top at 0.62."""
    cyl("Barrel", 0, 0, 0.28, 0.27, 0.56, "Z", "log", c, verts=12)
    for z in (0.12, 0.46):
        cyl(f"Hoop.{z}", 0, 0, z, 0.285, 0.05, "Z", "iron", c, verts=12)
    cyl("Top", 0, 0, 0.59, 0.55, 0.06, "Z", "bench_top", c, verts=18)
    cyl("Candle", 0, 0, 0.68, 0.035, 0.12, "Z", "snow", c, verts=8)
    cone("Flame", 0, 0, 0.77, 0.018, 0, 0.07, "flame_core", c, verts=5)
    disc("Holly", 0, 0, 0.62, 0.12, 0.12, 0.015, "pine", c, verts=8)
    for k in range(3):
        a = k * TAU / 3
        sphere(f"Berry.{k}", math.cos(a) * 0.09, math.sin(a) * 0.09, 0.645, 0.022, "berry", c, segments=5, rings=4)
    for k, a in enumerate((0.6, 3.6)):
        cyl(f"Mug.{k}", math.cos(a) * 0.36, math.sin(a) * 0.36, 0.69, 0.055, 0.13, "Z", ("gold", "berry")[k], c, verts=9)
        sphere(f"Foam.{k}", math.cos(a) * 0.36, math.sin(a) * 0.36, 0.755, 0.05, "snow", c, segments=7, rings=4, scale=(1, 1, 0.6))


def tavern_stool(c):
    """A stool, seat at 0.34 m."""
    cyl("Seat", 0, 0, 0.32, 0.19, 0.05, "Z", "berry", c, verts=14)
    cyl("Rim", 0, 0, 0.29, 0.2, 0.03, "Z", "log_dark", c, verts=14)
    for k in range(3):
        a = k * TAU / 3
        limb(f"Leg.{k}", (math.cos(a) * 0.17, math.sin(a) * 0.17, 0), (math.cos(a) * 0.1, math.sin(a) * 0.1, 0.3), 0.025, 0.022, "log", c, verts=6)


MODELS = {
    # name: (builder, solid, wall_mounted, parts that float (an attachment))
    "prop_window_arched": (prop_window_arched, False, True), "prop_double_door": (prop_double_door, False, True),
    "door_leaf": (door_leaf, True, False), "station_tray": (station_tray, True, False),
    "prop_ribbon_rack": (prop_ribbon_rack, True, False), "prop_furnace_nook": (prop_furnace_nook, False, True),
    "prop_kit_shelves": (prop_kit_shelves, True, False),
    "yard_lamp": (yard_lamp, True, False), "yard_fence": (yard_fence, True, False), "yard_bell": (yard_bell, True, False),
    "yard_advent": (yard_advent, True, False), "yard_cocoa_stand": (yard_cocoa_stand, True, False), "yard_mug": (yard_mug, False, False),
    "yard_moustache": (yard_moustache, False, True), "elf_scarf": (elf_scarf, False, True),
    "elf_vest_runner": (elf_vest("gift_a", "bag"), False, True), "elf_vest_ribbon": (elf_vest("berry", "spool"), False, True),
    "elf_vest_stocker": (elf_vest("gold", "lamp"), False, True),
    "yard_sled": (yard_sled, True, False), "yard_sled_gate": (yard_sled_gate, True, False), "yard_ramp": (yard_ramp, True, False),
    "yard_sled_hut": (yard_sled_hut, True, False), "yard_sled_sign": (yard_sled_sign, True, False), "yard_token": (yard_token, False, True),
    "yard_candy_ring": (yard_candy_ring, False, True), "yard_target_elf": (yard_target_elf, False, False),
    "yard_target_deer": (yard_target_deer, False, False), "yard_range": (yard_range, True, False),
    "yard_snowball": (yard_snowball, False, False), "yard_snowman_face": (yard_snowman_face, False, True),
    "yard_hat_top": (yard_snowman_hat("top"), False, True), "yard_hat_santa": (yard_snowman_hat("santa"), False, True),
    "yard_hat_bucket": (yard_snowman_hat("bucket"), False, True),
    "yard_reindeer": (yard_reindeer, True, False), "yard_deer_shape": (yard_deer_shape, False, False),
    "yard_sleigh_shape": (yard_sleigh_shape, False, False), "yard_sleigh": (yard_sleigh, True, False),
    "village_tavern": (village_tavern, True, False), "village_hat_shop": (village_hat_shop, True, False),
    "village_post_office": (village_post_office, True, False), "village_stable": (village_stable, True, False),
    "village_workshop": (village_workshop, True, False), "village_big_tree": (village_big_tree, True, False),
    "village_tree_lights": (village_tree_lights, False, True), "village_tree_star": (village_tree_star, False, True),
    "village_arch": (village_arch, False, False), "village_snow_lantern": (village_snow_lantern, True, False),
    "village_ice_deer": (village_ice_deer, True, False), "village_carol_stand": (village_carol_stand, True, False),
    "village_light_string": (village_light_string, False, True),
    "tavern_room": (tavern_room, True, False), "tavern_table": (tavern_table, True, False), "tavern_stool": (tavern_stool, True, False),
    "elf_accordion": (tavern_details.elf_accordion, False, True), "elf_drum": (tavern_details.elf_drum, False, True),
    "elf_fiddle": (tavern_details.elf_fiddle, False, True),
}


def main():
    argv = sys.argv[sys.argv.index("--") + 1:]
    out_dir = os.path.abspath(argv[0])
    for name in argv[1:] or list(MODELS):
        if name not in MODELS:
            print(f"ERROR unknown model '{name}'")
            continue
        builder, solid, wall = MODELS[name]
        col = new_file(name)
        builder(col)
        col["solid"] = solid
        bpy.context.scene["wall_mounted"] = wall
        save(os.path.join(out_dir, name + ".blend"))
        print(f"RESULT built {name} ({len(col.objects)} parts)")


if __name__ == "__main__":
    try:
        main()
    except Exception as ex:
        import traceback
        traceback.print_exc()
        print(f"ERROR {ex}")
        sys.exit(1)
