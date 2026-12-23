"""
Furniture for Santa's house (furn_* models), built by make_northpole_models.py and placed by northpole.json. Everything stands on the
floor at its own origin and faces -Y (Blender's front). Sizes are for elves to look up at: this is Santa's furniture.
"""
import math

from helpers import box, cone, cyl, disc, sphere, torus
from make_models import limb

TAU = math.pi * 2


def soft(c, name, x, y, z, w, d, h, mat):
    """A plump cushion: a box with rounded rolls along its long edges."""
    box(name, x, y, z, w - 0.06, d - 0.06, h, mat, c)
    r = h / 2
    for s in (-1, 1):
        cyl(f"{name} roll y.{s}", x, y + s * (d / 2 - r * 0.7), z + r, r * 0.98, w - 0.08, "X", mat, c, verts=10)
        cyl(f"{name} roll x.{s}", x + s * (w / 2 - r * 0.7), y, z + r, r * 0.96, d - 0.08, "Y", mat, c, verts=10)


def foot(c, name, x, y, h=0.12):
    cone(name, x, y, h / 2, 0.035, 0.055, h, "gold", c, verts=8)


def throw(c, name, x, y, z, w, d):
    """A knitted throw lying over something: bands of colour and a fringe towards -Y."""
    for k in range(6):
        box(f"{name}.{k}", x, y - d / 2 + (k + 0.5) * d / 6, z, w, d / 6, 0.02, ("berry", "snow", "pine")[k % 3], c)


def mug(c, name, x, y, z, mat="berry"):
    cyl(name, x, y, z + 0.06, 0.05, 0.12, "Z", mat, c, verts=10)
    disc(f"{name} cocoa", x, y, z + 0.115, 0.043, 0.043, 0.008, "stout", c, verts=10)
    for k in range(3):
        sphere(f"{name} marshmallow.{k}", x + 0.02 * math.cos(k * 2.1), y + 0.02 * math.sin(k * 2.1), z + 0.128, 0.014, "white", c, segments=5, rings=3)
    torus(f"{name} handle", x + 0.06, y, z + 0.06, 0.028, 0.009, mat, c, rot=(math.pi / 2, 0, 0), segments=(8, 4))


def lampshade(c, x, y, z, r=0.2):
    cone("Shade", x, y, z, r, r * 0.6, r * 1.2, "window_glow", c, verts=14)
    torus("Shade rim", x, y, z - r * 0.6, r, 0.014, "berry", c, segments=(14, 4))
    torus("Shade top", x, y, z + r * 0.6, r * 0.6, 0.012, "berry", c, segments=(14, 4))
    for k in range(7):
        a = k * TAU / 7
        sphere(f"Shade tassel.{k}", x + math.cos(a) * r, y + math.sin(a) * r, z - r * 0.6 - 0.035, 0.018, "gold", c, segments=5, rings=3)


def furn_sofa(c):
    """A big squashy red sofa, 2.3 x 1.0, with cushions and a knitted throw."""
    box("Base", 0, 0, 0.12, 2.1, 0.9, 0.24, "berry", c)
    for s in (-1, 1):
        soft(c, f"Seat.{s}", s * 0.46, -0.06, 0.34, 0.92, 0.78, 0.2, "wall_red")
        box(f"Arm.{s}", s * 1.02, -0.02, 0.12, 0.24, 0.94, 0.5, "berry", c)
        cyl(f"Arm roll.{s}", s * 1.03, -0.02, 0.66, 0.15, 0.96, "Y", "berry", c, verts=14)
        cyl(f"Arm button.{s}", s * 1.03, -0.51, 0.66, 0.06, 0.03, "Y", "gold", c, verts=10)
        soft(c, f"Back pad.{s}", s * 0.46, 0.27, 0.5, 0.9, 0.24, 0.42, "wall_red")
        for y in (-0.38, 0.36):
            foot(c, f"Foot.{s}.{y}", s * 0.95, y)
    box("Back", 0, 0.4, 0.12, 2.1, 0.2, 0.86, "berry", c)
    cyl("Back roll", 0, 0.4, 1.0, 0.12, 2.12, "X", "berry", c, verts=14)
    for s, m, t in ((-1, "wall_green", 0.35), (1, "crate_light", -0.3)):
        box(f"Cushion.{s}", s * 0.68, 0.02, 0.55, 0.38, 0.14, 0.36, m, c, rot=(-0.35, t, 0))
        sphere(f"Cushion star.{s}", s * 0.68, -0.09, 0.75, 0.06, "gold", c, segments=7, rings=5, scale=(1, 0.4, 1))
    throw(c, "Throw", 0.05, -0.12, 0.55, 0.55, 0.72)
    for k in range(4):  # over the front edge
        box(f"Throw fall.{k}", 0.05, -0.475, 0.5 - k * 0.075, 0.55, 0.02, 0.075, ("berry", "snow", "pine")[(5 - k) % 3], c)
    for k in range(9):
        box(f"Throw fringe.{k}", -0.2 + k * 0.0625, -0.475, 0.2, 0.02, 0.014, 0.08, "crate_light", c)


