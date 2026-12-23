"""
The Tipsy Reindeer's clutter, inside and out: everything that makes it look lived in. Used by make_winter_models.py
(tavern_room, village_tavern); the instruments here are models of their own.
"""
import math
import random

from helpers import box, cone, cyl, disc, sphere, torus
from make_models import limb

TAU = math.pi * 2
BULBS = ("bulb_yellow", "lamp_red", "bulb_blue", "lamp_green")


def _string(c, name, p0, p1, sag, n, r=0.05):
    for k in range(n):
        t = k / (n - 1)
        x, y, z = (a + (b - a) * t for a, b in zip(p0, p1))
        z -= sag * 4 * t * (1 - t)
        sphere(f"{name}.{k}", x, y, z, r, BULBS[k % 4], c, segments=5, rings=4)
        if k:
            limb(f"{name} wire.{k}", last, (x, y, z), 0.007, 0.007, "ink", c, verts=3)
        last = (x, y, z)


def _wreath(c, name, x, y, z, r, axis="Y"):
    rot = (math.pi / 2, 0, 0) if axis == "Y" else (0, math.pi / 2, 0)
    torus(name, x, y, z, r, r * 0.28, "pine", c, rot=rot, segments=(14, 6))
    for k in range(7):
        a = k * TAU / 7
        d = (math.cos(a) * r, 0) if axis == "Y" else (0, math.cos(a) * r)
        sphere(f"{name} berry.{k}", x + d[0] - (0 if axis == "Y" else r * 0.25), y + d[1] - (r * 0.25 if axis == "Y" else 0), z + math.sin(a) * r, r * 0.11, "berry", c, segments=5, rings=4)


def _picture(c, name, x, y, z, w, h, paint, wall):
    """A framed picture on the back/front wall (wall = -1 faces -Y, 1 faces +Y) with a simple scene painted in it."""
    box(f"{name} frame", x, y, z, w + 0.1, 0.05, h + 0.1, "gold", c)
    box(f"{name} sky", x, y + wall * 0.03, z + 0.05, w, 0.03, h, paint, c)
    box(f"{name} snow", x, y + wall * 0.05, z + 0.05, w, 0.02, h * 0.32, "snow", c)


