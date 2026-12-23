"""
Builds the .blend files for Elf Row, Santa's house, the Reindeer Quarters, the town's decorations and the yeti (town_decor.py).

    blender --background --factory-startup --python make_northpole_models.py -- <output folder> [model names...]

Same rules as make_models.py. Re-running OVERWRITES the files it builds; pass model names once you've edited any by hand.
"""
import math
import os
import random
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from helpers import box, cone, cyl, disc, new_file, save, sphere, torus  # noqa: E402
from make_models import limb  # noqa: E402
from make_winter_models import chimney, gable_roof, gable_wall, house_door, lit_window, string_lights, timbered  # noqa: E402

import bpy  # noqa: E402
import fancy_arches  # noqa: E402
import furniture  # noqa: E402
import room_decor  # noqa: E402
import town_decor  # noqa: E402

TAU = math.pi * 2
BULBS = ("bulb_yellow", "lamp_red", "bulb_blue", "lamp_green")


def garland(c, name, p0, p1, sag=0.25, n=None, r=0.13, lights=True):
    """A pine garland with berries and lights, hanging between two points."""
    length = math.dist(p0, p1)
    n = n or max(4, int(length / 0.24))
    for k in range(n + 1):
        t = k / n
        x, y, z = (a + (b - a) * t for a, b in zip(p0, p1))
        z -= sag * 4 * t * (1 - t)
        sphere(f"{name}.{k}", x, y, z, r, "pine" if k % 3 else "pine_dark", c, segments=6, rings=4, scale=(1.25, 1, 1))
        if lights and k % 2 == 0:
            sphere(f"{name} light.{k}", x, y - r * 0.95, z - 0.03, r * 0.36, BULBS[(k // 2) % 4], c, segments=5, rings=4)
        elif k % 4 == 1:
            sphere(f"{name} berry.{k}", x + 0.04, y - r * 0.9, z + 0.03, r * 0.3, "berry", c, segments=5, rings=4)


def bow(c, name, x, y, z, s=1.0, mat="berry"):
    for d in (-1, 1):
        box(f"{name} loop.{d}", x + d * 0.17 * s, y, z - 0.09 * s, 0.3 * s, 0.09 * s, 0.2 * s, mat, c, rot=(0, d * 0.35, 0))
        box(f"{name} tail.{d}", x + d * 0.1 * s, y, z - 0.44 * s, 0.11 * s, 0.05 * s, 0.4 * s, mat, c, rot=(0, d * -0.22, 0))
    sphere(f"{name} knot", x, y - 0.03 * s, z, 0.09 * s, mat, c, segments=7, rings=5)


def wreath(c, name, x, y, z, r):
    torus(f"{name} ring", x, y, z, r, r * 0.28, "pine", c, rot=(math.pi / 2, 0, 0), segments=(18, 7))
    for k in range(10):
        a = k * TAU / 10
        sphere(f"{name} dot.{k}", x + math.cos(a) * r, y - r * 0.27, z + math.sin(a) * r, r * 0.1, ("berry", "gold")[k % 2], c, segments=6, rings=4)
    bow(c, name + " bow", x, y - r * 0.32, z - r, r * 1.3)


def candy_post(c, name, x, y, z0, z1, r=0.14):
    n = max(3, int((z1 - z0) / 0.3))
    h = (z1 - z0) / n
    for k in range(n):
        cyl(f"{name}.{k}", x, y, z0 + h * (k + 0.5), r, h, "Z", "berry" if k % 2 else "white", c, verts=10)
    box(f"{name} cap", x, y, z1 - 0.1, r * 3, r * 3, 0.12, "frame", c)
    box(f"{name} base", x, y, z0, r * 3, r * 3, 0.14, "frame", c)


# ================================================================ Santa's house

def village_santa_house(c):
    """
    Santa's own house: a two-storey A-frame in the middle, a wing on either side, and a deep porch right across the front with
    candy-cane posts and garlands. 24 m wide, 11 deep, 11.5 high. Everything is Santa's size: the doors are 2.9 m. Front -Y.
    """
    rng = random.Random(25)
    hw, top, fy, by = 5.2, 11.0, -4.6, 4.6  # the A-frame: half its width, its height, front and back
    lean = math.atan2(hw, top)
    slope = math.hypot(hw, top) + 0.9

    # --- the A-frame's front and back walls, board by board, with the great window let into the front
    n = 26
    for k in range(n):
        z = 0.35 + k * (top - 0.8) / n
        h = (top - 0.8) / n
        half = hw * (1 - (z + h) / top) - 0.05
        if half < 0.12:
            continue
        m = ("log", "log", "log_dark")[k % 3]
        box(f"Back board.{k}", 0, by, z, half * 2, 0.2, h - 0.015, m, c)
        win = 4.35 <= z <= 8.6
        door = z < 3.3
        gap = 1.18 if door else max(0, min(half - 0.45, 2.3)) if win else 0
        if gap > 0:
            for s in (-1, 1):
                w = half - gap
                if w > 0.05:
                    box(f"Front board.{k}.{s}", s * (gap + w / 2), fy, z, w, 0.22, h - 0.015, m, c)
        else:
            box(f"Front board.{k}", 0, fy, z, half * 2, 0.22, h - 0.015, m, c)
        if win and gap > 0:
            box(f"Great window.{k}", 0, fy + 0.02, z, gap * 2, 0.06, h + 0.002, "window_glow", c)
    for x in (-1.5, -0.75, 0, 0.75, 1.5):  # its bars
        hgt = min(8.7, (1 - (abs(x) + 0.45) / hw) * top) - 4.3
        box(f"Great bar.{x}", x, fy - 0.06, 4.3, 0.09, 0.12, hgt, "frame", c)
    for z in (4.26, 5.7, 7.1):
        w = min(2.3, hw * (1 - z / top) - 0.45) * 2 + 0.2
        box(f"Great rail.{z}", 0, fy - 0.07, z, w, 0.13, 0.11, "frame", c)
    # --- the steep roof, reaching almost to the ground, thick with snow
    for s in (-1, 1):
        cx, cz = s * (hw / 2 + 0.12), top / 2 + 0.12
        box(f"A roof.{s}", cx, 0, cz - slope / 2, 0.24, by - fy + 1.7, slope, "log_dark", c, rot=(0, -s * lean, 0))
        box(f"A snow.{s}", cx + s * 0.2, 0, cz - slope / 2 + 0.25, 0.2, by - fy + 1.5, slope - 0.5, "snow", c, rot=(0, -s * lean, 0))
        box(f"A edge.{s}", cx - s * 0.02, fy - 0.86, cz - slope / 2, 0.34, 0.14, slope, "berry", c, rot=(0, -s * lean, 0))
        for k in range(20):  # lights all the way up the edge
            t = (k + 0.5) / 20
            sphere(f"Edge bulb.{s}.{k}", s * (hw * (1 - t) + 0.28), fy - 0.98, top * t + 0.15, 0.09, BULBS[k % 4], c, segments=6, rings=4)
        for k in range(8):
            t = 0.12 + k * 0.1
            cone(f"A icicle.{s}.{k}", s * (hw * (1 - t) - 0.05), fy - 0.86, top * t - 0.28, 0.05, 0, 0.45 + 0.2 * (k % 3), "ice", c, verts=5, rot=(math.pi, 0, 0))
    sphere("Ridge snow", 0, 0, top + 0.32, 0.36, "snow", c, segments=10, rings=6, scale=(1, 14, 0.8))
    # a gold star at the peak and a balcony under the great window
    for k in range(5):
        a = math.pi / 2 + k * TAU / 5
        cone(f"Star.{k}", math.cos(a) * 0.42, fy - 1.0, top - 0.75 + math.sin(a) * 0.42, 0.24, 0, 0.7, "star_glow", c, verts=4, rot=(0, math.pi / 2 - a, 0))
    sphere("Star heart", 0, fy - 1.0, top - 0.75, 0.28, "star_glow", c, segments=10, rings=6)

    # --- the wings
    for s in (-1, 1):
        x0, x1 = 3.4, 11.6
        cx, w = s * (x0 + x1) / 2, x1 - x0
        d, h, rise = 7.4, 3.3, 2.7
        box(f"Wing walls.{s}", cx, 0.6, 0, w, d, h, "wall_red", c)
        box(f"Wing plinth.{s}", cx, 0.6, 0, w + 0.12, d + 0.12, 0.5, "stone_b", c)
        for k in range(26):
            box(f"Wing stone.{s}.{k}", cx - w / 2 + (k % 13 + 0.5) * w / 13, 0.6 - d / 2 - 0.08, 0.02 + (k // 13) * 0.24, w / 13 - 0.04, 0.06, 0.2,
                rng.choice(("stone_a", "stone_c")), c)
        for x in (s * (x1 - 0.1), s * 7.2):
            box(f"Wing post.{s}.{x}", x, 0.6 - d / 2 - 0.03, 0, 0.24, 0.16, h, "frame", c)
        box(f"Wing beam.{s}", cx, 0.6 - d / 2 - 0.03, h - 0.2, w, 0.16, 0.24, "frame", c)
        # roof with its ridge along X
        a = math.atan2(rise, d / 2)
        half = d / 2 + 0.5
        sl = half / math.cos(a)
        for t in (-1, 1):
            y, z = 0.6 + t * half / 2, h + rise - math.tan(a) * half / 2
            box(f"Wing roof.{s}.{t}", cx + s * 0.25, y, z - 0.08, w + 0.7, sl, 0.15, "log_dark", c, rot=(-t * a, 0, 0))
            box(f"Wing snow.{s}.{t}", cx + s * 0.22, y, z + 0.06, w + 0.6, sl - 0.15, 0.24, "snow", c, rot=(-t * a, 0, 0))
        for k in range(7):  # gable end
            width = d * (1 - (k + 0.5) / 7)
            box(f"Wing gable.{s}.{k}", s * (x1 - 0.08), 0.6, h + k * rise / 7, 0.18, width, rise / 7 + 0.01, "wall_red", c)
        lit_window(c, f"Wing end.{s}", s * x1, 0.6, 1.1, 1.8, 1.5, side=s)
        # a dormer with a window in the roof
        dx = s * 7.7
        box(f"Dormer.{s}", dx, -1.55, h + 0.55, 1.9, 2.2, 1.45, "wall_cream", c)
        lit_window(c, f"Dormer window.{s}", dx, -2.66, h + 0.85, 0.95, 0.9)
        for t in (-1, 1):
            box(f"Dormer roof.{s}.{t}", dx + t * 0.6, -1.6, h + 2.18, 1.5, 2.8, 0.1, "log_dark", c, rot=(0, t * 0.6, 0))
            box(f"Dormer snow.{s}.{t}", dx + t * 0.6, -1.6, h + 2.27, 1.42, 2.7, 0.16, "snow", c, rot=(0, t * 0.6, 0))
        for x in (5.6, 9.4):  # ground-floor windows
            lit_window(c, f"Wing window.{s}.{x}", s * x, 0.6 - d / 2 - 0.02, 1.15, 1.25, 1.45)

    # --- the porch: a deck, steps, candy-cane posts, a snowy roof, and garlands swagged from post to post
    py0, py1 = -7.3, fy
    box("Deck", 0, (py0 + py1) / 2, 0, 23.4, py1 - py0, 0.34, "plank_b", c)
    for k in range(39):
        box(f"Deck board.{k}", -11.4 + k * 0.6, (py0 + py1) / 2, 0.34, 0.57, py1 - py0, 0.03, ("plank_a", "plank_c", "plank_b")[k % 3], c)
    for k in range(2):
        box(f"Step.{k}", 0, py0 - 0.25 - k * 0.42, 0, 4.2, 0.45, 0.24 - k * 0.12, "stone_c", c)
    posts = [-11.4, -8.4, -5.4, -2.4, 2.4, 5.4, 8.4, 11.4]
    for k, x in enumerate(posts):
        candy_post(c, f"Porch post.{k}", x, py0 + 0.2, 0.34, 3.15)
    box("Porch beam", 0, py0 + 0.2, 3.12, 23.4, 0.24, 0.24, "frame", c)
    for s in (-1, 1):
        box(f"Porch roof.{s}", s * 7.2, (py0 + py1) / 2 - 0.05, 3.62, 9.4, 3.35, 0.14, "log_dark", c, rot=(0.24, 0, 0))
        box(f"Porch snow.{s}", s * 7.2, (py0 + py1) / 2 - 0.05, 3.76, 9.3, 3.2, 0.22, "snow", c, rot=(0.24, 0, 0))
        for k in range(14):
            cone(f"Porch icicle.{s}.{k}", s * (2.9 + k * 0.67), py0 - 0.12, 3.05 - 0.05 * (k % 3), 0.04, 0, 0.26 + 0.12 * (k % 3), "ice", c, verts=5, rot=(math.pi, 0, 0))
        # railing between the posts
        for a0, a1 in ((2.4, 5.4), (5.4, 8.4), (8.4, 11.4)):
            mid = s * (a0 + a1) / 2
            box(f"Rail.{s}.{a0}", mid, py0 + 0.2, 1.12, 3.0, 0.1, 0.09, "white", c)
            for k in range(8):
                box(f"Baluster.{s}.{a0}.{k}", s * (a0 + 0.32 + k * 0.34), py0 + 0.2, 0.36, 0.07, 0.07, 0.78, "white" if k % 2 else "berry", c)
            garland(c, f"Rail garland.{s}.{a0}", (s * a0, py0 + 0.1, 1.2), (s * a1, py0 + 0.1, 1.2), 0.16, r=0.1)
            garland(c, f"Porch garland.{s}.{a0}", (s * a0, py0 + 0.05, 3.1), (s * a1, py0 + 0.05, 3.1), 0.42)
            bow(c, f"Porch bow.{s}.{a0}", s * a1, py0 - 0.02, 3.0, 0.9)
    # the entrance gable over the steps
    for s in (-1, 1):
        box(f"Entry roof.{s}", s * 1.45, py0 + 1.2, 4.12, 3.5, 3.2, 0.14, "log_dark", c, rot=(0, s * 0.6, 0))
        box(f"Entry snow.{s}", s * 1.45, py0 + 1.2, 4.25, 3.4, 3.1, 0.2, "snow", c, rot=(0, s * 0.6, 0))
        garland(c, f"Entry garland.{s}", (s * 2.9, py0 - 0.5, 3.2), (0, py0 - 0.5, 5.05), 0.0, r=0.14)
    gable_wall(c, "Entry gable", 5.0, py0 + 0.15, 3.35, 1.6, 0.14, "wall_green")
    cyl("Crest", 0, py0 + 0.02, 4.0, 0.52, 0.08, "Y", "gold", c, verts=20)
    cyl("Crest face", 0, py0 - 0.03, 4.0, 0.43, 0.08, "Y", "berry", c, verts=20)
    for k, (x, z, w, h) in enumerate(((-0.14, 4.18, 0.2, 0.05), (-0.22, 4.08, 0.05, 0.14), (-0.14, 3.98, 0.2, 0.05), (-0.06, 3.88, 0.05, 0.14), (-0.14, 3.8, 0.2, 0.05),
                                      (0.17, 4.18, 0.2, 0.05), (0.09, 3.84, 0.05, 0.36), (0.17, 3.8, 0.2, 0.05))):  # "S C"
        box(f"Crest letter.{k}", x, py0 - 0.09, z, w, 0.04, h, "gold", c)
    # the great doors
    for s in (-1, 1):
        for k in range(3):
            box(f"Door plank.{s}.{k}", s * (0.2 + k * 0.34), fy - 0.06, 0.36, 0.33, 0.12, 2.85, "wall_green", c)
        box(f"Door pane.{s}", s * 0.54, fy - 0.14, 1.9, 0.6, 0.04, 0.95, "window_glow", c)
        box(f"Door bar.{s}", s * 0.54, fy - 0.17, 2.34, 0.6, 0.04, 0.06, "frame", c)
        for z in (0.6, 1.55, 2.98):
            box(f"Door strap.{s}.{z}", s * 0.6, fy - 0.15, z, 0.85, 0.03, 0.08, "gold", c)
        torus(f"Door ring.{s}", s * 0.16, fy - 0.19, 1.5, 0.1, 0.02, "gold", c, rot=(math.pi / 2, 0, 0), segments=(12, 5))
        box(f"Door jamb.{s}", s * 1.2, fy - 0.08, 0.34, 0.22, 0.3, 3.05, "frame", c)
        box(f"Porch lantern.{s}", s * 1.75, fy - 0.4, 2.0, 0.3, 0.3, 0.45, "lamp_glow", c)
        box(f"Porch lantern cap.{s}", s * 1.75, fy - 0.4, 2.45, 0.4, 0.4, 0.08, "iron", c)
        box(f"Porch lantern arm.{s}", s * 1.75, fy - 0.2, 2.53, 0.06, 0.45, 0.06, "iron", c)
    box("Door head", 0, fy - 0.08, 3.25, 2.7, 0.3, 0.2, "frame", c)
    wreath(c, "Door wreath", 0, fy - 0.26, 2.35, 0.55)
    garland(c, "Door garland", (-1.35, fy - 0.3, 3.35), (1.35, fy - 0.3, 3.35), 0.12)
    # --- two big stone chimneys: he has to practise somewhere
    for s, y, h in ((-1, 1.6, 9.2), (1, 1.2, 8.2)):
        z, k = 2.5, 0
        while z < h:
            hh = rng.uniform(0.26, 0.36)
            box(f"Stack.{s}.{k}", s * 5.6, y, z, 1.35 + 0.08 * (k % 2), 1.15 + 0.08 * (k % 2), hh, ("stone_a", "stone_b", "stone_c")[k % 3], c)
            z += hh
            k += 1
        box(f"Stack cap.{s}", s * 5.6, y, z, 1.7, 1.5, 0.16, "stone_c", c)
        box(f"Stack snow.{s}", s * 5.6, y, z + 0.16, 1.5, 1.3, 0.16, "snow", c)
    sphere("Boots in chimney", -5.6, 1.6, 9.75, 0.01, "ink", c, segments=5, rings=4)
    for d in (-0.17, 0.17):  # somebody is practising now
        cyl(f"Leg up.{d}", -5.6 + d, 1.6, 9.95, 0.12, 0.7, "Z", "berry", c, verts=9)
        torus(f"Leg trim.{d}", -5.6 + d, 1.6, 10.22, 0.12, 0.05, "snow", c, segments=(10, 5))
        cyl(f"Boot up.{d}", -5.6 + d, 1.6, 10.42, 0.11, 0.36, "Z", "ink", c, verts=9)
        sphere(f"Boot toe.{d}", -5.6 + d, 1.45, 10.62, 0.13, "ink", c, segments=8, rings=5, scale=(0.85, 1.7, 0.8))
    # snow heaped along the front
    for k in range(12):
        x = -11.2 + k * 2.04
        if abs(x) > 2.6:
            sphere(f"Heap.{k}", x, py0 - 0.3, 0, 0.7, "snow", c, segments=9, rings=5, scale=(1.6, 0.9, 0.5 + 0.15 * (k % 3)))


def village_santa_lights(c):
    """The extra lights for Santa's house (same origin as village_santa_house): bought at the shop. Icicle lights on every eave and
    a big lit reindeer team up the A-frame's snowy side."""
    for s in (-1, 1):
        for k in range(34):
            x = s * (2.9 + k * 0.26)
            for j in range(1 + (k * 7) % 4):
                sphere(f"Drop.{s}.{k}.{j}", x, -7.42, 3.0 - j * 0.17, 0.05, "bulb_blue" if j % 2 else "white", c, segments=5, rings=4)
        for k in range(26):
            sphere(f"Ridge.{s}.{k}", s * (4.9 + k * 0.27), 0.6, 6.28, 0.09, BULBS[k % 4], c, segments=6, rings=4)
        for k in range(20):
            sphere(f"Eave.{s}.{k}", s * (3.6 + k * 0.42), -3.55, 3.28, 0.08, BULBS[(k + 1) % 4], c, segments=6, rings=4)
    for z in (4.2, 9.0):
        half = 5.2 * (1 - z / 11) - 0.2
        for k in range(17):
            sphere(f"Swag.{z}.{k}", -half + k * half / 8, -4.85, z - 0.25 * (1 - ((k - 8) / 8) ** 2), 0.085, BULBS[k % 4], c, segments=6, rings=4)


# ================================================================ things about his garden

def yard_nutcracker(c):
    """A nutcracker guard, 3 m tall on his plinth, facing -Y."""
    box("Plinth", 0, 0, 0, 1.0, 1.0, 0.4, "stone_c", c)
    box("Plinth trim", 0, 0, 0.4, 0.86, 0.86, 0.08, "gold", c)
    for s in (-1, 1):
        cyl(f"Boot.{s}", s * 0.16, 0, 0.72, 0.14, 0.5, "Z", "ink", c, verts=10)
        cyl(f"Leg.{s}", s * 0.16, 0, 1.12, 0.13, 0.36, "Z", "white", c, verts=10)
        cyl(f"Arm.{s}", s * 0.4, 0, 1.62, 0.1, 0.66, "Z", "berry", c, verts=9)
        sphere(f"Shoulder.{s}", s * 0.38, 0, 1.95, 0.15, "gold", c, segments=9, rings=6, scale=(1.1, 1.1, 0.6))
        sphere(f"Hand.{s}", s * 0.4, 0, 1.26, 0.1, "skin", c, segments=8, rings=5)
        sphere(f"Eye.{s}", s * 0.1, -0.22, 2.32, 0.045, "white", c, segments=7, rings=5)
        sphere(f"Pupil.{s}", s * 0.1, -0.26, 2.32, 0.022, "ink", c, segments=6, rings=4)
        box(f"Moustache.{s}", s * 0.1, -0.25, 2.17, 0.19, 0.05, 0.07, "white", c, rot=(0, s * 0.35, 0))
        for k in range(3):
            sphere(f"Button.{s}.{k}", s * 0.12, -0.29, 1.4 + k * 0.2, 0.035, "gold", c, segments=6, rings=4)
    cyl("Coat", 0, 0, 1.6, 0.3, 0.74, "Z", "berry", c, verts=14)
    cyl("Coat hem", 0, 0, 1.27, 0.33, 0.1, "Z", "berry", c, verts=14)
    cyl("Belt", 0, 0, 1.4, 0.31, 0.08, "Z", "gold", c, verts=14)
    cyl("Head", 0, 0, 2.24, 0.24, 0.42, "Z", "skin", c, verts=14)
    box("Jaw", 0, -0.2, 2.03, 0.24, 0.12, 0.09, "white", c)
    sphere("Nose", 0, -0.27, 2.25, 0.05, "cheek", c, segments=7, rings=5)
    box("Beard", 0, -0.17, 1.84, 0.26, 0.12, 0.2, "white", c)
    cyl("Hat", 0, 0, 2.7, 0.27, 0.52, "Z", "ink", c, verts=14)
    cyl("Hat band", 0, 0, 2.5, 0.28, 0.08, "Z", "gold", c, verts=14)
    cyl("Hat peak", 0, -0.14, 2.46, 0.27, 0.03, "Z", "ink", c, verts=14)
    cone("Plume", 0, -0.18, 3.05, 0.06, 0.1, 0.36, "berry", c, verts=8)
    cyl("Staff", 0.42, -0.14, 1.5, 0.03, 2.1, "Z", "gold", c, verts=8)
    sphere("Staff top", 0.42, -0.14, 2.6, 0.09, "star_glow", c, segments=8, rings=6)
    sphere("Snow", 0, 0, 2.95, 0.22, "snow", c, segments=9, rings=5, scale=(1, 1, 0.35))
    sphere("Foot snow", 0, 0, 0, 0.85, "snow", c, segments=11, rings=5, scale=(1, 1, 0.22))


def village_snow_globe(c):
    """The great snow globe in Santa's forecourt, 3.6 m: a tiny village on a gold base. The game draws the glass and the snow in it."""
    cyl("Base low", 0, 0, 0.18, 1.55, 0.36, "Z", "frame", c, verts=24)
    cyl("Base", 0, 0, 0.55, 1.35, 0.42, "Z", "berry", c, verts=24)
    cyl("Base rim", 0, 0, 0.8, 1.42, 0.12, "Z", "gold", c, verts=24)
    for k in range(12):
        a = k * TAU / 12
        sphere(f"Stud.{k}", math.cos(a) * 1.36, math.sin(a) * 1.36, 0.55, 0.08, "star_glow" if k % 2 else "gold", c, segments=7, rings=5)
    disc("Snowfield", 0, 0, 0.84, 1.2, 1.2, 0.06, "snow", c, verts=22)
    sphere("Hill", 0.35, 0.4, 0.8, 0.6, "snow", c, segments=12, rings=7, scale=(1.2, 1, 0.55))
    for k, (x, y, s, m) in enumerate(((-0.55, -0.35, 0.3, "wall_red"), (0.1, -0.6, 0.26, "wall_blue"), (0.65, -0.2, 0.28, "wall_green"), (-0.35, 0.45, 0.24, "wall_cream"))):
        box(f"Tiny house.{k}", x, y, 0.88, s, s, s, m, c)
        box(f"Tiny window.{k}", x, y - s / 2 - 0.005, 0.88 + s * 0.35, s * 0.35, 0.01, s * 0.35, "window_glow", c)
        for d in (-1, 1):
            box(f"Tiny roof.{k}.{d}", x + d * s * 0.3, y, 0.88 + s * 1.12, s * 0.8, s * 1.2, 0.04, "snow", c, rot=(0, d * 0.75, 0))
    for k, (x, y, h) in enumerate(((0.42, 0.45, 0.8), (-0.85, 0.15, 0.55), (0.85, 0.35, 0.5), (-0.1, 0.05, 0.45))):
        for j in range(3):
            cone(f"Tiny tree.{k}.{j}", x, y, (1.05 if k == 0 else 0.92) + h * (0.22 + j * 0.24), h * (0.3 - j * 0.07), 0, h * 0.42, "pine", c, verts=8)
    sphere("Tiny star", 0.42, 0.45, 1.98, 0.06, "star_glow", c, segments=7, rings=5)
    sphere("Foot snow", 0, 0, 0, 2.0, "snow", c, segments=16, rings=5, scale=(1, 1, 0.12))


def yard_topiary(c):
    """A potted fir clipped into three balls, with lights and a bow, 2.1 m."""
    cone("Pot", 0, 0, 0.24, 0.24, 0.34, 0.48, "berry", c, verts=12)
    torus("Pot rim", 0, 0, 0.48, 0.33, 0.04, "gold", c, segments=(14, 5))
    cyl("Stem", 0, 0, 1.0, 0.045, 1.1, "Z", "log", c, verts=7)
    for k, (z, r) in enumerate(((0.86, 0.36), (1.42, 0.28), (1.86, 0.2))):
        sphere(f"Ball.{k}", 0, 0, z, r, "pine", c, segments=11, rings=7)
        sphere(f"Ball snow.{k}", 0, 0, z + r * 0.62, r * 0.7, "snow", c, segments=9, rings=5, scale=(1, 1, 0.5))
        for j in range(7):
            a = j * TAU / 7 + k
            sphere(f"Bulb.{k}.{j}", math.cos(a) * r * 0.97, math.sin(a) * r * 0.97, z - 0.04, 0.04, BULBS[(j + k) % 4], c, segments=5, rings=4)
    bow(c, "Bow", 0, -0.34, 0.5, 0.7, "gold")


def yard_rocking_chair(c):
    """A big rocking chair with a cushion and a blanket, Santa's size, facing -Y."""
    for s in (-1, 1):
        for k in range(7):
            a = -0.55 + k * 0.183
            box(f"Rocker.{s}.{k}", s * 0.36, math.sin(a) * 1.1, 1.13 - math.cos(a) * 1.1, 0.07, 0.24, 0.07, "log_dark", c, rot=(a, 0, 0))
        box(f"Front leg.{s}", s * 0.36, -0.34, 0.08, 0.08, 0.08, 0.75, "log", c)
        box(f"Back post.{s}", s * 0.36, 0.36, 0.08, 0.08, 0.08, 1.5, "log", c, rot=(-0.16, 0, 0))
        box(f"Arm.{s}", s * 0.36, 0.0, 0.8, 0.12, 0.86, 0.06, "bench_top", c)
    box("Seat", 0, 0, 0.46, 0.78, 0.76, 0.07, "bench_top", c)
    box("Cushion", 0, 0, 0.53, 0.66, 0.64, 0.12, "berry", c)
    for k in range(5):
        box(f"Slat.{k}", -0.26 + k * 0.13, 0.4, 0.62, 0.07, 0.04, 0.85, "plank_c", c, rot=(-0.16, 0, 0))
    box("Head rail", 0, 0.52, 1.42, 0.86, 0.08, 0.2, "log", c, rot=(-0.16, 0, 0))
    box("Blanket", 0.36, 0.05, 0.62, 0.18, 0.6, 0.26, "wall_green", c)


def yard_gift_pile(c):
    """A heap of wrapped presents, about 1.6 m across."""
    rng = random.Random(8)
    for k, (x, y, z, s) in enumerate(((-0.45, 0.1, 0, 0.6), (0.3, 0.2, 0, 0.72), (0.05, -0.45, 0, 0.45), (-0.3, 0.12, 0.6, 0.42), (0.35, 0.15, 0.72, 0.36), (0.72, -0.35, 0, 0.34), (0.0, 0.18, 1.05, 0.26))):
        wrap, band = (("berry", "gold"), ("pine", "berry"), ("gift_a", "white"), ("gift_b", "berry"), ("gold", "pine"))[k % 5]
        t = rng.uniform(-0.4, 0.4)
        box(f"Gift.{k}", x, y, z, s, s, s * 0.85, wrap, c, rot=(0, 0, t))
        box(f"Band a.{k}", x, y, z - 0.002, s * 1.012, s * 0.18, s * 0.86, band, c, rot=(0, 0, t))
        box(f"Band b.{k}", x, y, z - 0.002, s * 0.18, s * 1.012, s * 0.86, band, c, rot=(0, 0, t))
        for d in (-1, 1):
            torus(f"Loop.{k}.{d}", x + d * s * 0.13, y, z + s * 0.95, s * 0.12, s * 0.04, band, c, rot=(math.pi / 2, 0, 0), segments=(9, 4))


def yard_mailbox(c):
    """A letterbox on a post, 1.1 m, its little flag up."""
    box("Post", 0, 0, 0, 0.09, 0.09, 0.8, "log_dark", c)
    box("Box", 0, 0, 0.8, 0.3, 0.46, 0.2, "berry", c)
    cyl("Box top", 0, 0, 1.0, 0.15, 0.46, "Y", "berry", c, verts=12)
    box("Flag pole", 0.17, -0.05, 0.9, 0.02, 0.03, 0.3, "gold", c)
    box("Flag", 0.17, -0.1, 1.12, 0.02, 0.14, 0.09, "gold", c)
    box("Letter", 0, -0.26, 0.86, 0.2, 0.1, 0.02, "white", c, rot=(0.3, 0, 0.2))
    sphere("Snow", 0, 0, 1.13, 0.17, "snow", c, segments=8, rings=5, scale=(1, 1.4, 0.45))
    sphere("Foot", 0, 0, 0, 0.22, "snow", c, segments=8, rings=5, scale=(1, 1, 0.45))


# ================================================================ Elf Row

def village_elf_cottage(wall, door):
    """A round-doored elf cottage, 4.4 x 3.8, with a crooked chimney and flower boxes full of holly. Front -Y."""
    def build(c):
        w, d, h = 4.4, 3.8, 1.9
        timbered(c, w, d, h, 2.2, wall)
        cyl("Round door frame", -0.75, -d / 2 - 0.04, 0.86, 0.72, 0.14, "Y", "frame", c, verts=20)
        cyl("Round door", -0.75, -d / 2 - 0.09, 0.86, 0.6, 0.12, "Y", door, c, verts=20)
        cyl("Door light", -0.75, -d / 2 - 0.16, 1.12, 0.19, 0.03, "Y", "window_glow", c, verts=14)
        sphere("Door knob", -0.4, -d / 2 - 0.18, 0.84, 0.04, "gold", c, segments=7, rings=5)
        wreath(c, "Wreath", -0.75, -d / 2 - 0.18, 0.72, 0.17)
        box("Step", -0.75, -d / 2 - 0.4, 0, 1.3, 0.6, 0.1, "stone_c", c)
        lit_window(c, "Window", 1.05, -d / 2, 0.8, 0.85, 0.75)
        box("Flower box", 1.05, -d / 2 - 0.22, 0.56, 1.05, 0.26, 0.17, "plank_a", c)
        for k in range(6):
            sphere(f"Holly.{k}", 0.62 + k * 0.17, -d / 2 - 0.24, 0.76, 0.1, "pine", c, segments=6, rings=4)
            sphere(f"Holly berry.{k}", 0.66 + k * 0.17, -d / 2 - 0.33, 0.78, 0.035, "berry", c, segments=5, rings=4)
        cyl("Attic window", 0, -d / 2 - 0.08, 2.75, 0.33, 0.06, "Y", "window_glow", c, verts=16)
        torus("Attic frame", 0, -d / 2 - 0.1, 2.75, 0.34, 0.05, "frame", c, rot=(math.pi / 2, 0, 0), segments=(16, 5))
        box("Attic bar", 0, -d / 2 - 0.12, 2.42, 0.05, 0.03, 0.66, "frame", c)
        lit_window(c, "Side.1", w / 2, 0.2, 0.75, 0.9, 0.75, side=1)
        lit_window(c, "Side.-1", -w / 2, 0.2, 0.75, 0.9, 0.75, side=-1)
        for k in range(5):  # a chimney that was built after lunch
            box(f"Chimney.{k}", 1.15 + 0.07 * math.sin(k * 1.4), 0.6, 2.6 + k * 0.36, 0.5, 0.5, 0.38, ("stone_a", "stone_c")[k % 2], c, rot=(0, 0.06 * (-1) ** k, 0))
        box("Chimney snow", 1.1, 0.6, 4.42, 0.56, 0.56, 0.1, "snow", c)
        string_lights(c, "Lights", -w / 2, w / 2, -d / 2 - 0.48, h, 0.25, 11)
    return build


def village_gingerbread(c):
    """A gingerbread house, 4.6 x 4: biscuit walls, icing eaves, gumdrops along the ridge and candy-cane door posts. Front -Y."""
    w, d, h, rise = 4.6, 4.0, 2.0, 2.4
    box("Walls", 0, 0, 0, w, d, h, "bear_fur", c)
    for y in (-d / 2 - 0.02, d / 2 + 0.02):
        gable_wall(c, f"Gable.{y:.1f}", w, y * 0.99, h, rise, 0.12, "bear_fur")
    half = w / 2 + 0.45
    a = math.atan2(rise, w / 2)
    sl = half / math.cos(a)
    for s in (-1, 1):
        cx, cz = s * half / 2, h + rise - math.tan(a) * half / 2
        box(f"Roof.{s}", cx, 0, cz - 0.06, sl, d + 0.8, 0.13, "log", c, rot=(0, s * a, 0))
        box(f"Icing.{s}", cx, 0, cz + 0.05, sl - 0.1, d + 0.7, 0.12, "snow", c, rot=(0, s * a, 0))
        for i in range(4):  # sweets set in the icing
            for j in range(5):
                t = (i + 0.6) / 4.3
                x = s * half * t
                sphere(f"Sweet.{s}.{i}.{j}", x, -1.7 + j * 0.85 + 0.2 * (i % 2), h + rise - math.tan(a) * abs(x) + 0.17, 0.13, ("berry", "gold", "lamp_green", "gift_a", "bulb_pink")[(i + j) % 5], c, segments=8, rings=5, scale=(1, 1, 0.7))
        for k in range(9):  # drips of icing along the front eaves
            x = s * (0.15 + k * (half - 0.2) / 8.4)
            z = h + rise - math.tan(a) * abs(x) - 0.06
            sphere(f"Drip.{s}.{k}", x, -d / 2 - 0.4, z - 0.05, 0.12, "white", c, segments=7, rings=5, scale=(0.9, 0.6, 1.2 + 0.5 * (k % 2)))
        candy_post(c, f"Door post.{s}", s * 0.75, -d / 2 - 0.15, 0, 1.75, 0.1)
        for z in range(5):  # white icing up the corners
            sphere(f"Corner.{s}.{z}", s * w / 2, -d / 2, 0.2 + z * 0.42, 0.13, "white", c, segments=7, rings=5)
    for k in range(6):
        cone(f"Gumdrop.{k}", 0, -1.9 + k * 0.76, h + rise + 0.24, 0.2, 0.09, 0.3, ("berry", "lamp_green", "gold")[k % 3], c, verts=10)
    box("Door", 0, -d / 2 - 0.05, 0, 1.1, 0.12, 1.6, "stout", c)
    box("Door icing", 0, -d / 2 - 0.12, 1.55, 1.25, 0.06, 0.12, "white", c)
    sphere("Door knob", 0.36, -d / 2 - 0.15, 0.8, 0.06, "lamp_red", c, segments=8, rings=5)
    for s in (-1, 1):
        cyl(f"Window.{s}", s * 1.5, -d / 2 - 0.04, 1.1, 0.34, 0.06, "Y", "window_glow", c, verts=16)
        torus(f"Window icing.{s}", s * 1.5, -d / 2 - 0.07, 1.1, 0.36, 0.07, "white", c, rot=(math.pi / 2, 0, 0), segments=(16, 6))
        box(f"Window bar.{s}", s * 1.5, -d / 2 - 0.09, 0.76, 0.06, 0.03, 0.68, "white", c)
        lit_window(c, f"Side.{s}", s * w / 2, 0.1, 0.75, 0.9, 0.75, side=s)
    for k in range(3):
        cyl(f"Lolly stick.{k}", (-2.9, 2.8, 3.3)[k], -d / 2 - 0.4, 0.5, 0.035, 1.0, "Z", "white", c, verts=6)
        for j, r in enumerate((0.34, 0.23, 0.12)):
            cyl(f"Lolly.{k}.{j}", (-2.9, 2.8, 3.3)[k], -d / 2 - 0.4 - j * 0.02, 1.2, r, 0.08, "Y", ("berry", "white", "berry")[j] if k != 1 else ("pine", "white", "pine")[j], c, verts=16)
    torus("Gingerbread heart", 0, -d / 2 - 0.12, 2.9, 0.24, 0.08, "white", c, rot=(math.pi / 2, 0, 0), segments=(14, 5))


def village_bunkhouse(c):
    """The Bunkhouse: three crooked storeys, each stacked a little off the one below, 5.2 x 4.4 and 7 m high. Front -Y."""
    walls = ("wall_green", "wall_cream", "wall_blue")
    z, off = 0, 0
    for k, (w, d, h) in enumerate(((4.8, 4.2, 2.1), (5.2, 4.5, 1.8), (4.5, 4.0, 1.7))):
        off = (0, 0.18, -0.16)[k]
        box(f"Floor.{k}", off, 0, z, w, d, h, walls[k], c)
        box(f"Jetty.{k}", off, 0, z + h - 0.12, w + 0.22, d + 0.22, 0.18, "frame", c)
        for s in (-1, 1):
            box(f"Corner.{k}.{s}", off + s * (w / 2 - 0.05), -d / 2, z, 0.18, 0.16, h, "frame", c)
            lit_window(c, f"Side.{k}.{s}", off + s * w / 2, 0.2, z + 0.6, 0.9, 0.75, side=s)
        xs = (1.35,) if k == 0 else (-1.4, 0, 1.4) if k == 1 else (-1.1, 1.1)
        for x in xs:
            lit_window(c, f"Window.{k}.{x}", off + x, -d / 2 - 0.02, z + 0.55, 0.7, 0.8)
        string_lights(c, f"Lights.{k}", off - w / 2, off + w / 2, -d / 2 - 0.2, z + h - 0.02, 0.16, 11)
        z += h
    house_door(c, -0.7, -2.1, "berry", 0.95, 1.6)
    # a crooked roof
    a = math.atan2(1.9, 2.25)
    for s in (-1, 1):
        half = 2.7
        cx, cz = -0.16 + s * half / 2, z + 1.9 - math.tan(a) * half / 2
        box(f"Roof.{s}", cx, 0, cz - 0.05, half / math.cos(a), 4.9, 0.13, "log_dark", c, rot=(0, s * a, 0))
        box(f"Roof snow.{s}", cx, 0, cz + 0.07, half / math.cos(a) - 0.1, 4.8, 0.2, "snow", c, rot=(0, s * a, 0))
    for y in (-1.98, 1.98):
        gable_wall(c, f"Gable.{y}", 4.5, y, z, 1.85, 0.12, "wall_blue")
    cyl("Clock", -0.16, -2.08, z + 0.75, 0.42, 0.08, "Y", "snow", c, verts=18)
    torus("Clock rim", -0.16, -2.1, z + 0.75, 0.43, 0.05, "gold", c, rot=(math.pi / 2, 0, 0), segments=(18, 5))
    box("Hand a", -0.16, -2.14, z + 0.74, 0.04, 0.02, 0.32, "ink", c)
    box("Hand b", -0.05, -2.14, z + 0.72, 0.24, 0.02, 0.04, "ink", c)
    chimney(c, 1.2, 0.8, z + 0.2, 1.6)
    # washing: striped stockings on a line from the first floor to a post
    box("Line post", 3.9, -1.6, 0, 0.1, 0.1, 2.9, "log_dark", c)
    for k in range(6):
        t = k / 5
        x, zz = 2.85 + t * 1.0, 2.75 - 0.12 * math.sin(t * math.pi)
        box(f"Sock.{k}", x, -1.6, zz - 0.36, 0.1, 0.05, 0.34, ("berry", "white", "pine")[k % 3], c)
        box(f"Sock toe.{k}", x + 0.05, -1.6, zz - 0.4, 0.18, 0.05, 0.09, ("berry", "white", "pine")[k % 3], c)


def village_stump_house(c):
    """A home in a hollow tree: a giant old trunk with a door in its roots, round windows, a cone roof and a balcony. Front -Y."""
    for k in range(7):
        r = 1.75 - 0.09 * k + (0.35 if k == 0 else 0)
        cyl(f"Trunk.{k}", 0.05 * math.sin(k * 1.7), 0, 0.3 + k * 0.6, r, 0.62, "Z", "log" if k % 2 else "log_dark", c, verts=14)
    for k in range(9):
        a = k * TAU / 9 + 0.35
        if abs(math.sin(a) + 1) > 0.12:
            limb(f"Root.{k}", (math.cos(a) * 1.5, math.sin(a) * 1.5, 0.75), (math.cos(a) * 2.7, math.sin(a) * 2.7, 0.0), 0.36, 0.1, "log_dark", c)
    cyl("Door frame", 0, -1.95, 0.85, 0.72, 0.3, "Y", "frame", c, verts=18)
    cyl("Door", 0, -2.1, 0.85, 0.6, 0.14, "Y", "wall_blue", c, verts=18)
    cyl("Door light", 0, -2.18, 1.12, 0.18, 0.03, "Y", "window_glow", c, verts=12)
    sphere("Knob", 0.32, -2.2, 0.82, 0.045, "gold", c, segments=7, rings=5)
    for k, (a, z) in enumerate(((-0.75, 2.3), (0.7, 2.9), (0.0, 3.35), (2.2, 2.4), (-2.3, 2.7))):
        x, y = math.sin(a) * 1.62, -math.cos(a) * 1.62
        ob = cyl(f"Window.{k}", x, y, z, 0.33, 0.12, "Y", "window_glow", c, verts=14)
        ob.rotation_euler = (0, 0, a)
        fr = torus(f"Window rim.{k}", x * 1.03, y * 1.03, z, 0.34, 0.06, "frame", c, rot=(math.pi / 2, 0, a), segments=(14, 5))
        fr.name = f"Window rim.{k}"
        bpy.ops.object.select_all(action="DESELECT")
        ob.select_set(True)
        bpy.context.view_layer.objects.active = ob
        # turn about its own middle, then settle the transform
        bpy.ops.object.origin_set(type="ORIGIN_GEOMETRY", center="BOUNDS")
        bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)
    cone("Roof", 0, 0, 5.6, 2.7, 0.12, 3.0, "wall_red", c, verts=16)
    cone("Roof snow", 0, 0, 6.35, 1.75, 0.05, 2.15, "snow", c, verts=16)
    sphere("Roof bobble", 0, 0, 7.3, 0.28, "snow", c, segments=10, rings=6)
    for k in range(18):
        a = k * TAU / 18
        sphere(f"Eave bulb.{k}", math.cos(a) * 2.62, math.sin(a) * 2.62, 4.05, 0.08, BULBS[k % 4], c, segments=6, rings=4)
    limb("Branch", (1.3, 0, 3.2), (2.9, -0.3, 3.75), 0.28, 0.12, "log_dark", c)
    cyl("Lantern chain", 2.7, -0.28, 3.4, 0.012, 0.5, "Z", "iron", c, verts=4)
    box("Lantern", 2.7, -0.28, 2.88, 0.22, 0.22, 0.28, "lamp_glow", c)
    for k in range(8):
        a = -1.1 + k * 0.32
        sphere(f"Snow lump.{k}", math.sin(a) * 2.2, -math.cos(a) * 2.35 if abs(a) > 0.35 else 0.0, 0, 0.45, "snow", c, segments=8, rings=5, scale=(1.2, 1, 0.5))


# ================================================================ the Reindeer Quarters

def village_reindeer_quarters(c):
    """The team's barn: 14 x 8, a great arched doorway, a hayloft with a hoist, a weather vane and a landing light. Front -Y."""
    w, d, h, rise = 14.0, 8.0, 3.8, 3.4
    box("Walls", 0, 0, 0, w, d, h, "wall_red", c)
    for k in range(29):  # battens
        x = -w / 2 + k * w / 28
        if abs(x) > 1.9:
            box(f"Batten.{k}", x, -d / 2 - 0.03, 0, 0.09, 0.06, h, "berry", c)
    box("Plinth", 0, 0, 0, w + 0.14, d + 0.14, 0.45, "stone_b", c)
    for y in (-d / 2 - 0.02, d / 2 + 0.02):
        gable_wall(c, f"Gable.{y:.1f}", w, y, h, rise, 0.14, "wall_red")
        box(f"Beam.{y:.1f}", 0, y * 1.01, h - 0.1, w + 0.2, 0.14, 0.22, "white", c)
    gable_roof(c, "Roof", w, d, h, rise, over=0.6, snow=0.24)
    for s in (-1, 1):
        box(f"Corner.{s}", s * w / 2, -d / 2, 0, 0.26, 0.22, h, "white", c)
        # sliding doors, half open, with white crosses
        box(f"Door.{s}", s * 2.35, -d / 2 - 0.13, 0.1, 1.9, 0.1, 3.0, "berry", c)
        for a in (-1, 1):
            box(f"Door cross.{s}.{a}", s * 2.35, -d / 2 - 0.2, 0.05, 0.13, 0.04, 3.4, "white", c, rot=(0, a * 0.52, 0))
        for z in (0.1, 2.97):
            box(f"Door rail.{s}.{z}", s * 2.35, -d / 2 - 0.2, z, 1.9, 0.05, 0.14, "white", c)
        for x in (4.6, 6.0):
            lit_window(c, f"Window.{s}.{x}", s * x, -d / 2 - 0.02, 1.35, 0.85, 1.0)
        wreath(c, f"Wreath.{s}", s * 2.35, -d / 2 - 0.27, 1.75, 0.38)
        for y in (-2, 0.4, 2.6):
            lit_window(c, f"Side.{s}.{y}", s * w / 2, y, 1.4, 1.0, 1.0, side=s)
    box("Doorway", 0, -d / 2 - 0.04, 0, 2.9, 0.1, 3.1, "window_glow", c)
    box("Door track", 0, -d / 2 - 0.16, 3.16, 6.8, 0.12, 0.14, "iron", c)
    # hayloft
    box("Loft door", 0, -d / 2 - 0.1, h + 0.5, 1.7, 0.08, 1.5, "soot", c)
    for s in (-1, 1):
        box(f"Loft frame.{s}", s * 0.95, -d / 2 - 0.13, h + 0.42, 0.16, 0.14, 1.66, "white", c)
    box("Loft head", 0, -d / 2 - 0.13, h + 2.0, 2.1, 0.14, 0.18, "white", c)
    for k in range(4):
        sphere(f"Loft hay.{k}", -0.55 + k * 0.37, -d / 2 - 0.2, h + 0.62, 0.3, "straw", c, segments=8, rings=5, scale=(1, 0.7, 0.8))
    box("Hoist", 0, -d / 2 - 0.7, h + 2.45, 0.16, 1.3, 0.16, "log_dark", c)
    cyl("Hoist rope", 0, -d / 2 - 1.2, h + 1.6, 0.02, 1.7, "Z", "burlap", c, verts=5)
    box("Hoist bale", 0, -d / 2 - 1.2, h + 0.3, 0.7, 0.45, 0.45, "straw", c)
    # the sign: a gold sleigh-bell and a pair of antlers
    box("Sign", 0, -d / 2 - 0.2, 3.38, 4.2, 0.08, 0.5, "frame", c)
    box("Sign face", 0, -d / 2 - 0.25, 3.43, 4.0, 0.04, 0.4, "bench_top", c)
    for s in (-1, 1):
        limb(f"Antler.{s}", (s * 0.12, -d / 2 - 0.3, 3.55), (s * 0.7, -d / 2 - 0.3, 4.05), 0.06, 0.03, "antler", c, verts=6)
        limb(f"Tine.{s}", (s * 0.42, -d / 2 - 0.3, 3.82), (s * 0.4, -d / 2 - 0.3, 4.2), 0.04, 0.015, "antler", c, verts=6)
        sphere(f"Sign bell.{s}", s * 1.6, -d / 2 - 0.32, 3.63, 0.13, "gold", c, segments=9, rings=6)
    # cupola with a weather vane
    zc = h + rise
    box("Cupola", 0, 0.5, zc - 0.3, 1.2, 1.2, 1.2, "white", c)
    for s in (-1, 1):
        box(f"Cupola glow.{s}", 0, 0.5 + s * 0.61, zc + 0.1, 0.7, 0.03, 0.55, "lamp_glow", c)
    cone("Cupola roof", 0, 0.5, zc + 1.3, 1.05, 0.05, 0.85, "log_dark", c, verts=4, rot=(0, 0, math.pi / 4))
    cone("Cupola snow", 0, 0.5, zc + 1.45, 0.75, 0.03, 0.66, "snow", c, verts=4, rot=(0, 0, math.pi / 4))
    cyl("Vane pole", 0, 0.5, zc + 2.1, 0.03, 0.9, "Z", "gold", c, verts=6)
    box("Vane body", 0, 0.5, zc + 2.4, 0.6, 0.05, 0.2, "gold", c)
    box("Vane neck", -0.3, 0.5, zc + 2.5, 0.12, 0.05, 0.3, "gold", c, rot=(0, -0.4, 0))
    for x in (-0.2, 0.2):
        box(f"Vane leg.{x}", x, 0.5, zc + 2.2, 0.06, 0.05, 0.24, "gold", c, rot=(0, x, 0))
    garland(c, "Garland a", (-7, -d / 2 - 0.3, h + 0.1), (-1.2, -d / 2 - 0.3, h + 0.1), 0.35)
    garland(c, "Garland b", (1.2, -d / 2 - 0.3, h + 0.1), (7, -d / 2 - 0.3, h + 0.1), 0.35)
    for k in range(3):  # bales and a churn by the door
        box(f"Bale.{k}", (4.6, 5.5, 5.05)[k], -d / 2 - 0.7, (0, 0, 0.45)[k], 0.85, 0.5, 0.45, "straw", c, rot=(0, 0, (0.05, -0.08, 0.2)[k]))
    cyl("Trough", -5.2, -d / 2 - 0.8, 0.24, 0.3, 1.8, "X", "plank_c", c, verts=8)
    for k in range(7):
        cone(f"Carrot.{k}", -5.9 + k * 0.23, -d / 2 - 0.8, 0.56, 0.05, 0, 0.26, "carrot", c, verts=6, rot=(1.2, 0, k * 0.9))


def quarters_room(c):
    """Inside the quarters, 17 x 10: five stalls along the back (y 5) and two each side of the door along the front (y -5). A stall is
    3.2 wide and 2.8 deep; the aisle between is left clear."""
    w, d, h = 17.0, 10.0, 4.4
    rng = random.Random(9)
    box("Floor", 0, 0, -0.06, w, d, 0.06, "stone_b", c)
    for i in range(17):
        for j in range(5):
            box(f"Flag.{i}.{j}", -8 + i * 1.0, -1.7 + j * 0.86, 0, 0.95, 0.81, 0.012, rng.choice(("stone_a", "stone_b", "stone_c")), c)
    for name, x, y, ww, dd in (("Back", 0, d / 2 + 0.1, w + 0.4, 0.2), ("Front", 0, -d / 2 - 0.1, w + 0.4, 0.2), ("Left", -w / 2 - 0.1, 0, 0.2, d), ("Right", w / 2 + 0.1, 0, 0.2, d)):
        for k in range(9):
            box(f"{name} plank.{k}", x, y, k * h / 9, ww, dd, h / 9 - 0.012, ("plank_a", "plank_b", "log")[k % 3], c)
    for k in range(7):
        x = -w / 2 + 0.15 + k * (w - 0.3) / 6
        box(f"Tie beam.{k}", x, 0, h - 0.3, 0.24, d, 0.26, "beam", c)
        for s in (-1, 1):
            limb(f"Rafter.{k}.{s}", (x, s * d / 2, h), (x, 0, h + 2.4), 0.13, 0.13, "beam", c, verts=4)
    for s in (-1, 1):
        a = math.atan2(2.4, d / 2)
        box(f"Roof.{s}", 0, s * d / 4, h + 1.2, w + 0.4, math.hypot(d / 2, 2.4) + 0.3, 0.1, "night", c, rot=(-s * a, 0, 0))  # painted as the night sky (fancy_arches.py adds the stars)
    stalls = [(-6.8 + k * 3.4, 1) for k in range(5)] + [(-6.8, -1), (-3.4, -1), (3.4, -1), (6.8, -1)]
    for n, (x, side) in enumerate(stalls):
        yb = side * d / 2
        box(f"Straw.{n}", x, yb - side * 1.4, 0, 3.1, 2.7, 0.05, "straw", c)
        for k in range(7):
            sphere(f"Straw tuft.{n}.{k}", x + rng.uniform(-1.3, 1.3), yb - side * rng.uniform(0.4, 2.4), 0.05, 0.22, "straw", c, segments=6, rings=4, scale=(1.4, 1.2, 0.35))
        for sx in (-1, 1):
            box(f"Partition.{n}.{sx}", x + sx * 1.66, yb - side * 1.35, 0, 0.1, 2.7, 1.25, "plank_b", c)
            box(f"Partition cap.{n}.{sx}", x + sx * 1.66, yb - side * 1.35, 1.25, 0.16, 2.74, 0.08, "berry", c)
            candy_post(c, f"Stall post.{n}.{sx}", x + sx * 1.66, yb - side * 2.72, 0, 2.3, 0.09)
        box(f"Manger.{n}", x + 0.95, yb - side * 0.35, 0.55, 0.95, 0.5, 0.3, "plank_a", c)
        for k in range(3):
            cone(f"Carrot.{n}.{k}", x + 0.7 + k * 0.24, yb - side * 0.38, 0.94, 0.045, 0, 0.24, "carrot", c, verts=6, rot=(1.1, 0, k))
        box(f"Name board.{n}", x, yb - side * 2.76, 2.18, 1.9, 0.07, 0.36, "frame", c)
        box(f"Name face.{n}", x, yb - side * 2.80, 2.22, 1.76, 0.05, 0.28, "bench_top", c)
        for sx in (-1, 1):
            sphere(f"Name bell.{n}.{sx}", x + sx * 1.05, yb - side * 2.8, 2.36, 0.09, "gold", c, segments=8, rings=5)
        garland(c, f"Stall garland.{n}", (x - 1.6, yb - side * 2.86, 2.6), (x + 1.6, yb - side * 2.86, 2.6), 0.14, r=0.09)
    # the door, and by it the harness: collars and bells on pegs, reins, and the route map
    box("Door glow", 0, -d / 2 + 0.03, 0, 2.6, 0.05, 2.9, "ice", c)
    for s in (-1, 1):
        box(f"Door leaf.{s}", s * 0.68, -d / 2 + 0.08, 0, 1.26, 0.08, 2.8, "berry", c)
        box(f"Door cross.{s}", s * 0.68, -d / 2 + 0.14, 0.05, 0.12, 0.03, 2.9, "white", c, rot=(0, s * 0.4, 0))
    box("Harness board", w / 2 - 0.06, 0, 1.1, 0.08, 3.4, 1.7, "plank_c", c)
    for k in range(5):
        y = -1.3 + k * 0.65
        torus(f"Collar.{k}", w / 2 - 0.2, y, 2.05, 0.24, 0.05, "berry", c, rot=(0, math.pi / 2, 0), segments=(14, 5))
        for j in range(5):
            aa = -math.pi / 2 - 0.9 + j * 0.45
            sphere(f"Collar bell.{k}.{j}", w / 2 - 0.27, y + math.cos(aa) * 0.24, 2.05 + math.sin(aa) * 0.24, 0.045, "gold", c, segments=6, rings=4)
        torus(f"Rein.{k}", w / 2 - 0.17, y, 1.45, 0.17, 0.025, "boot", c, rot=(0, math.pi / 2, 0), scale=(1, 0.7, 1.5), segments=(12, 4))
    box("Map", -w / 2 + 0.07, 0, 1.0, 0.05, 3.2, 1.9, "crate_light", c)
    box("Map frame", -w / 2 + 0.04, 0, 0.93, 0.05, 3.4, 2.04, "frame", c)
    for k in range(9):
        sphere(f"Map land.{k}", -w / 2 + 0.08, rng.uniform(-1.3, 1.3), rng.uniform(1.25, 2.6), rng.uniform(0.16, 0.36), "pine", c, segments=8, rings=5, scale=(0.08, 1.3, 0.8))
    for k in range(12):
        t = k / 11
        sphere(f"Map route.{k}", -w / 2 + 0.12, -1.35 + 2.7 * t, 1.6 + 0.55 * math.sin(t * 6), 0.035, "lamp_red", c, segments=5, rings=4)
    for x in (-5.1, 0, 5.1):  # lanterns down the aisle
        cyl(f"Lantern chain.{x}", x, 0, h - 0.5, 0.015, 0.7, "Z", "iron", c, verts=4)
        box(f"Lantern.{x}", x, 0, h - 1.22, 0.3, 0.3, 0.38, "lamp_glow", c)
        box(f"Lantern cap.{x}", x, 0, h - 0.84, 0.4, 0.4, 0.07, "iron", c)


# ================================================================ inside Santa's house

def santa_hall(c):
    """
    Santa's great room, 18 x 13: the A-frame open to its ridge (9 m) over the middle, lower rooms either side. Back wall (y 6.5): the
    great hearth under a gallery. Left (x -9): his desk with the List and the globe. Right: the kitchen table. The door is at y -6.5.
    """
    w, d = 18.0, 13.0
    rng = random.Random(31)
    box("Floor base", 0, 0, -0.05, w, d, 0.03, "floor_gap", c)
    y, row = -d / 2 + 0.2, 0
    while y < d / 2:
        x = -w / 2
        while x < w / 2 - 0.05:
            length = min(rng.uniform(2, 4), w / 2 - x)
            box(f"Plank.{row}.{x:.2f}", x + length / 2, y, -0.02, length - 0.012, 0.38, 0.02, rng.choice(("plank_a", "plank_b", "plank_c")), c)
            x += length
        y += 0.4
        row += 1
    hw, top = 5.4, 9.2  # the A-frame inside
    side_h = 3.3
    # front and back walls: boards up the A, walls for the side rooms
    for name, yy in (("Back", d / 2 + 0.1), ("Front", -d / 2 - 0.1)):
        box(f"{name} wall", 0, yy, 0, w + 0.4, 0.2, side_h, "wall_cream", c)
        box(f"{name} panel", 0, yy * 0.985, 0, w, 0.1, 1.05, "plank_b", c)
        box(f"{name} rail", 0, yy * 0.98, 1.05, w, 0.12, 0.1, "frame", c)
        for k in range(14):
            z = side_h + k * (top - side_h) / 14
            half = hw * (1 - z / top) * 1.32
            if half > 0.1:
                box(f"{name} board.{k}", 0, yy, z, half * 2, 0.2, (top - side_h) / 14 - 0.012, ("log", "log_dark")[k % 2], c)
    for s in (-1, 1):
        box(f"Side wall.{s}", s * (w / 2 + 0.1), 0, 0, 0.2, d, side_h, "wall_cream", c)
        box(f"Side panel.{s}", s * (w / 2 - 0.03), 0, 0, 0.1, d, 1.05, "plank_b", c)
        box(f"Side ceiling.{s}", s * (w / 4 + 1.55), 0, side_h, w / 2 - 3.0, d, 0.1, "ceiling", c)
        # the great roof slope, from the side ceiling's edge to the ridge
        x0, z0 = 3.1, side_h
        a = math.atan2(top - z0, x0)
        ln = math.hypot(top - z0, x0) + 0.2
        box(f"Slope.{s}", s * x0 / 2, 0, (z0 + top) / 2 - ln / 2 + 0.06, 0.12, d, ln, "plank_b", c, rot=(0, -s * (math.pi / 2 - a), 0))
        for k in range(6):
            yy = -d / 2 + 0.25 + k * (d - 0.5) / 5
            limb(f"A beam.{s}.{k}", (s * (x0 - 0.02), yy, z0 - 0.1), (0, yy, top - 0.1), 0.15, 0.15, "beam", c, verts=4)
            box(f"Post.{s}.{k}", s * 3.15, yy, 0, 0.26, 0.26, side_h, "beam", c) if k in (0, 5) else None
            box(f"Side beam.{s}.{k}", s * (w / 4 + 1.55), yy, side_h - 0.22, w / 2 - 3.0, 0.2, 0.22, "beam", c)
        box(f"Edge beam.{s}", s * 3.1, 0, side_h - 0.26, 0.28, d, 0.36, "beam", c)
        garland(c, f"Edge garland a.{s}", (s * 2.95, -6.2, side_h - 0.05), (s * 2.95, 0, side_h - 0.05), 0.35)
        garland(c, f"Edge garland b.{s}", (s * 2.95, 0, side_h - 0.05), (s * 2.95, 4.4, side_h - 0.05), 0.3)
    for k in range(4):
        yy = -4.5 + k * 3
        box(f"Collar beam.{k}", 0, yy, 6.0, 2.3, 0.2, 0.22, "beam", c)
    # --- the gallery across the back at 3.3 m, with bedroom doors
    box("Gallery", 0, 5.4, side_h, 6.2, 2.2, 0.16, "plank_a", c)
    for k in range(15):
        box(f"Gallery baluster.{k}", -2.9 + k * 0.414, 4.38, side_h + 0.16, 0.07, 0.07, 0.8, "white" if k % 2 else "berry", c)
    box("Gallery rail", 0, 4.38, side_h + 0.95, 6.0, 0.12, 0.09, "frame", c)
    garland(c, "Gallery garland a", (-3, 4.28, side_h + 1.02), (0, 4.28, side_h + 1.02), 0.3)
    garland(c, "Gallery garland b", (0, 4.28, side_h + 1.02), (3, 4.28, side_h + 1.02), 0.3)
    bow(c, "Gallery bow", 0, 4.18, side_h + 0.98, 1.1)
    for s in (-1, 1):
        box(f"Bedroom door.{s}", s * 1.2, 6.42, side_h + 0.16, 0.95, 0.08, 1.95, "wall_green", c)
        sphere(f"Bedroom knob.{s}", s * 0.85, 6.34, side_h + 1.05, 0.05, "gold", c, segments=7, rings=5)
    box("Big hat peg", 0, 6.38, side_h + 1.7, 0.5, 0.08, 0.1, "frame", c)
    # --- the great hearth
    box("Hearth", 0, 5.85, 0, 4.4, 1.3, side_h, "stone_b", c)
    z, r = 0.0, 0
    while z < side_h - 0.1:
        hh = rng.uniform(0.26, 0.38)
        x = -2.2 + (0.2 if r % 2 else 0)
        while x < 2.15:
            sw = min(rng.uniform(0.35, 0.65), 2.2 - x)
            if not (abs(x + sw / 2) < 1.05 and z < 1.45):
                box(f"Hearth stone.{r}.{x:.2f}", x + sw / 2, 5.16, z, sw - 0.03, 0.1, min(hh, side_h - z) - 0.03, rng.choice(("stone_a", "stone_b", "stone_c")), c)
            x += sw
        z += hh
        r += 1
    box("Firebox", 0, 5.2, 0.05, 2.1, 0.1, 1.45, "soot", c)
    box("Hearthstone", 0, 4.8, 0, 3.6, 0.9, 0.09, "stone_c", c)
    box("Mantel", 0, 5.0, 1.72, 4.7, 0.5, 0.18, "beam", c)
    garland(c, "Mantel garland", (-2.3, 4.72, 1.86), (2.3, 4.72, 1.86), 0.18, r=0.15)
    for k in range(5):
        cyl(f"Fire log.{k}", -0.45 + k * 0.22, 4.95 - 0.08 * (k % 2), 0.2 + 0.13 * (k % 2), 0.09, 1.3 - 0.1 * k, "X", ("log", "log_dark")[k % 2], c)
    for k, (x, hh) in enumerate(((-0.6, 0.6), (-0.3, 0.95), (0.05, 1.15), (0.35, 0.85), (0.62, 0.55))):
        cone(f"Flame.{k}", x, 4.95, 0.28 + hh / 2, 0.19, 0, hh, "flame", c, verts=7)
        cone(f"Flame core.{k}", x, 4.86, 0.24 + hh * 0.3, 0.1, 0, hh * 0.6, "flame_core", c, verts=6)
    for k in range(9):  # nine stockings, one for each of the team
        x = -2.0 + k * 0.5
        box(f"Stocking.{k}", x, 4.7, 1.12, 0.2, 0.08, 0.46, ("berry", "pine", "gift_a")[k % 3], c)
        box(f"Stocking toe.{k}", x + 0.07, 4.7, 1.06, 0.3, 0.09, 0.13, ("berry", "pine", "gift_a")[k % 3], c)
        box(f"Stocking cuff.{k}", x, 4.7, 1.55, 0.24, 0.1, 0.11, "snow", c)
    cyl("Mantel clock", 0, 4.95, 2.3, 0.33, 0.2, "Y", "gold", c, verts=18)
    cyl("Mantel clock face", 0, 4.84, 2.3, 0.26, 0.04, "Y", "snow", c, verts=18)
    box("Clock hand a", 0, 4.8, 2.3, 0.03, 0.02, 0.2, "ink", c)
    box("Clock hand b", 0.03, 4.8, 2.29, 0.12, 0.02, 0.03, "ink", c)
    for s in (-1, 1):
        cyl(f"Mantel candle.{s}", s * 1.2, 4.95, 2.05, 0.06, 0.3, "Z", "snow", c, verts=9)
        cone(f"Mantel flame.{s}", s * 1.2, 4.95, 2.27, 0.03, 0, 0.13, "flame_core", c, verts=5)
    # --- rug
    for k, (rx, ry, m) in enumerate(((3.0, 2.2, "gold"), (2.75, 1.98, "berry"), (2.0, 1.4, "snow"), (1.8, 1.24, "pine"), (0.9, 0.6, "berry"))):
        disc(f"Rug.{k}", 0, 1.9, k * 0.003, rx, ry, 0.008, m, c, verts=32)
    # --- Santa's desk and the List, left
    box("Desk top", -7.0, 2.6, 0.95, 1.5, 3.0, 0.1, "bench_top", c)
    for yy in (1.4, 3.8):
        box(f"Desk side.{yy}", -7.0, yy, 0, 1.3, 0.4, 0.95, "log_dark", c)
    box("List", -7.0, 2.6, 1.05, 0.95, 2.2, 0.02, "crate_light", c)
    cyl("List roll", -7.0, 1.45, 1.13, 0.11, 1.1, "X", "crate_light", c, verts=12)
    for k in range(5):  # it runs off the desk and away across the floor
        box(f"List run.{k}", -6.1 + 0.05 * k, 3.6 - 0.02 * k, 0.012 + 0.002 * k, 1.5, 0.9, 0.008, "crate_light", c, rot=(0, 0, 0.12 * k))
    box("List fall", -6.28, 3.55, 0.0, 0.02, 0.9, 1.05, "crate_light", c)
    for k in range(9):
        box(f"List line.{k}", -7.0 + 0.06, 1.75 + k * 0.21, 1.071, 0.6, 0.03, 0.004, "ink" if k % 4 else "berry", c)
    cyl("Inkwell", -7.4, 3.9, 1.12, 0.09, 0.14, "Z", "ink", c, verts=10)
    limb("Quill", (-7.4, 3.9, 1.2), (-7.6, 4.05, 1.75), 0.012, 0.05, "white", c, verts=5)
    # --- the globe
    cyl("Globe foot", -7.2, -1.2, 0.06, 0.45, 0.12, "Z", "log_dark", c, verts=16)
    cyl("Globe stem", -7.2, -1.2, 0.4, 0.07, 0.6, "Z", "gold", c, verts=8)
    torus("Globe ring", -7.2, -1.2, 1.3, 0.72, 0.03, "gold", c, rot=(math.pi / 2, 0, 0.4), segments=(24, 5))
    sphere("Globe", -7.2, -1.2, 1.3, 0.64, "gift_a", c, segments=18, rings=12)
    for k in range(11):
        a, b = rng.uniform(0, TAU), rng.uniform(-0.9, 1.0)
        p = (math.cos(a) * math.cos(b), math.sin(a) * math.cos(b), math.sin(b))
        sphere(f"Land.{k}", -7.2 + p[0] * 0.58, -1.2 + p[1] * 0.58, 1.3 + p[2] * 0.58, rng.uniform(0.12, 0.24), "pine", c, segments=8, rings=6)
    sphere("Globe pole", -7.2, -1.2, 1.94, 0.12, "snow", c, segments=8, rings=5, scale=(1.6, 1.6, 0.5))
    # --- bookshelves on the left wall
    for n, yy in enumerate((-4.2, 5.3)):
        box(f"Shelf case.{n}", -8.75, yy, 0, 0.45, 2.0, 2.9, "log_dark", c)
        for k in range(5):
            zz = 0.15 + k * 0.55
            box(f"Shelf.{n}.{k}", -8.55, yy, zz, 0.3, 1.86, 0.05, "plank_c", c)
            x = yy - 0.88
            while x < yy + 0.75:
                bw = rng.uniform(0.06, 0.14)
                box(f"Book.{n}.{k}.{x:.2f}", -8.52, x + bw / 2, zz + 0.05, 0.24, bw - 0.01, rng.uniform(0.28, 0.42), rng.choice(("berry", "pine", "gift_a", "gold", "boot", "wall_cream")), c)
                x += bw
    # --- the kitchen corner, right: a long table laid with cookies, a stove with a pot
    box("Table", 6.6, 1.6, 0.86, 1.7, 3.6, 0.1, "bench_top", c)
    for sx in (-1, 1):
        for yy in (0.05, 3.15):
            box(f"Table leg.{sx}.{yy}", 6.6 + sx * 0.7, yy, 0, 0.14, 0.14, 0.86, "log", c)
    box("Runner", 6.6, 1.6, 0.962, 0.6, 3.66, 0.012, "berry", c)
    for k, yy in ((0, 0.4), (2, 2.8)):  # the middle is kept clear for baking (CookieView)
        disc(f"Plate.{k}", 6.6, yy, 0.97, 0.36, 0.36, 0.03, "snow", c, verts=18)
        for j in range(8):
            a = j * TAU / 8
            m = ("bear_light", "bear_fur", "gold")[(j + k) % 3]
            cyl(f"Cookie.{k}.{j}", 6.6 + math.cos(a) * 0.21, yy + math.sin(a) * 0.21, 1.02 + 0.02 * (j % 3), 0.085, 0.03, "Z", m, c, verts=9)
        cyl(f"Milk.{k}", 6.05, yy + 0.35, 1.06, 0.07, 0.18, "Z", "white", c, verts=10)
    box("Stove", 8.1, -2.6, 0, 1.3, 1.5, 1.05, "iron", c)
    box("Stove door", 7.43, -2.6, 0.3, 0.05, 0.8, 0.5, "ember", c)
    cyl("Stove pipe", 8.5, -2.6, 2.2, 0.13, 2.3, "Z", "iron", c, verts=10)
    cyl("Pot", 7.95, -2.6, 1.25, 0.32, 0.4, "Z", "berry", c, verts=14)
    disc("Cocoa", 7.95, -2.6, 1.42, 0.29, 0.29, 0.02, "stout", c, verts=14)
    # --- the front: the great window over the door
    box("Door", 0, -d / 2 + 0.05, 0, 2.2, 0.1, 2.8, "wall_green", c)
    for s in (-1, 1):
        box(f"Door jamb.{s}", s * 1.2, -d / 2 + 0.06, 0, 0.2, 0.16, 2.9, "frame", c)
        box(f"Door pane.{s}", s * 0.55, -d / 2 + 0.12, 1.6, 0.65, 0.03, 0.9, "ice", c)
        box(f"Front window.{s}", s * 6.2, -d / 2 + 0.02, 1.2, 2.2, 0.05, 1.4, "ice", c)
        for dx in (-0.55, 0, 0.55):
            box(f"Front bar.{s}.{dx}", s * 6.2 + dx, -d / 2 + 0.06, 1.2, 0.06, 0.05, 1.4, "frame", c)
        box(f"Front sill.{s}", s * 6.2, -d / 2 + 0.1, 1.12, 2.5, 0.24, 0.09, "frame", c)
    box("Door head", 0, -d / 2 + 0.06, 2.85, 2.7, 0.18, 0.2, "frame", c)
    wreath(c, "Inside wreath", 0, -d / 2 + 0.3, 2.2, 0.42)
    for k in range(7):  # the A-frame's window seen from inside
        z = 3.9 + k * 0.55
        half = min(2.1, hw * (1 - (z + 0.5) / top) * 1.1)
        if half > 0.2:
            box(f"Great window.{k}", 0, -d / 2 + 0.03, z, half * 2, 0.05, 0.5, "ice", c)
    # --- a chandelier of antlers and candles, and fairy lights up the beams
    cyl("Chandelier chain", 0, 0.4, 7.0, 0.02, 2.6, "Z", "iron", c, verts=5)
    torus("Chandelier", 0, 0.4, 5.6, 0.95, 0.06, "log_dark", c, segments=(20, 6))
    for k in range(10):
        a = k * TAU / 10
        x, yy = math.cos(a) * 0.95, 0.4 + math.sin(a) * 0.95
        cyl(f"Candle.{k}", x, yy, 5.78, 0.045, 0.24, "Z", "snow", c, verts=7)
        cone(f"Candle flame.{k}", x, yy, 5.96, 0.035, 0, 0.14, "flame_core", c, verts=5)
        if k % 2 == 0:
            limb(f"Chandelier antler.{k}", (x, yy, 5.6), (x * 1.5, 0.4 + (yy - 0.4) * 1.5, 5.95), 0.035, 0.015, "antler", c, verts=5)
    for s in (-1, 1):
        for k in range(6):
            yy = -d / 2 + 0.25 + k * (d - 0.5) / 5
            for j in range(9):
                t = (j + 0.5) / 9
                sphere(f"Beam light.{s}.{k}.{j}", s * (2.9 * (1 - t)), yy - 0.18, 3.25 + t * 5.6, 0.045, BULBS[(j + k) % 4], c, segments=5, rings=4)


def santa_armchair(c):
    """Santa's wing chair, seat at 0.62 m, facing -Y."""
    box("Base", 0, 0, 0.12, 1.35, 1.2, 0.36, "berry", c)
    box("Seat", 0, -0.08, 0.48, 1.0, 1.05, 0.18, "wall_red", c)
    box("Back", 0, 0.52, 0.4, 1.3, 0.26, 1.65, "berry", c, rot=(-0.12, 0, 0))
    for s in (-1, 1):
        box(f"Arm.{s}", s * 0.62, -0.05, 0.4, 0.26, 1.1, 0.5, "berry", c)
        cyl(f"Arm roll.{s}", s * 0.62, -0.05, 0.92, 0.17, 1.12, "Y", "berry", c, verts=12)
        box(f"Wing.{s}", s * 0.6, 0.34, 1.15, 0.16, 0.5, 0.8, "berry", c)
        for y in (-0.48, 0.45):
            cone(f"Foot.{s}.{y}", s * 0.55, y, 0.06, 0.05, 0.08, 0.13, "gold", c, verts=8)
    for k in range(9):
        sphere(f"Button.{k}", -0.36 + (k % 3) * 0.36, 0.38 + 0.02 * (k // 3), 0.95 + (k // 3) * 0.34, 0.035, "gold", c, segments=6, rings=4)


def santa_figure(c):
    """The big man himself, sitting back with his boots out and a mug on his knee. Sits on santa_armchair (same origin). Faces -Y."""
    sphere("Belly", 0, -0.02, 1.1, 0.52, "berry", c, segments=18, rings=12, scale=(1.02, 0.98, 0.95))
    sphere("Chest", 0, 0.12, 1.45, 0.42, "berry", c, segments=16, rings=10, scale=(1.1, 0.85, 0.95))
    torus("Belt", 0, -0.02, 1.0, 0.51, 0.06, "ink", c, segments=(22, 6), rot=(0.12, 0, 0))
    box("Buckle", 0, -0.56, 0.96, 0.24, 0.06, 0.18, "gold", c, rot=(0.1, 0, 0))
    box("Buckle in", 0, -0.59, 1.0, 0.13, 0.04, 0.1, "ink", c, rot=(0.1, 0, 0))
    for k in range(3):
        sphere(f"Fur.{k}", 0, -0.5 + 0.055 * k * k, 1.2 + k * 0.17, 0.085, "snow", c, segments=8, rings=6)
    for s in (-1, 1):
        limb(f"Thigh.{s}", (s * 0.24, -0.1, 0.8), (s * 0.3, -0.72, 0.78), 0.23, 0.19, "berry", c, verts=12)
        limb(f"Shin.{s}", (s * 0.3, -0.72, 0.76), (s * 0.34, -0.98, 0.32), 0.17, 0.14, "berry", c, verts=12)
        torus(f"Boot trim.{s}", s * 0.335, -0.95, 0.4, 0.15, 0.06, "snow", c, rot=(-0.5, 0, 0), segments=(12, 6))
        limb(f"Boot.{s}", (s * 0.335, -0.96, 0.38), (s * 0.35, -1.05, 0.1), 0.145, 0.13, "ink", c, verts=11)
        sphere(f"Boot toe.{s}", s * 0.36, -1.2, 0.1, 0.14, "ink", c, segments=10, rings=6, scale=(0.95, 1.6, 0.75))
        limb(f"Upper arm.{s}", (s * 0.42, 0.12, 1.62), (s * 0.66, -0.1, 1.22), 0.17, 0.14, "berry", c, verts=11)
        end = (s * 0.42, -0.52, 1.16) if s > 0 else (-0.62, -0.42, 1.12)
        limb(f"Forearm.{s}", (s * 0.66, -0.1, 1.22), end, 0.14, 0.12, "berry", c, verts=11)
        torus(f"Cuff.{s}", end[0], end[1], end[2], 0.12, 0.05, "snow", c, rot=(math.pi / 2 - 0.2, 0, s * 0.4), segments=(12, 6))
        sphere(f"Mitten.{s}", end[0] - s * 0.03, end[1] - 0.12, end[2], 0.12, "wall_green", c, segments=10, rings=7)
        sphere(f"Eye.{s}", s * 0.1, -0.29, 2.02, 0.03, "ink", c, segments=7, rings=5)
        sphere(f"Brow.{s}", s * 0.11, -0.29, 2.1, 0.055, "white", c, segments=8, rings=5, scale=(1.5, 0.6, 0.5))
        sphere(f"Cheek.{s}", s * 0.17, -0.25, 1.92, 0.075, "cheek", c, segments=9, rings=6)
        sphere(f"Moustache.{s}", s * 0.1, -0.33, 1.84, 0.085, "white", c, segments=9, rings=6, scale=(1.6, 0.8, 0.75))
        sphere(f"Ear.{s}", s * 0.3, -0.02, 1.98, 0.06, "skin", c, segments=8, rings=5)
        torus(f"Glasses.{s}", s * 0.1, -0.32, 2.0, 0.065, 0.009, "gold", c, rot=(math.pi / 2, 0, 0), segments=(12, 4))
    sphere("Head", 0, -0.03, 1.98, 0.3, "skin", c, segments=16, rings=11, scale=(1, 0.95, 1.05))
    sphere("Nose", 0, -0.35, 1.94, 0.062, "cheek", c, segments=9, rings=6)
    for k, (x, y, z, r) in enumerate(((0, -0.26, 1.68, 0.2), (-0.17, -0.2, 1.76, 0.15), (0.17, -0.2, 1.76, 0.15), (0, -0.34, 1.5, 0.17), (-0.13, -0.32, 1.58, 0.14), (0.13, -0.32, 1.58, 0.14), (0, -0.4, 1.34, 0.12),
                                      (-0.27, -0.05, 1.86, 0.11), (0.27, -0.05, 1.86, 0.11))):
        sphere(f"Beard.{k}", x, y, z, r, "white", c, segments=10, rings=7)
    torus("Hat trim", 0, 0.0, 2.2, 0.27, 0.075, "snow", c, rot=(-0.12, 0, 0), segments=(18, 7))
    cone("Hat", 0.02, 0.05, 2.42, 0.27, 0.13, 0.42, "berry", c, verts=14, rot=(-0.15, 0.1, 0))
    limb("Hat fold", (0.06, 0.09, 2.6), (0.34, 0.14, 2.42), 0.14, 0.05, "berry", c, verts=11)
    sphere("Hat bobble", 0.37, 0.14, 2.37, 0.09, "snow", c, segments=9, rings=6)
    cyl("Mug", 0.4, -0.72, 1.18, 0.08, 0.17, "Z", "wall_green", c, verts=12)
    disc("Mug cocoa", 0.4, -0.72, 1.26, 0.07, 0.07, 0.01, "stout", c, verts=12)


def mrs_claus(c):
    """Mrs Claus with a tray of cookies, 1.75 m, facing -Y."""
    cone("Skirt", 0, 0, 0.5, 0.46, 0.24, 1.0, "berry", c, verts=18)
    torus("Hem", 0, 0, 0.05, 0.45, 0.05, "snow", c, segments=(20, 6))
    sphere("Body", 0, 0, 1.12, 0.27, "berry", c, segments=14, rings=9, scale=(1, 0.85, 1.05))
    box("Apron", 0, -0.27, 0.3, 0.42, 0.05, 0.75, "white", c, rot=(-0.22, 0, 0))
    box("Apron top", 0, -0.24, 0.98, 0.26, 0.04, 0.26, "white", c, rot=(0.05, 0, 0))
    bow(c, "Apron bow", 0, 0.25, 1.0, 0.7, "white")
    for s in (-1, 1):
        limb(f"Upper arm.{s}", (s * 0.24, 0, 1.28), (s * 0.34, -0.12, 1.02), 0.1, 0.08, "berry", c, verts=10)
        limb(f"Forearm.{s}", (s * 0.34, -0.12, 1.02), (s * 0.24, -0.42, 1.03), 0.08, 0.065, "berry", c, verts=10)
        sphere(f"Hand.{s}", s * 0.23, -0.46, 1.03, 0.06, "skin", c, segments=8, rings=6)
        sphere(f"Eye.{s}", s * 0.075, -0.215, 1.6, 0.022, "ink", c, segments=6, rings=4)
        sphere(f"Cheek.{s}", s * 0.11, -0.185, 1.53, 0.045, "cheek", c, segments=8, rings=5)
        torus(f"Glasses.{s}", s * 0.075, -0.235, 1.595, 0.05, 0.007, "gold", c, rot=(math.pi / 2, 0, 0), segments=(12, 4))
        sphere(f"Hair.{s}", s * 0.17, 0.0, 1.63, 0.12, "white", c, segments=9, rings=6)
    torus("Collar", 0, 0, 1.37, 0.12, 0.04, "white", c, segments=(14, 6))
    sphere("Head", 0, -0.02, 1.57, 0.21, "skin", c, segments=14, rings=10)
    sphere("Nose", 0, -0.24, 1.55, 0.035, "cheek", c, segments=7, rings=5)
    sphere("Hair top", 0, 0.03, 1.68, 0.2, "white", c, segments=12, rings=8, scale=(1.08, 1, 0.75))
    sphere("Bun", 0, 0.08, 1.86, 0.12, "white", c, segments=10, rings=7)
    sphere("Holly", 0.1, -0.1, 1.82, 0.05, "pine", c, segments=7, rings=5)
    sphere("Holly berry", 0.1, -0.15, 1.83, 0.025, "berry", c, segments=6, rings=4)
    box("Tray", 0, -0.55, 1.05, 0.62, 0.36, 0.03, "steel", c)
    for k in range(8):
        cyl(f"Cookie.{k}", -0.22 + (k % 4) * 0.147, -0.63 + (k // 4) * 0.16, 1.095, 0.06, 0.025, "Z", ("bear_light", "bear_fur")[k % 2], c, verts=9)


def santa_tree(c):
    """The tree in Santa's hall: 5.4 m, thick with baubles, ribbon and lights, a train track round its foot."""
    cyl("Trunk", 0, 0, 0.35, 0.2, 0.7, "Z", "log_dark", c, verts=10)
    levels = 7
    for k in range(levels):
        z, r = 0.55 + k * 0.66, 1.65 * (1 - k / (levels + 0.6))
        cone(f"Bough.{k}", 0, 0, z + 0.45, r, r * 0.3, 0.95, "pine" if k % 2 else "pine_dark", c, verts=15, rot=(0, 0, k * 0.5))
        for j in range(9 - k):
            a = j * TAU / (9 - k) + k * 0.7
            sphere(f"Bauble.{k}.{j}", math.cos(a) * r * 0.93, math.sin(a) * r * 0.93, z + 0.03, 0.095, ("berry", "gold", "silver", "gift_a")[(j + k) % 4], c, segments=9, rings=6)
    for k in range(90):
        t = k / 90
        z = 0.6 + t * 4.5
        r = 1.66 * (1 - (z - 0.55) / 5.05) + 0.05
        a = t * TAU * 7
        sphere(f"Bulb.{k}", math.cos(a) * r, math.sin(a) * r, z, 0.045, BULBS[k % 4], c, segments=5, rings=4)
    for k in range(5):
        a = math.pi / 2 + k * TAU / 5
        cone(f"Star.{k}", math.cos(a) * 0.2, 0, 5.35 + math.sin(a) * 0.2, 0.12, 0, 0.34, "star_glow", c, verts=4, rot=(0, math.pi / 2 - a, 0))
    sphere("Star heart", 0, 0, 5.35, 0.14, "star_glow", c, segments=8, rings=6)
    torus("Skirt", 0, 0, 0.04, 0.95, 0.09, "snow", c, segments=(22, 6))
    disc("Skirt cloth", 0, 0, 0.0, 0.95, 0.95, 0.03, "berry", c, verts=22)
    for r in (1.62, 1.78):
        torus(f"Rail.{r}", 0, 0, 0.045, r, 0.014, "steel", c, segments=(40, 4))
    for k in range(40):
        a = k * TAU / 40
        box(f"Sleeper.{k}", math.cos(a) * 1.7, math.sin(a) * 1.7, 0.005, 0.28, 0.07, 0.03, "log_dark", c, rot=(0, 0, a))


MODELS = {
    "village_santa_house": (village_santa_house, True, False), "village_santa_lights": (village_santa_lights, False, True),
    "yard_nutcracker": (yard_nutcracker, True, False), "village_snow_globe": (village_snow_globe, True, False),
    "yard_topiary": (yard_topiary, True, False), "yard_rocking_chair": (yard_rocking_chair, True, False),
    "yard_gift_pile": (yard_gift_pile, True, False), "yard_mailbox": (yard_mailbox, True, False),
    "village_cottage_red": (village_elf_cottage("wall_red", "wall_green"), True, False),
    "village_cottage_cream": (village_elf_cottage("wall_cream", "berry"), True, False),
    "village_cottage_blue": (village_elf_cottage("wall_blue", "gold"), True, False),
    "village_gingerbread": (village_gingerbread, True, False), "village_bunkhouse": (village_bunkhouse, True, False),
    "village_stump_house": (village_stump_house, True, False),
    "village_reindeer_quarters": (village_reindeer_quarters, True, False), "quarters_room": (quarters_room, True, False),
    "santa_hall": (santa_hall, True, False), "santa_armchair": (santa_armchair, True, False), "santa_figure": (santa_figure, False, True),
    "mrs_claus": (mrs_claus, True, False), "santa_tree": (santa_tree, True, False),
    **town_decor.MODELS, **room_decor.MODELS, **fancy_arches.MODELS, **furniture.MODELS,
}


def main():
    argv = sys.argv[sys.argv.index("--") + 1:]
    out_dir = os.path.abspath(argv[0])
    for name in argv[1:] or list(MODELS):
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