def furn_wing_chair(c):
    """Mrs Claus's green wing chair, 0.95 wide, with a cream cushion."""
    box("Base", 0, 0, 0.12, 0.8, 0.8, 0.24, "wall_green", c)
    soft(c, "Seat", 0, -0.05, 0.34, 0.68, 0.7, 0.18, "pine")
    box("Back", 0, 0.34, 0.3, 0.78, 0.18, 0.95, "wall_green", c, rot=(-0.1, 0, 0))
    cyl("Back roll", 0, 0.39, 1.24, 0.1, 0.78, "X", "wall_green", c, verts=12)
    for s in (-1, 1):
        box(f"Arm.{s}", s * 0.4, -0.02, 0.3, 0.16, 0.76, 0.32, "wall_green", c)
        cyl(f"Arm roll.{s}", s * 0.41, -0.02, 0.63, 0.1, 0.78, "Y", "wall_green", c, verts=12)
        box(f"Wing.{s}", s * 0.4, 0.2, 0.7, 0.1, 0.32, 0.5, "wall_green", c)
        for y in (-0.32, 0.3):
            foot(c, f"Foot.{s}.{y}", s * 0.34, y)
    for k in range(6):
        sphere(f"Button.{k}", -0.2 + (k % 3) * 0.2, 0.235 + 0.02 * (k // 3), 0.75 + (k // 3) * 0.26, 0.024, "gold", c, segments=6, rings=4)
    box("Cushion", 0, 0.1, 0.52, 0.42, 0.13, 0.36, "crate_light", c, rot=(-0.3, 0, 0))


def furn_coffee_table(c):
    """A low table, 1.3 x 0.7: cocoa for three, a plate of biscuits, a book and a candle."""
    box("Top", 0, 0, 0.42, 1.3, 0.7, 0.06, "bench_top", c)
    box("Shelf", 0, 0, 0.14, 1.1, 0.5, 0.03, "plank_c", c)
    for sx in (-1, 1):
        for sy in (-1, 1):
            cyl(f"Leg.{sx}.{sy}", sx * 0.56, sy * 0.27, 0.21, 0.04, 0.42, "Z", "log_dark", c, verts=9)
            sphere(f"Knob.{sx}.{sy}", sx * 0.56, sy * 0.27, 0.3, 0.055, "log_dark", c, segments=8, rings=5)
    box("Runner", 0, 0, 0.481, 0.34, 0.72, 0.008, "berry", c)
    mug(c, "Mug a", -0.45, -0.15, 0.48)
    mug(c, "Mug b", 0.42, -0.2, 0.48, "pine")
    mug(c, "Mug c", -0.38, 0.18, 0.48, "gold")
    disc("Plate", 0, 0, 0.489, 0.16, 0.16, 0.015, "snow", c, verts=16)
    for k in range(6):
        a = k * TAU / 6
        cyl(f"Biscuit.{k}", math.cos(a) * 0.085, math.sin(a) * 0.085, 0.515 + 0.012 * (k % 2), 0.045, 0.018, "Z", ("bear_fur", "bear_light")[k % 2], c, verts=8)
    box("Book", 0.42, 0.16, 0.48, 0.24, 0.18, 0.05, "wall_blue", c, rot=(0, 0, 0.3))
    for k in range(3):
        box(f"Shelf book.{k}", -0.3 + 0.02 * k, 0, 0.17 + k * 0.05, 0.3, 0.22, 0.045, ("berry", "gold", "pine")[k], c, rot=(0, 0, 0.1 * k))


def furn_side_table(c):
    """A small round table with a lamp, cocoa and Santa's spectacles case."""
    cyl("Top", 0, 0, 0.62, 0.27, 0.04, "Z", "bench_top", c, verts=18)
    cyl("Stem", 0, 0, 0.32, 0.035, 0.58, "Z", "log_dark", c, verts=9)
    for k in range(3):
        a = k * TAU / 3
        limb(f"Leg.{k}", (0, 0, 0.16), (math.cos(a) * 0.24, math.sin(a) * 0.24, 0.02), 0.03, 0.022, "log_dark", c, verts=6)
    disc("Doily", 0, 0, 0.64, 0.22, 0.22, 0.006, "snow", c, verts=12)
    cyl("Lamp foot", 0.02, 0.07, 0.67, 0.07, 0.05, "Z", "gold", c, verts=12)
    sphere("Lamp body", 0.02, 0.07, 0.76, 0.075, "berry", c, segments=10, rings=7)
    cyl("Lamp neck", 0.02, 0.07, 0.86, 0.015, 0.1, "Z", "gold", c, verts=6)
    lampshade(c, 0.02, 0.07, 0.98, 0.16)
    mug(c, "Cocoa", -0.12, -0.12, 0.645, "white")
    box("Case", 0.1, -0.16, 0.645, 0.13, 0.05, 0.03, "wall_blue", c, rot=(0, 0, 0.3))


def furn_floor_lamp(c):
    """A tall lamp with a candy-striped stem."""
    cyl("Foot", 0, 0, 0.03, 0.17, 0.06, "Z", "gold", c, verts=16)
    for k in range(12):
        cyl(f"Stem.{k}", 0, 0, 0.12 + k * 0.115, 0.027, 0.115, "Z", "berry" if k % 2 else "white", c, verts=9)
    lampshade(c, 0, 0, 1.6, 0.26)


def furn_piano(c):
    """An upright piano, 1.6 x 0.65 x 1.35, with a carol on the stand, candles, and a stool in front."""
    box("Case", 0, 0.12, 0, 1.6, 0.4, 1.3, "log_dark", c)
    box("Lid", 0, 0.1, 1.3, 1.68, 0.48, 0.05, "log", c)
    box("Key bed", 0, -0.2, 0.68, 1.6, 0.32, 0.09, "log", c)
    box("White keys", 0, -0.22, 0.77, 1.42, 0.24, 0.03, "white", c)
    for k in range(36):
        if k % 7 not in (2, 6):
            box(f"Black key.{k}", -0.69 + k * 0.0394 + 0.02, -0.17, 0.79, 0.02, 0.14, 0.025, "ink", c)
    for s in (-1, 1):
        box(f"Cheek.{s}", s * 0.76, -0.2, 0.68, 0.09, 0.34, 0.17, "log_dark", c)
        cyl(f"Leg.{s}", s * 0.72, -0.28, 0.34, 0.04, 0.68, "Z", "log", c, verts=9)
        box(f"Panel.{s}", s * 0.4, -0.085, 0.12, 0.62, 0.02, 0.48, "plank_b", c)
        cyl(f"Candle arm.{s}", s * 0.62, -0.12, 1.02, 0.045, 0.02, "Z", "gold", c, verts=10)
        cyl(f"Candle.{s}", s * 0.62, -0.12, 1.11, 0.02, 0.16, "Z", "snow", c, verts=8)
        cone(f"Flame.{s}", s * 0.62, -0.12, 1.23, 0.018, 0, 0.08, "flame_core", c, verts=6)
    box("Stand", 0, -0.12, 0.9, 0.62, 0.03, 0.05, "gold", c)
    for s in (-1, 1):
        box(f"Page.{s}", s * 0.13, -0.12, 0.94, 0.25, 0.012, 0.3, "white", c, rot=(-0.12, 0, s * 0.12))
        for k in range(4):
            box(f"Stave.{s}.{k}", s * 0.13, -0.132, 0.99 + k * 0.055, 0.19, 0.006, 0.008, "ink", c, rot=(-0.12, 0, s * 0.12))
    for k in range(3):
        cyl(f"Pedal.{k}", -0.1 + k * 0.1, -0.13, 0.05, 0.02, 0.12, "Y", "gold", c, verts=7)
    for k in range(9):  # greenery and a snow globe on top
        sphere(f"Pine.{k}", -0.66 + k * 0.11, 0.1, 1.37, 0.07, ("pine", "pine_dark")[k % 2], c, segments=6, rings=4, scale=(1.2, 1, 0.8))
        if k % 2:
            sphere(f"Pine berry.{k}", -0.66 + k * 0.11, 0.04, 1.41, 0.022, "berry", c, segments=5, rings=4)
    cyl("Globe foot", 0.5, 0.1, 1.38, 0.09, 0.07, "Z", "berry", c, verts=12)
    sphere("Globe", 0.5, 0.1, 1.49, 0.1, "ice", c, segments=12, rings=8)
    # the stool
    cyl("Stool seat", 0, -0.72, 0.5, 0.19, 0.08, "Z", "berry", c, verts=16)
    cyl("Stool stem", 0, -0.72, 0.28, 0.035, 0.4, "Z", "gold", c, verts=8)
    for k in range(3):
        a = k * TAU / 3 + 0.5
        limb(f"Stool leg.{k}", (0, -0.72, 0.16), (math.cos(a) * 0.19, -0.72 + math.sin(a) * 0.19, 0.02), 0.025, 0.02, "log_dark", c, verts=6)


def furn_clock(c):
    """A grandfather clock, 2.35 m high, that only counts down to one night."""
    box("Plinth", 0, 0, 0, 0.62, 0.42, 0.32, "log", c)
    box("Trunk", 0, 0, 0.32, 0.48, 0.34, 1.12, "log_dark", c)
    box("Glass", 0, -0.175, 0.42, 0.3, 0.02, 0.92, "ink", c)
    for s in (-1, 1):
        box(f"Glass frame.{s}", s * 0.16, -0.185, 0.4, 0.03, 0.03, 0.96, "gold", c)
        cyl(f"Weight.{s}", s * 0.075, -0.2, 0.98 - 0.12 * s, 0.03, 0.2, "Z", "gold", c, verts=9)
    limb("Pendulum", (0, -0.2, 1.3), (0.04, -0.2, 0.68), 0.008, 0.008, "gold", c, verts=5)
    cyl("Bob", 0.045, -0.205, 0.62, 0.075, 0.025, "Y", "gold", c, verts=16)
    box("Hood", 0, 0, 1.44, 0.6, 0.42, 0.62, "log", c)
    cyl("Face", 0, -0.215, 1.75, 0.23, 0.02, "Y", "snow", c, verts=22)
    torus("Face rim", 0, -0.22, 1.75, 0.235, 0.022, "gold", c, rot=(math.pi / 2, 0, 0), segments=(22, 5))
    for k in range(12):
        a = k * TAU / 12
        box(f"Hour.{k}", math.cos(a) * 0.185, -0.23, 1.74 + math.sin(a) * 0.185, 0.022, 0.01, 0.022, "berry" if k == 3 else "ink", c)
    limb("Hand a", (0, -0.235, 1.75), (-0.02, -0.235, 1.9), 0.012, 0.006, "ink", c, verts=4)
    limb("Hand b", (0, -0.235, 1.75), (-0.06, -0.235, 1.85), 0.014, 0.008, "ink", c, verts=4)
    for s in (-1, 1):  # a swan-neck top with a star
        limb(f"Swan.{s}", (s * 0.3, -0.05, 2.06), (s * 0.07, -0.05, 2.26), 0.05, 0.035, "log_dark", c, verts=8)
        sphere(f"Swan curl.{s}", s * 0.07, -0.05, 2.27, 0.055, "gold", c, segments=8, rings=6)
    sphere("Finial", 0, -0.05, 2.2, 0.06, "star_glow", c, segments=8, rings=6)


def furn_dresser(c):
    """A kitchen dresser, 1.9 x 0.5 x 2.2: cupboards below, plates, jugs and a gingerbread house on the shelves."""
    box("Cupboard", 0, 0, 0, 1.9, 0.5, 0.88, "wall_green", c)
    box("Counter", 0, -0.02, 0.88, 1.98, 0.56, 0.06, "bench_top", c)
    for k in range(3):
        x = -0.62 + k * 0.62
        box(f"Door.{k}", x, -0.255, 0.1, 0.52, 0.03, 0.46, "pine", c)
        box(f"Drawer.{k}", x, -0.255, 0.63, 0.52, 0.03, 0.18, "pine", c)
        sphere(f"Door knob.{k}", x + 0.19, -0.285, 0.35, 0.022, "gold", c, segments=7, rings=5)
        sphere(f"Drawer knob.{k}", x, -0.285, 0.72, 0.022, "gold", c, segments=7, rings=5)
    box("Back", 0, 0.2, 0.94, 1.86, 0.06, 1.2, "wall_green", c)
    for s in (-1, 1):
        box(f"Side.{s}", s * 0.92, 0.09, 0.94, 0.05, 0.28, 1.2, "wall_green", c)
    for n, z in enumerate((1.36, 1.74)):
        box(f"Shelf.{n}", 0, 0.08, z, 1.82, 0.26, 0.035, "bench_top", c)
    box("Cornice", 0, 0.06, 2.12, 2.0, 0.38, 0.08, "bench_top", c)
    for k in range(6):  # plates stood on edge
        cyl(f"Plate.{k}", -0.72 + k * 0.29, 0.14, 1.9, 0.12, 0.018, "Y", "snow", c, verts=16)
        cyl(f"Plate ring.{k}", -0.72 + k * 0.29, 0.128, 1.9, 0.08, 0.01, "Y", ("berry", "pine")[k % 2], c, verts=16)
    for k in range(5):
        x = -0.72 + k * 0.2
        cyl(f"Jar.{k}", x, 0.07, 1.48, 0.07, 0.18, "Z", ("jar", "bear_fur", "jar", "gold", "berry")[k], c, verts=10)
        cyl(f"Jar lid.{k}", x, 0.07, 1.585, 0.073, 0.03, "Z", ("berry", "gold")[k % 2], c, verts=10)
    for k in range(4):
        cyl(f"Hung mug.{k}", 0.3 + k * 0.16, 0.0, 1.28, 0.045, 0.1, "Z", ("berry", "white", "pine", "gold")[k], c, verts=9)
    # a gingerbread house and a bowl on the counter
    box("Ginger walls", 0.55, 0.02, 0.94, 0.3, 0.24, 0.18, "bear_fur", c)
    for s in (-1, 1):
        box(f"Ginger roof.{s}", 0.55 + s * 0.09, 0.02, 1.13, 0.25, 0.3, 0.03, "snow", c, rot=(0, s * 0.75, 0))
        box(f"Ginger window.{s}", 0.55 + s * 0.08, -0.103, 1.0, 0.06, 0.01, 0.06, "window_glow", c)
    for k in range(5):
        sphere(f"Ginger sweet.{k}", 0.43 + k * 0.06, -0.12, 1.12, 0.018, ("berry", "pine", "gold")[k % 3], c, segments=5, rings=4)
    cone("Bowl", -0.45, 0, 0.99, 0.09, 0.17, 0.1, "wall_blue", c, verts=14)
    for k in range(7):
        a = k * TAU / 6
        sphere(f"Orange.{k}", -0.45 + (math.cos(a) * 0.09 if k < 6 else 0), math.sin(a) * 0.09 if k < 6 else 0, 1.07 + (0.05 if k == 6 else 0), 0.05, "bulb_base" if k == 9 else "carrot", c, segments=7, rings=5)


def furn_counter(c):
    """The washing-up, 1.7 x 0.6: a sink with a pump, drying cups, a bread board, and a row of pans above."""
    box("Cupboard", 0, 0, 0, 1.7, 0.56, 0.86, "wall_green", c)
    box("Counter", 0, -0.01, 0.86, 1.76, 0.62, 0.06, "stone_c", c)
    box("Curtain rail", -0.4, -0.29, 0.78, 0.74, 0.02, 0.02, "gold", c)
    for k in range(7):
        cyl(f"Curtain.{k}", -0.7 + k * 0.1, -0.29, 0.42, 0.052, 0.72, "Z", "berry" if k % 2 else "snow", c, verts=7)
    for k in range(2):
        box(f"Door.{k}", 0.24 + k * 0.4, -0.285, 0.1, 0.35, 0.03, 0.66, "pine", c)
        sphere(f"Knob.{k}", 0.36 + k * 0.16, -0.31, 0.45, 0.022, "gold", c, segments=7, rings=5)
    box("Sink", -0.4, -0.02, 0.9, 0.62, 0.42, 0.06, "white", c)
    box("Water", -0.4, -0.02, 0.935, 0.52, 0.32, 0.03, "ice", c)
    for k in range(7):
        sphere(f"Suds.{k}", -0.56 + k * 0.055, -0.02 + 0.07 * math.sin(k * 2), 0.97, 0.045, "snow", c, segments=7, rings=5, scale=(1, 1, 0.6))
    cyl("Pump", -0.4, 0.22, 1.08, 0.035, 0.36, "Z", "gold", c, verts=9)
    limb("Spout", (-0.4, 0.22, 1.2), (-0.4, 0.04, 1.12), 0.025, 0.02, "gold", c, verts=7)
    limb("Handle", (-0.4, 0.22, 1.24), (-0.2, 0.22, 1.36), 0.016, 0.016, "gold", c, verts=6)
    for k in range(3):
        cyl(f"Cup.{k}", 0.05 + k * 0.13, 0.12, 0.97, 0.045, 0.1, "Z", ("berry", "white", "pine")[k], c, verts=9)
    box("Board", 0.6, -0.04, 0.92, 0.4, 0.28, 0.03, "plank_a", c)
    sphere("Loaf", 0.58, -0.04, 1.0, 0.09, "bear_light", c, segments=10, rings=7, scale=(1.6, 0.9, 0.8))
    for k in range(3):
        box(f"Loaf cut.{k}", 0.5 + k * 0.08, -0.04, 1.06, 0.015, 0.1, 0.02, "bear_fur", c, rot=(0, 0, 0.3))


def furn_chair(c):
    """A kitchen chair with a heart cut in its back and a tied-on cushion, 0.5 square."""
    box("Seat", 0, 0, 0.46, 0.5, 0.48, 0.05, "bench_top", c)
    box("Cushion", 0, -0.01, 0.51, 0.44, 0.42, 0.05, "berry", c)
    for sx in (-1, 1):
        limb(f"Front leg.{sx}", (sx * 0.2, -0.19, 0.46), (sx * 0.22, -0.21, 0), 0.028, 0.022, "log", c, verts=7)
        limb(f"Back leg.{sx}", (sx * 0.2, 0.19, 0.46), (sx * 0.22, 0.23, 0), 0.028, 0.022, "log", c, verts=7)
        limb(f"Back post.{sx}", (sx * 0.21, 0.2, 0.5), (sx * 0.23, 0.28, 1.1), 0.028, 0.026, "log", c, verts=7)
        sphere(f"Heart top.{sx}", sx * 0.045, 0.225, 0.94, 0.055, "berry", c, segments=8, rings=5, scale=(1, 0.4, 1))
        sphere(f"Post ball.{sx}", sx * 0.23, 0.28, 1.12, 0.04, "gold", c, segments=8, rings=5)
    box("Back board", 0, 0.255, 0.78, 0.42, 0.03, 0.28, "bench_top", c, rot=(-0.13, 0, 0))
    cone("Heart", 0, 0.225, 0.875, 0.0, 0.088, 0.12, "berry", c, verts=4, rot=(0, 0, math.pi / 4))


def furn_coat_stand(c):
    """The red coat, the hat, a scarf and the big black boots, by the door."""
    cyl("Post", 0, 0, 0.95, 0.03, 1.9, "Z", "log", c, verts=9)
    sphere("Knob", 0, 0, 1.92, 0.05, "gold", c, segments=8, rings=6)
    for k in range(3):
        a = k * TAU / 3
        limb(f"Foot.{k}", (0, 0, 0.18), (math.cos(a) * 0.24, math.sin(a) * 0.24, 0.02), 0.03, 0.025, "log", c, verts=6)
    for k in range(4):
        a = k * TAU / 4 + 0.4
        limb(f"Peg.{k}", (0, 0, 1.68), (math.cos(a) * 0.17, math.sin(a) * 0.17, 1.8), 0.018, 0.016, "gold", c, verts=6)
    cone("Coat", -0.09, -0.08, 1.12, 0.25, 0.09, 1.05, "berry", c, verts=11)
    torus("Coat hem", -0.09, -0.08, 0.61, 0.24, 0.05, "snow", c, segments=(12, 6))
    torus("Coat collar", -0.09, -0.08, 1.62, 0.095, 0.045, "snow", c, segments=(10, 5))
    box("Coat edge", -0.09, -0.27, 0.62, 0.07, 0.05, 1.0, "snow", c, rot=(-0.15, 0, 0))
    for s in (-1, 1):
        limb(f"Sleeve.{s}", (-0.09 + s * 0.09, -0.08, 1.52), (-0.09 + s * 0.27, -0.1, 0.98), 0.07, 0.08, "berry", c, verts=9)
        torus(f"Cuff.{s}", -0.09 + s * 0.275, -0.1, 0.97, 0.075, 0.035, "snow", c, segments=(10, 5))
        cyl(f"Boot.{s}", 0.14 + s * 0.1, -0.32, 0.18, 0.075, 0.34, "Z", "ink", c, verts=10)
        sphere(f"Boot toe.{s}", 0.14 + s * 0.1, -0.41, 0.06, 0.085, "ink", c, segments=9, rings=6, scale=(0.9, 1.5, 0.75))
        torus(f"Boot trim.{s}", 0.14 + s * 0.1, -0.32, 0.35, 0.075, 0.03, "snow", c, segments=(10, 5))
    cone("Hat", 0.12, 0.1, 1.76, 0.12, 0.02, 0.32, "berry", c, verts=10, rot=(0.3, 0.45, 0))
    sphere("Hat bobble", 0.2, 0.05, 1.9, 0.045, "snow", c, segments=8, rings=6)
    for k in range(6):
        box(f"Scarf.{k}", 0.13, -0.1, 1.62 - k * 0.09, 0.1, 0.03, 0.09, "snow" if k % 2 else "pine", c)


def furn_toy_chest(c):
    """An open toy chest, 1.0 x 0.55, overflowing."""
    box("Chest", 0, 0, 0, 1.0, 0.52, 0.42, "wall_blue", c)
    box("Inside", 0, 0, 0.4, 0.92, 0.44, 0.025, "ink", c)
    box("Lid", 0, 0.3, 0.42, 1.0, 0.08, 0.48, "wall_blue", c, rot=(-0.25, 0, 0))
    for s in (-1, 1):
        box(f"Strap.{s}", s * 0.34, -0.265, 0, 0.07, 0.02, 0.42, "gold", c)
        box(f"Lid strap.{s}", s * 0.34, 0.25, 0.43, 0.07, 0.04, 0.47, "gold", c, rot=(-0.25, 0, 0))
    sphere("Bear head", -0.26, -0.02, 0.56, 0.12, "bear_fur", c, segments=10, rings=8)
    sphere("Bear muzzle", -0.26, -0.12, 0.53, 0.05, "bear_light", c, segments=8, rings=6)
    sphere("Bear nose", -0.26, -0.165, 0.545, 0.016, "ink", c, segments=6, rings=4)
    for s in (-1, 1):
        sphere(f"Bear ear.{s}", -0.26 + s * 0.09, -0.01, 0.66, 0.042, "bear_fur", c, segments=7, rings=5)
        sphere(f"Bear eye.{s}", -0.26 + s * 0.042, -0.125, 0.59, 0.013, "ink", c, segments=5, rings=4)
    sphere("Ball", 0.06, -0.04, 0.5, 0.13, "berry", c, segments=12, rings=8)
    torus("Ball band", 0.06, -0.04, 0.5, 0.128, 0.018, "gold", c, rot=(0.5, 0.3, 0), segments=(16, 4))
    for k, m in enumerate(("berry", "gold", "pine")):
        box(f"Block.{k}", 0.3 + 0.05 * (k % 2), -0.06 + 0.02 * k, 0.42 + k * 0.105, 0.11, 0.11, 0.105, m, c, rot=(0, 0, 0.4 * k))
    limb("Cane", (0.2, 0.12, 0.42), (0.16, 0.14, 0.86), 0.018, 0.018, "white", c, verts=7)
    torus("Cane hook", 0.21, 0.14, 0.86, 0.05, 0.018, "berry", c, rot=(math.pi / 2, 0, 0), segments=(10, 5))


def furn_rocking_horse(c):
    """A dappled rocking horse, 1.1 m long, facing -Y."""
    for s in (-1, 1):
        last = None
        for k in range(9):
            t = -1 + k / 4
            p = (s * 0.2, t * 0.58, 0.035 + 0.16 * t * t)
            if last:
                limb(f"Rocker.{s}.{k}", last, p, 0.03, 0.03, "berry", c, verts=7)
            last = p
        for y in (-0.24, 0.24):
            limb(f"Leg.{s}.{y}", (s * 0.09, y * 0.8, 0.52), (s * 0.19, y * 1.35, 0.08), 0.06, 0.035, "white", c, verts=8)
        box(f"Ear.{s}", s * 0.045, -0.43, 1.02, 0.03, 0.03, 0.09, "white", c)
        sphere(f"Eye.{s}", s * 0.075, -0.5, 0.94, 0.016, "ink", c, segments=6, rings=4)
    for y in (-0.33, 0.33):
        cyl(f"Bar.{y}", 0, y, 0.09, 0.02, 0.4, "X", "gold", c, verts=7)
    sphere("Body", 0, 0, 0.6, 0.19, "white", c, segments=12, rings=8, scale=(0.9, 1.75, 0.95))
    limb("Neck", (0, -0.24, 0.66), (0, -0.42, 0.93), 0.13, 0.085, "white", c, verts=10)
    sphere("Head", 0, -0.5, 0.92, 0.085, "white", c, segments=10, rings=7, scale=(0.85, 1.5, 0.95))
    for k in range(6):
        sphere(f"Mane.{k}", 0, -0.18 - k * 0.045, 0.8 + k * 0.05, 0.05, "bear_light", c, segments=7, rings=5)
    for k in range(3):
        sphere(f"Tail.{k}", 0, 0.33 + k * 0.05, 0.62 - k * 0.09, 0.055, "bear_light", c, segments=7, rings=5)
    box("Saddle", 0, 0.03, 0.75, 0.24, 0.26, 0.05, "berry", c)
    torus("Girth", 0, 0.03, 0.6, 0.18, 0.018, "gold", c, rot=(math.pi / 2, 0, 0), segments=(14, 4))
    for k in range(6):
        sphere(f"Dapple.{k}", 0.13 * (-1) ** k, 0.12 + 0.05 * (k % 3), 0.62 + 0.04 * (k % 2), 0.045, "silver", c, segments=6, rings=4, scale=(0.9, 1, 1))


def furn_log_basket(c):
    cone("Basket", 0, 0, 0.17, 0.25, 0.32, 0.34, "straw", c, verts=14)
    for z in (0.06, 0.18, 0.32):
        torus(f"Weave.{z}", 0, 0, z, 0.25 + z * 0.2, 0.022, "burlap", c, segments=(16, 4))
    for k, (x, y, z) in enumerate(((-0.12, 0.05, 0.36), (0.12, 0.06, 0.37), (0, -0.1, 0.36), (-0.03, 0.04, 0.5))):
        cyl(f"Log.{k}", x, y, z, 0.075, 0.5, "Y", "log", c, verts=9)
        for s in (-1, 1):
            cyl(f"Log end.{k}.{s}", x, y + s * 0.252, z, 0.06, 0.008, "Y", "log_end", c, verts=9)


def furn_knitting(c):
    """Mrs Claus's knitting: a basket of wool with a half-made scarf trailing out of it."""
    cone("Basket", 0, 0, 0.12, 0.17, 0.23, 0.24, "bear_light", c, verts=12)
    torus("Rim", 0, 0, 0.24, 0.23, 0.02, "burlap", c, segments=(14, 4))
    for k, (x, y, m) in enumerate(((-0.09, 0.05, "berry"), (0.09, 0.06, "pine"), (0, -0.09, "snow"), (0.01, 0.03, "gift_a"))):
        z = 0.25 + (0.09 if k == 3 else 0)
        sphere(f"Wool.{k}", x, y, z, 0.095, m, c, segments=10, rings=7)
        torus(f"Strand.{k}", x, y, z, 0.093, 0.008, m, c, rot=(0.6 * k, 0.8, 0), segments=(14, 4))
    for s in (-1, 1):
        limb(f"Needle.{s}", (s * 0.03, -0.05, 0.3), (s * 0.2, 0.05, 0.55), 0.008, 0.008, "gold", c, verts=5)
    for k in range(6):
        box(f"Scarf.{k}", 0.03 * math.sin(k), -0.27 - k * 0.08, 0.004, 0.16, 0.085, 0.014, "snow" if k % 2 else "berry", c, rot=(0, 0, 0.12 * math.sin(k)))
    box("Scarf up", 0.0, -0.215, 0.0, 0.16, 0.02, 0.25, "berry", c)


def furn_cat_bed(c):
    """A grey cat asleep in a round bed."""
    disc("Bed", 0, 0, 0, 0.33, 0.29, 0.06, "crate_light", c, verts=16)
    torus("Bolster", 0, 0, 0.08, 0.29, 0.075, "wall_red", c, scale=(1, 0.88, 1), segments=(18, 8))
    sphere("Cat", 0.02, 0.02, 0.15, 0.17, "stone_c", c, segments=12, rings=8, scale=(1.15, 0.95, 0.68))
    sphere("Haunch", 0.12, 0.03, 0.15, 0.11, "stone_c", c, segments=10, rings=7)
    sphere("Cat head", -0.13, -0.1, 0.17, 0.085, "stone_c", c, segments=10, rings=7)
    sphere("Cat muzzle", -0.16, -0.17, 0.15, 0.035, "white", c, segments=7, rings=5)
    sphere("Cat nose", -0.165, -0.203, 0.16, 0.01, "cheek", c, segments=5, rings=4)
    for s in (-1, 1):
        cone(f"Cat ear.{s}", -0.13 + s * 0.045, -0.09, 0.26, 0.03, 0, 0.065, "stone_c", c, verts=5)
    last = (0.2, 0.04, 0.1)
    for k in range(6):
        a = 0.2 - k * 0.42
        p = (0.02 + math.cos(a) * 0.21, math.sin(a) * 0.18 - 0.01, 0.1)
        limb(f"Cat tail.{k}", last, p, 0.03, 0.028, "stone_c" if k % 2 else "stone_b", c, verts=7)
        last = p


def furn_flour(c):
    """Sacks of flour and sugar and a barrel of apples, for the corner of a kitchen."""
    for k, (x, y, s, m) in enumerate(((-0.2, 0.05, 1.0, "burlap"), (0.12, -0.12, 0.85, "crate_light"))):
        sphere(f"Sack.{k}", x, y, 0.24 * s, 0.22 * s, m, c, segments=10, rings=8, scale=(1, 0.85, 1.15))
        cone(f"Sack neck.{k}", x, y, 0.53 * s, 0.05, 0.09, 0.12, m, c, verts=9)
        torus(f"Sack tie.{k}", x, y, 0.48 * s, 0.055, 0.014, "berry", c, segments=(9, 4))
        sphere(f"Sack mark.{k}", x, y - 0.18 * s, 0.26 * s, 0.05, "wall_blue", c, segments=7, rings=5, scale=(1, 0.3, 1))


def deco_curtains(c):
    """Red velvet curtains for a window 2.2 m wide and 1.4 m high, tied back. Hangs from its pole on the wall at y = 0."""
    cyl("Pole", 0, -0.12, 0, 0.022, 3.1, "X", "gold", c, verts=8)
    for s in (-1, 1):
        sphere(f"Pole end.{s}", s * 1.56, -0.12, 0, 0.05, "gold", c, segments=8, rings=6)
        for k in range(5):
            x = s * (1.02 + k * 0.105)
            limb(f"Upper.{s}.{k}", (x, -0.12, -0.02), (s * (1.24 + k * 0.05), -0.12, -0.95), 0.062, 0.05, "berry" if k % 2 else "wall_red", c, verts=8)
            limb(f"Lower.{s}.{k}", (s * (1.24 + k * 0.05), -0.12, -0.95), (s * (1.16 + k * 0.085), -0.12, -1.95), 0.05, 0.068, "berry" if k % 2 else "wall_red", c, verts=8)
        box(f"Tie.{s}", s * 1.34, -0.13, -0.99, 0.36, 0.14, 0.07, "gold", c)
        sphere(f"Tassel.{s}", s * 1.2, -0.2, -1.08, 0.035, "gold", c, segments=7, rings=5)


def deco_pictures(c):
    """Three framed pictures of the family album, 1.5 m across: the two of them, the house, and the team."""
    def frame(n, x, z, w, h, paint):
        box(f"Frame.{n}", x, -0.025, z - h / 2 - 0.05, w + 0.1, 0.05, h + 0.1, "gold", c)
        box(f"Paint.{n}", x, -0.045, z - h / 2, w, 0.03, h, paint, c)
        box(f"Snow.{n}", x, -0.052, z - h / 2, w, 0.026, h * 0.3, "snow", c)
    frame("a", 0, 0, 0.62, 0.5, "wall_blue")
    for s, m in ((-1, "berry"), (1, "wall_red")):  # the two of them
        cone(f"Body.{s}", s * 0.11, -0.07, -0.12, 0.09, 0.05, 0.2, m, c, verts=8)
        sphere(f"Face.{s}", s * 0.11, -0.075, 0.03, 0.05, "skin", c, segments=8, rings=6)
    cone("Little hat", -0.11, -0.075, 0.11, 0.05, 0.005, 0.1, "berry", c, verts=8)
    sphere("Little bun", 0.11, -0.075, 0.08, 0.03, "white", c, segments=7, rings=5)
    sphere("Little beard", -0.11, -0.1, -0.005, 0.038, "white", c, segments=7, rings=5)
    frame("b", -0.64, 0.02, 0.34, 0.42, "wall_green")
    cone("Little house", -0.64, -0.065, -0.02, 0.15, 0, 0.26, "log", c, verts=4, rot=(0, 0, math.pi / 4))
    box("Little window", -0.64, -0.15, -0.09, 0.04, 0.02, 0.05, "window_glow", c)
    frame("c", 0.64, 0.02, 0.34, 0.42, "wall_blue")
    cyl("Little moon", 0.72, -0.062, 0.13, 0.045, 0.01, "Y", "lamp_glow", c, verts=12)
    for k in range(3):
        sphere(f"Little deer.{k}", 0.54 + k * 0.08, -0.066, -0.02 + 0.03 * k, 0.028, "deer", c, segments=6, rings=4, scale=(1.4, 0.5, 0.8))


MODELS = {name: (fn, not name.startswith("deco_"), name.startswith("deco_"))
          for name, fn in list(globals().items()) if name.startswith("furn_") or name in ("deco_curtains", "deco_pictures")}