def room(c):
    """The taproom's detail. The room is 11 x 8 (x -5.5..5.5, y -4..4), 3.2 m high: hearth back left, bar back right, door front."""
    rng = random.Random(77)
    # --- overhead: strings of lights from wall to wall, and tankards hanging over the bar
    for k, (x0, x1) in enumerate(((-5.3, 5.3), (-5.3, 5.3), (5.3, -5.3))):
        y0, y1 = ((-3.6, 0.4), (0.2, -3.4), (-1.6, -1.2))[k]
        _string(c, f"Fairy {k}", (x0, y0, 2.93), (x1, y1, 2.93), 0.42, 27)
    box("Mug rail", 2.3, 2.0, 2.52, 5.8, 0.1, 0.08, "frame", c)
    for x in (-0.4, 2.3, 5.0):
        box(f"Mug rail hanger.{x}", x, 2.0, 2.6, 0.06, 0.06, 0.45, "frame", c)
    for k in range(17):
        x = -0.35 + k * 0.33
        m = ("log", "gold", "berry", "steel", "pine")[k % 5]
        cyl(f"Hung mug.{k}", x, 2.0, 2.36, 0.065, 0.15, "Z", m, c, verts=9)
        torus(f"Hung handle.{k}", x + 0.08, 2.0, 2.37, 0.04, 0.012, m, c, rot=(math.pi / 2, 0, 0), segments=(8, 4))
    for k in range(9):  # a garland along the bar front, with bows
        x = -0.45 + k * 0.7
        for j in range(4):
            t = j / 4
            sphere(f"Bar garland.{k}.{j}", x + t * 0.7 - 0.05, 1.93, 0.74 - 0.35 * 0.4 * 4 * t * (1 - t), 0.075, "pine", c, segments=6, rings=4)
        sphere(f"Bar bauble.{k}", x - 0.05, 1.88, 0.68, 0.055, ("berry", "gold")[k % 2], c, segments=7, rings=5)
    # --- on the bar and behind it
    for k, (x, m) in enumerate(((0.75, "bear_fur"), (4.95, "gold"))):
        cyl(f"Bar jar.{k}", x, 2.35, 0.98, 0.1, 0.24, "Z", "jar", c, verts=10)
        for j in range(5):
            sphere(f"Jar sweet.{k}.{j}", x + 0.05 * math.cos(j * 2), 2.35 + 0.05 * math.sin(j * 2), 0.9 + j * 0.04, 0.035, m if j % 2 else "berry", c, segments=5, rings=4)
        cyl(f"Bar jar lid.{k}", x, 2.35, 1.12, 0.105, 0.03, "Z", "iron", c, verts=10)
    disc("Pretzel plate", 1.9, 2.2, 0.85, 0.2, 0.2, 0.025, "snow", c, verts=14)
    for k in range(3):
        torus(f"Pretzel.{k}", 1.84 + k * 0.06, 2.18 + 0.04 * (k % 2), 0.9 + k * 0.02, 0.07, 0.018, "bear_fur", c, segments=(10, 4))
    for k in range(3):  # taps with candy-cane handles
        x = 2.75 + k * 0.28
        cyl(f"Tap post.{k}", x, 2.42, 1.0, 0.035, 0.3, "Z", "gold", c, verts=8)
        cyl(f"Tap spout.{k}", x, 2.33, 1.1, 0.02, 0.16, "Y", "gold", c, verts=6)
        for j in range(4):
            cyl(f"Tap handle.{k}.{j}", x, 2.42, 1.19 + j * 0.05, 0.028, 0.05, "Z", "berry" if j % 2 else "white", c, verts=7)
    box("Till", 5.0, 2.55, 0.85, 0.42, 0.34, 0.3, "berry", c)
    box("Till keys", 5.0, 2.36, 0.92, 0.32, 0.08, 0.08, "gold", c, rot=(0.5, 0, 0))
    box("Till bell plate", 5.0, 2.55, 1.15, 0.34, 0.1, 0.16, "gold", c)
    # the chalkboard over the bottles, and gingerbread houses along the back shelf
    box("Chalkboard frame", 2.4, 3.93, 2.62, 2.3, 0.05, 0.5, "frame", c)
    box("Chalkboard", 2.4, 3.89, 2.66, 2.18, 0.03, 0.42, "ink", c)
    for k in range(4):
        box(f"Chalk line.{k}", 1.75 + (k % 2) * 1.05, 3.865, 2.76 + (k // 2) * 0.16, 0.72, 0.01, 0.035, "snow", c)
        sphere(f"Chalk mug.{k}", 1.44 + (k % 2) * 1.05 - 0.04, 3.865, 2.78 + (k // 2) * 0.16, 0.035, ("gold", "berry", "white", "lamp_green")[k], c, segments=6, rings=4)
    # --- the hearth: a pot on a hook, logs, a gingerbread village and candles on the mantel, a rug
    cyl("Pot hook", -3.0, 2.95, 1.05, 0.012, 0.5, "Z", "iron", c, verts=4)
    sphere("Pot", -3.0, 2.95, 0.68, 0.17, "iron", c, segments=10, rings=7, scale=(1, 1, 0.85))
    for k in range(9):
        cyl(f"Log.{k}", -4.86 + (k % 3) * 0.17 + 0.08 * (k // 3 % 2), 3.05, 0.09 + (k // 3) * 0.15, 0.08, 0.7, "Y", ("log", "log_dark", "log_end")[k % 3], c, verts=8)
    for k in range(4):
        x = -4.35 + k * 0.56
        s = 0.17 + 0.03 * (k % 2)
        box(f"Mantel house.{k}", x, 3.0, 1.45, s, s, s, "bear_fur", c)
        for d in (-1, 1):
            box(f"Mantel roof.{k}.{d}", x + d * s * 0.3, 3.0, 1.45 + s * 1.1, s * 0.8, s * 1.15, 0.03, "snow", c, rot=(0, d * 0.75, 0))
        box(f"Mantel window.{k}", x, 3.0 - s / 2 - 0.004, 1.45 + s * 0.35, s * 0.35, 0.01, s * 0.35, "window_glow", c)
    for k, (rx, ry, m) in enumerate(((1.35, 0.85, "rug_b"), (1.2, 0.73, "rug_a"), (0.85, 0.5, "rug_c"), (0.45, 0.26, "rug_b"))):
        disc(f"Hearth rug.{k}", -3.4, 1.65, k * 0.002, rx, ry, 0.006, m, c)
    # an old reindeer asleep on it, legs tucked, nose on the edge
    sphere("Sleeper body", -3.75, 1.75, 0.2, 0.3, "deer", c, segments=12, rings=8, scale=(1.5, 0.95, 0.75))
    sphere("Sleeper rump", -4.1, 1.8, 0.2, 0.24, "deer", c, segments=10, rings=7, scale=(1, 1, 0.85))
    limb("Sleeper neck", (-3.4, 1.7, 0.28), (-3.05, 1.55, 0.2), 0.14, 0.1, "deer", c)
    sphere("Sleeper head", -2.92, 1.5, 0.15, 0.11, "deer", c, segments=9, rings=6, scale=(1.4, 0.9, 0.85))
    sphere("Sleeper muzzle", -2.76, 1.46, 0.12, 0.065, "deer_light", c, segments=8, rings=5)
    sphere("Sleeper nose", -2.7, 1.44, 0.135, 0.03, "lamp_red", c, segments=7, rings=5)
    for s in (-1, 1):
        limb(f"Sleeper antler.{s}", (-3.0, 1.52 + s * 0.05, 0.25), (-3.16, 1.52 + s * 0.22, 0.52), 0.02, 0.012, "antler", c, verts=5)
        limb(f"Sleeper tine.{s}", (-3.08, 1.52 + s * 0.13, 0.38), (-2.96, 1.52 + s * 0.2, 0.52), 0.014, 0.008, "antler", c, verts=5)
        limb(f"Sleeper leg.{s}", (-3.6, 1.5, 0.1), (-3.35 + s * 0.12, 1.36, 0.05), 0.05, 0.035, "deer", c)
    torus("Sleeper scarf", -3.28, 1.65, 0.26, 0.13, 0.04, "berry", c, rot=(0, 1.1, 0.3), segments=(12, 5))
    # --- walls: pictures, snowshoes, skis, sconces, a dartboard, hats on pegs, wreaths, curtains
    _picture(c, "Sleigh picture", -1.35, 3.93, 1.65, 0.75, 0.55, "wall_blue", -1)
    sphere("Painted moon", -1.15, 3.87, 2.05, 0.06, "lamp_glow", c, segments=7, rings=5, scale=(1, 0.2, 1))
    for k in range(3):
        cone(f"Painted tree.{k}", -1.6 + k * 0.17, 3.86, 1.86, 0.06, 0, 0.18, "pine", c, verts=4)
    for s in (-1, 1):  # crossed skis and snowshoes on the left wall
        box(f"Ski.{s}", -5.4, 0.55, 1.25, 0.03, 0.09, 1.75, ("berry", "wall_blue")[s > 0], c, rot=(s * 0.5, 0, 0))
        torus(f"Snowshoe.{s}", -5.4, -1.4 + s * 0.24, 1.95, 0.19, 0.02, "log", c, rot=(0, math.pi / 2, 0), scale=(1, 0.75, 1.5), segments=(14, 4))
        for k in range(3):
            box(f"Snowshoe lace.{s}.{k}", -5.4, -1.4 + s * 0.24, 1.76 + k * 0.18, 0.015, 0.27, 0.015, "burlap", c)
    cyl("Dartboard", -5.42, -2.75, 1.85, 0.3, 0.05, "X", "ink", c, verts=20)
    for k, (r, m) in enumerate(((0.26, "wall_cream"), (0.18, "berry"), (0.11, "wall_cream"), (0.045, "berry"))):
        cyl(f"Dart ring.{k}", -5.39 + k * 0.004, -2.75, 1.85, r, 0.02, "X", m, c, verts=20)
    box("Dart memo", -5.36, -2.72, 1.8, 0.012, 0.2, 0.24, "white", c, rot=(0.12, 0, 0))  # somebody has pinned up a memo
    for k, (y, z) in enumerate(((-2.7, 1.95), (-2.8, 1.9), (-2.68, 1.84))):
        cyl(f"Dart.{k}", -5.27, y, z, 0.008, 0.16, "X", "steel", c, verts=5)
        cone(f"Dart flight.{k}", -5.18, y, z, 0.03, 0.0, 0.06, ("berry", "pine", "gold")[k], c, verts=4, rot=(0, -math.pi / 2, 0))
    box("Peg rail", 1.55, -3.93, 1.72, 1.1, 0.05, 0.1, "frame", c)
    for k in range(4):
        x = 1.15 + k * 0.27
        cone(f"Peg hat.{k}", x, -3.82, 1.66, 0.11, 0.02, 0.3, ("berry", "pine", "gift_a", "gold")[k], c, verts=9, rot=(-0.25, 0, 0))
        torus(f"Peg hat trim.{k}", x, -3.8, 1.53, 0.1, 0.03, "snow", c, segments=(10, 5))
    for x in (-3.2, 3.2):  # curtains and candles at the windows
        for s in (-1, 1):
            for k in range(3):
                cyl(f"Curtain.{x}.{s}.{k}", x + s * (0.68 + k * 0.1), -3.87, 1.8, 0.06, 1.3, "Z", "berry" if k % 2 else "wall_red", c, verts=7)
            box(f"Curtain tie.{x}.{s}", x + s * 0.78, -3.8, 1.62, 0.34, 0.08, 0.07, "gold", c)
        cyl(f"Curtain rail.{x}", x, -3.86, 2.5, 0.025, 2.1, "X", "gold", c, verts=6)
        for k in range(3):
            cyl(f"Sill candle.{x}.{k}", x - 0.4 + k * 0.4, -3.86, 1.36 + 0.03 * (k % 2), 0.03, 0.18, "Z", "snow", c, verts=7)
            cone(f"Sill flame.{x}.{k}", x - 0.4 + k * 0.4, -3.86, 1.5 + 0.03 * (k % 2), 0.018, 0, 0.08, "flame_core", c, verts=5)
    for k, (x, y, axis) in enumerate(((-5.4, 2.0, "X"), (-5.4, -0.45, "X"), (5.4, 1.35, "X"), (-1.35, -3.92, "Y"))):  # sconces
        dx, dy = (0.14 if x < 0 else -0.14, 0) if axis == "X" else (0, 0.14)
        box(f"Sconce plate.{k}", x, y, 1.72, 0.05 if axis == "X" else 0.12, 0.12 if axis == "X" else 0.05, 0.3, "gold", c)
        cyl(f"Sconce cup.{k}", x + dx, y + dy, 1.8, 0.05, 0.04, "Z", "gold", c, verts=9)
        cyl(f"Sconce candle.{k}", x + dx, y + dy, 1.9, 0.026, 0.16, "Z", "snow", c, verts=7)
        cone(f"Sconce flame.{k}", x + dx, y + dy, 2.03, 0.02, 0, 0.1, "flame_core", c, verts=5)
    _wreath(c, "Wall wreath a", 0.0, -3.8, 2.55, 0.24)
    _wreath(c, "Wall wreath b", 5.38, -2.0, 2.15, 0.3, axis="X")
    box("Mistletoe string", 0, -2.9, 2.75, 0.01, 0.01, 0.35, "berry", c)
    for k in range(5):
        sphere(f"Mistletoe.{k}", 0.07 * math.cos(k * 1.26), -2.9 + 0.07 * math.sin(k * 1.26), 2.72, 0.07, "pine_light", c, segments=6, rings=4)
        sphere(f"Mistletoe berry.{k}", 0.09 * math.cos(k * 1.26 + 0.6), -2.9 + 0.09 * math.sin(k * 1.26 + 0.6), 2.67, 0.025, "white", c, segments=5, rings=4)
    # --- a little corner stage, front right, with a striped backcloth and footlights
    box("Stage", 4.4, -3.0, 0, 2.1, 1.9, 0.2, "plank_b", c)
    for k in range(6):
        box(f"Stage board.{k}", 3.52 + k * 0.35, -3.0, 0.2, 0.33, 1.88, 0.02, ("plank_a", "plank_c")[k % 2], c)
        box(f"Backcloth.{k}", 3.52 + k * 0.35, -3.9, 0.22, 0.35, 0.04, 2.3, ("berry", "wall_cream")[k % 2], c) if k > 2 else None
        sphere(f"Footlight.{k}", 3.52 + k * 0.35, -2.03, 0.26, 0.06, "lamp_glow", c, segments=7, rings=5)
        sphere(f"Footlight side.{k}", 3.33, -3.8 + k * 0.33, 0.26, 0.05, BULBS[k % 4], c, segments=6, rings=4)
    box("Stage sign", 5.42, -3.05, 2.0, 0.05, 1.2, 0.34, "frame", c)
    for k in range(5):
        sphere(f"Stage star.{k}", 5.37, -3.5 + k * 0.23, 2.17, 0.06, "star_glow", c, segments=6, rings=4)
    # --- barrels and crates in the corners
    for k, (x, y, z) in enumerate(((5.05, -1.05, 0), (5.05, -0.95, 0.75))):
        cyl(f"Corner keg.{k}", x, y - 0.35, z + 0.37, 0.3 - 0.05 * k, 0.74, "Z", "log", c, verts=12)
        for zz in (0.14, 0.6):
            cyl(f"Corner hoop.{k}.{zz}", x, y - 0.35, z + zz, 0.31 - 0.05 * k, 0.05, "Z", "gold", c, verts=12)
    for k in range(26):  # sawdust, crumbs and a few pine needles
        x, y = rng.uniform(-5, 5), rng.uniform(-3.4, 1.4)
        disc(f"Crumb.{k}", x, y, 0.001, rng.uniform(0.02, 0.05), rng.uniform(0.02, 0.05), 0.003, rng.choice(("straw", "pine", "bear_light")), c, verts=5)


def front(c):
    """The outside: 7.4 x 5.4, front at y -2.7. Garlands, lanterns, an awning over the door, a menu board, benches, crates and a lit
    outline round the gable."""
    y = -2.7
    rise, half, h = 2.5, 3.7, 2.6
    for s in (-1, 1):
        for k in range(17):  # lights up the gable, garland beneath them
            t = k / 16
            x, z = s * (half + 0.4) * (1 - t), h - 0.27 + (rise + 0.27) * t
            sphere(f"Gable bulb.{s}.{k}", x, y - 0.5, z + 0.02, 0.075, BULBS[k % 4], c, segments=6, rings=4)
            sphere(f"Gable pine.{s}.{k}", x, y - 0.42, z - 0.12, 0.14, "pine", c, segments=6, rings=4)
        # lanterns either side of the door, wreaths on the walls, firs in tubs
        box(f"Lantern arm.{s}", s * 0.95, y - 0.2, 2.15, 0.05, 0.36, 0.05, "iron", c)
        box(f"Lantern.{s}", s * 0.95, y - 0.34, 1.8, 0.2, 0.2, 0.27, "lamp_glow", c)
        box(f"Lantern cap.{s}", s * 0.95, y - 0.34, 2.07, 0.27, 0.27, 0.05, "iron", c)
        _wreath(c, f"Front wreath.{s}", s * 3.2, y - 0.14, 1.95, 0.26)
        cyl(f"Tub.{s}", s * 0.98, y - 0.95, 0.2, 0.24, 0.4, "Z", "berry", c, verts=11)
        for k in range(3):
            cone(f"Tub fir.{s}.{k}", s * 0.98, y - 0.95, 0.62 + k * 0.3, 0.32 - k * 0.08, 0.03, 0.42, "pine", c, verts=9)
        for k in range(7):
            a = k * 0.9
            sphere(f"Tub light.{s}.{k}", s * 0.98 + math.cos(a) * (0.29 - 0.03 * k), y - 0.95 + math.sin(a) * (0.29 - 0.03 * k), 0.5 + k * 0.11, 0.035, BULBS[k % 4], c, segments=5, rings=4)
        # window boxes
        box(f"Window box.{s}", s * 1.95, y - 0.2, 0.74, 1.25, 0.26, 0.2, "plank_a", c)
        for k in range(8):
            sphere(f"Box holly.{s}.{k}", s * 1.95 - 0.52 + k * 0.15, y - 0.24, 0.96, 0.1, "pine", c, segments=6, rings=4)
            if k % 2:
                sphere(f"Box berry.{s}.{k}", s * 1.95 - 0.52 + k * 0.15, y - 0.34, 0.98, 0.035, "berry", c, segments=5, rings=4)
    # a striped awning over the door
    for k in range(6):
        box(f"Awning.{k}", -0.75 + k * 0.3, y - 0.5, 2.42, 0.29, 1.0, 0.05, "berry" if k % 2 else "snow", c, rot=(0.3, 0, 0))
        cone(f"Awning tip.{k}", -0.75 + k * 0.3, y - 0.99, 2.22, 0.14, 0, 0.16, "berry" if k % 2 else "snow", c, verts=4, rot=(math.pi, 0, math.pi / 4))
    # the menu board out in the snow
    for s in (-1, 1):
        box(f"A board.{s}", 1.75, y - 1.65 + s * 0.14, 0, 0.62, 0.05, 0.95, "frame", c, rot=(s * 0.18, 0, 0))
    box("A board slate", 1.75, y - 1.84, 0.14, 0.5, 0.03, 0.7, "ink", c, rot=(-0.18, 0, 0))
    for k in range(4):
        box(f"A board chalk.{k}", 1.75, y - 1.85 + k * 0.022, 0.3 + k * 0.13, 0.34 - 0.05 * (k % 2), 0.02, 0.035, ("snow", "gold")[k == 3], c, rot=(-0.18, 0, 0))
    # crates of bottles and a sack by the barrels, a snowy woodpile at the other end
    for k in range(2):
        box(f"Crate.{k}", 2.45, y - 0.5, k * 0.34, 0.55, 0.42, 0.32, "plank_c", c, rot=(0, 0, 0.12 * k))
        for j in range(6):
            cyl(f"Crate bottle.{k}.{j}", 2.28 + (j % 3) * 0.17, y - 0.6 + (j // 3) * 0.2, k * 0.34 + 0.34, 0.045, 0.2, "Z", ("jar", "pine", "berry")[j % 3], c, verts=7) if k == 1 else None
    for k in range(10):
        cyl(f"Wood.{k}", -3.55 + (k % 4) * 0.2 + 0.1 * (k // 4 % 2), y - 0.4, 0.1 + (k // 4) * 0.17, 0.095, 0.62, "Y", ("log", "log_end", "log_dark")[k % 3], c, verts=8)
    box("Wood snow", -3.2, y - 0.4, 0.55, 0.85, 0.6, 0.09, "snow", c)
    # a sleeping cat on the bench
    sphere("Cat", -2.35, y - 0.5, 0.45, 0.13, "bulb_base", c, segments=9, rings=6, scale=(1.4, 1, 0.75))
    sphere("Cat head", -2.18, y - 0.56, 0.47, 0.075, "bulb_base", c, segments=8, rings=6)
    for s in (-1, 1):
        cone(f"Cat ear.{s}", -2.18 + s * 0.04, y - 0.57, 0.55, 0.025, 0, 0.05, "bulb_base", c, verts=4)
    # snow on the ground either side of the step
    for k in range(6):
        sphere(f"Front heap.{k}", (-3.3, -2.0, -1.5, 1.4, 2.3, 3.6)[k], y - 0.25, 0, 0.4, "snow", c, segments=8, rings=5, scale=(1.4, 0.9, 0.45))


def elf_accordion(c):
    """A squeezebox hugged to the chest (elf rest pose, chest bone)."""
    for s in (-1, 1):
        box(f"End.{s}", s * 0.13, -0.24, 0.34, 0.07, 0.13, 0.22, "berry", c, rot=(0, 0, s * 0.18))
        for k in range(3):
            sphere(f"Key.{s}.{k}", s * 0.16, -0.31, 0.38 + k * 0.06, 0.014, "white", c, segments=5, rings=4)
    for k in range(6):
        box(f"Bellows.{k}", -0.08 + k * 0.032, -0.25, 0.35, 0.014, 0.13, 0.2, "ink" if k % 2 else "gold", c)


def elf_drum(c):
    """A little drum slung at the belly (elf rest pose, chest bone)."""
    cyl("Drum", 0, -0.29, 0.36, 0.13, 0.15, "Z", "wall_blue", c, verts=14)
    for z in (0.29, 0.43):
        cyl(f"Rim.{z}", 0, -0.29, z, 0.137, 0.025, "Z", "gold", c, verts=14)
    disc("Skin", 0, -0.29, 0.436, 0.125, 0.125, 0.01, "white", c, verts=14)
    for s in (-1, 1):
        limb(f"Strap.{s}", (s * 0.11, -0.2, 0.4), (s * 0.08, -0.05, 0.62), 0.012, 0.012, "boot", c, verts=4)


def elf_fiddle(c):
    """A fiddle tucked under the chin (elf rest pose, chest bone)."""
    sphere("Body low", 0.13, -0.21, 0.55, 0.075, "bear_fur", c, segments=9, rings=6, scale=(1, 1.2, 0.4))
    sphere("Body high", 0.18, -0.31, 0.56, 0.06, "bear_fur", c, segments=9, rings=6, scale=(1, 1.1, 0.4))
    limb("Neck", (0.2, -0.36, 0.565), (0.26, -0.52, 0.58), 0.014, 0.01, "ink", c, verts=5)
    limb("Bow", (-0.08, -0.36, 0.6), (0.38, -0.27, 0.6), 0.007, 0.007, "white", c, verts=4)
