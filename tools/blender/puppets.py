"""
Santa and Mrs Claus in pieces, so the game can move them (Views/World/ClausView.cs): a body, a head that turns on its neck, arms in two
parts, and what they hold. Built by make_northpole_models.py. All face -Y.

- Bodies stand at their own origin; santa_figure sits on santa_armchair (same origin).
- Heads have their origin at the neck. SANTA_NECK, MRS_NECK and the shoulders and arm lengths below are repeated in ClausView.cs.
- An arm part starts at its own joint (the origin) and points up (+Z) to the next one.
"""
import math

from helpers import box, cone, cyl, disc, sphere, torus
from make_models import limb

TAU = math.pi * 2
SANTA_NECK, MRS_NECK = 1.72, 1.40
SANTA_ARM, MRS_ARM = (0.516, 0.487), (0.303, 0.316)


def santa_figure(c):
    """The big man from the neck down, sitting back with his boots out. His head and arms are models of their own."""
    sphere("Belly", 0, -0.02, 1.1, 0.52, "berry", c, segments=18, rings=12, scale=(1.02, 0.98, 0.95))
    sphere("Chest", 0, 0.12, 1.45, 0.42, "berry", c, segments=16, rings=10, scale=(1.1, 0.85, 0.95))
    torus("Belt", 0, -0.02, 1.0, 0.51, 0.06, "ink", c, segments=(22, 6), rot=(0.12, 0, 0))
    box("Buckle", 0, -0.56, 0.96, 0.24, 0.06, 0.18, "gold", c, rot=(0.1, 0, 0))
    box("Buckle in", 0, -0.59, 1.0, 0.13, 0.04, 0.1, "ink", c, rot=(0.1, 0, 0))
    torus("Collar", 0, 0.06, 1.72, 0.2, 0.08, "snow", c, segments=(16, 7))
    for k in range(3):
        sphere(f"Fur.{k}", 0, -0.5 + 0.055 * k * k, 1.2 + k * 0.17, 0.085, "snow", c, segments=8, rings=6)
    for s in (-1, 1):
        limb(f"Thigh.{s}", (s * 0.24, -0.1, 0.8), (s * 0.3, -0.72, 0.78), 0.23, 0.19, "berry", c, verts=12)
        limb(f"Shin.{s}", (s * 0.3, -0.72, 0.76), (s * 0.34, -0.98, 0.32), 0.17, 0.14, "berry", c, verts=12)
        torus(f"Boot trim.{s}", s * 0.335, -0.95, 0.4, 0.15, 0.06, "snow", c, rot=(-0.5, 0, 0), segments=(12, 6))
        limb(f"Boot.{s}", (s * 0.335, -0.96, 0.38), (s * 0.35, -1.05, 0.1), 0.145, 0.13, "ink", c, verts=11)
        sphere(f"Boot toe.{s}", s * 0.36, -1.2, 0.1, 0.14, "ink", c, segments=10, rings=6, scale=(0.95, 1.6, 0.75))


def santa_head(c):
    n = SANTA_NECK
    for s in (-1, 1):
        sphere(f"Eye.{s}", s * 0.1, -0.29, 2.02 - n, 0.03, "ink", c, segments=7, rings=5)
        sphere(f"Brow.{s}", s * 0.11, -0.29, 2.1 - n, 0.055, "white", c, segments=8, rings=5, scale=(1.5, 0.6, 0.5))
        sphere(f"Cheek.{s}", s * 0.17, -0.25, 1.92 - n, 0.075, "cheek", c, segments=9, rings=6)
        sphere(f"Moustache.{s}", s * 0.1, -0.33, 1.84 - n, 0.085, "white", c, segments=9, rings=6, scale=(1.6, 0.8, 0.75))
        sphere(f"Ear.{s}", s * 0.3, -0.02, 1.98 - n, 0.06, "skin", c, segments=8, rings=5)
        torus(f"Glasses.{s}", s * 0.1, -0.32, 2.0 - n, 0.065, 0.009, "gold", c, rot=(math.pi / 2, 0, 0), segments=(12, 4))
    sphere("Head", 0, -0.03, 1.98 - n, 0.3, "skin", c, segments=16, rings=11, scale=(1, 0.95, 1.05))
    sphere("Nose", 0, -0.35, 1.94 - n, 0.062, "cheek", c, segments=9, rings=6)
    for k, (x, y, z, r) in enumerate(((0, -0.26, 1.68, 0.2), (-0.17, -0.2, 1.76, 0.15), (0.17, -0.2, 1.76, 0.15), (0, -0.34, 1.5, 0.17), (-0.13, -0.32, 1.58, 0.14),
                                      (0.13, -0.32, 1.58, 0.14), (0, -0.4, 1.34, 0.12), (-0.27, -0.05, 1.86, 0.11), (0.27, -0.05, 1.86, 0.11))):
        sphere(f"Beard.{k}", x, y, z - n, r, "white", c, segments=10, rings=7)
    torus("Hat trim", 0, 0.0, 2.2 - n, 0.27, 0.075, "snow", c, rot=(-0.12, 0, 0), segments=(18, 7))
    cone("Hat", 0.02, 0.05, 2.42 - n, 0.27, 0.13, 0.42, "berry", c, verts=14, rot=(-0.15, 0.1, 0))
    limb("Hat fold", (0.06, 0.09, 2.6 - n), (0.34, 0.14, 2.42 - n), 0.14, 0.05, "berry", c, verts=11)
    sphere("Hat bobble", 0.37, 0.14, 2.37 - n, 0.09, "snow", c, segments=9, rings=6)


def santa_upper(c):
    a, _ = SANTA_ARM
    sphere("Shoulder", 0, 0, 0, 0.175, "berry", c, segments=12, rings=8)
    limb("Upper", (0, 0, 0), (0, 0, a), 0.17, 0.14, "berry", c, verts=12)
    sphere("Elbow", 0, 0, a, 0.142, "berry", c, segments=11, rings=7)


def santa_fore(c):
    _, b = SANTA_ARM
    limb("Fore", (0, 0, 0), (0, 0, b), 0.14, 0.12, "berry", c, verts=12)
    torus("Cuff", 0, 0, b, 0.12, 0.05, "snow", c, segments=(12, 6))
    sphere("Mitten", 0, 0, b + 0.12, 0.12, "wall_green", c, segments=10, rings=8, scale=(1, 0.85, 1.1))
    sphere("Thumb", 0.09, -0.03, b + 0.08, 0.05, "wall_green", c, segments=8, rings=5)


def santa_mug(c):
    """Held round the middle (the origin)."""
    cyl("Mug", 0, 0, 0, 0.08, 0.17, "Z", "berry", c, verts=12)
    torus("Band", 0, 0, 0.03, 0.081, 0.012, "snow", c, segments=(12, 4))
    disc("Cocoa", 0, 0, 0.078, 0.07, 0.07, 0.01, "stout", c, verts=12)
    for k in range(3):
        sphere(f"Marshmallow.{k}", 0.03 * math.cos(k * 2.1), 0.03 * math.sin(k * 2.1), 0.09, 0.02, "white", c, segments=6, rings=4)
    torus("Handle", 0.095, 0, 0, 0.045, 0.014, "berry", c, rot=(math.pi / 2, 0, 0), segments=(9, 4))


def santa_page(c):
    """One hand's breadth of the long list, 0.6 x 0.14, lying flat with its writing up. The game lays them end to end."""
    box("Paper", 0, 0, -0.004, 0.6, 0.145, 0.008, "crate_light", c)
    for k, y in enumerate((0.036, -0.036)):
        box(f"Name.{k}", 0.05 + 0.03 * k, y, 0.004, 0.32 - 0.08 * k, 0.018, 0.002, "ink", c)
        box(f"Box.{k}", -0.2, y, 0.004, 0.032, 0.032, 0.002, "ink", c)
        limb(f"Tick a.{k}", (-0.215, y, 0.009), (-0.2, y - 0.014, 0.009), 0.005, 0.005, "lamp_red" if k else "pine", c, verts=4)
        limb(f"Tick b.{k}", (-0.2, y - 0.014, 0.009), (-0.165, y + 0.026, 0.009), 0.005, 0.005, "lamp_red" if k else "pine", c, verts=4)


def santa_roll(c):
    """The roll of list still to come, 0.66 long, on gold-ended rods."""
    cyl("Roll", 0, 0, 0, 0.05, 0.62, "X", "crate_light", c, verts=14)
    for s in (-1, 1):
        cyl(f"Rod.{s}", s * 0.35, 0, 0, 0.018, 0.1, "X", "log_dark", c, verts=8)
        sphere(f"End.{s}", s * 0.41, 0, 0, 0.035, "gold", c, segments=8, rings=6)


def santa_quill(c):
    """A feather pen, its point at the origin, leaning back over the hand."""
    limb("Shaft", (0, 0, 0), (0.07, 0.12, 0.42), 0.006, 0.006, "white", c, verts=5)
    for k in range(6):
        t = 0.35 + k * 0.11
        x, y, z = 0.07 * t, 0.12 * t, 0.42 * t
        for s in (-1, 1):
            limb(f"Barb.{k}.{s}", (x, y, z), (x + s * 0.05, y + 0.02, z + 0.07), 0.016, 0.003, "white" if k % 2 else "snow_shade", c, verts=4)
    cone("Nib", 0, 0, -0.012, 0.0, 0.008, 0.03, "gold", c, verts=5)


# ================================================================ Mrs Claus

def mrs_claus(c):
    """Mrs Claus from the neck down, facing -Y; 1.75 m with her head on."""
    cone("Skirt", 0, 0, 0.53, 0.46, 0.24, 0.94, "berry", c, verts=18)
    torus("Hem", 0, 0, 0.09, 0.45, 0.05, "snow", c, segments=(20, 6))
    sphere("Body", 0, 0, 1.12, 0.27, "berry", c, segments=14, rings=9, scale=(1, 0.85, 1.05))
    box("Apron", 0, -0.27, 0.3, 0.42, 0.05, 0.75, "white", c, rot=(-0.22, 0, 0))
    box("Apron top", 0, -0.24, 0.98, 0.26, 0.04, 0.26, "white", c, rot=(0.05, 0, 0))
    for d in (-1, 1):
        box(f"Apron bow loop.{d}", d * 0.12, 0.25, 0.94, 0.21, 0.06, 0.14, "white", c, rot=(0, d * 0.35, 0))
        box(f"Apron bow tail.{d}", d * 0.07, 0.27, 0.69, 0.08, 0.035, 0.28, "white", c, rot=(0, d * -0.22, 0))
    torus("Collar", 0, 0, 1.37, 0.12, 0.04, "white", c, segments=(14, 6))
    for k in range(3):
        sphere(f"Button.{k}", 0, -0.235 + 0.01 * k, 1.3 - k * 0.07, 0.018, "gold", c, segments=6, rings=4)


def mrs_head(c):
    n = MRS_NECK
    for s in (-1, 1):
        sphere(f"Eye.{s}", s * 0.075, -0.215, 1.6 - n, 0.022, "ink", c, segments=6, rings=4)
        sphere(f"Cheek.{s}", s * 0.11, -0.185, 1.53 - n, 0.045, "cheek", c, segments=8, rings=5)
        torus(f"Glasses.{s}", s * 0.075, -0.235, 1.595 - n, 0.05, 0.007, "gold", c, rot=(math.pi / 2, 0, 0), segments=(12, 4))
        sphere(f"Hair.{s}", s * 0.17, 0.0, 1.63 - n, 0.12, "white", c, segments=9, rings=6)
        limb(f"Smile.{s}", (0, -0.215, 1.475 - n), (s * 0.045, -0.2, 1.49 - n), 0.008, 0.006, "berry", c, verts=5)
    sphere("Head", 0, -0.02, 1.57 - n, 0.21, "skin", c, segments=14, rings=10)
    sphere("Nose", 0, -0.24, 1.55 - n, 0.035, "cheek", c, segments=7, rings=5)
    sphere("Hair top", 0, 0.03, 1.68 - n, 0.2, "white", c, segments=12, rings=8, scale=(1.08, 1, 0.75))
    sphere("Bun", 0, 0.08, 1.86 - n, 0.12, "white", c, segments=10, rings=7)
    sphere("Holly", 0.1, -0.1, 1.82 - n, 0.05, "pine", c, segments=7, rings=5)
    sphere("Holly berry", 0.1, -0.15, 1.83 - n, 0.025, "berry", c, segments=6, rings=4)


def mrs_upper(c):
    a, _ = MRS_ARM
    sphere("Shoulder", 0, 0, 0, 0.11, "berry", c, segments=11, rings=7)
    limb("Upper", (0, 0, 0), (0, 0, a), 0.1, 0.08, "berry", c, verts=10)
    sphere("Elbow", 0, 0, a, 0.082, "berry", c, segments=9, rings=6)


def mrs_fore(c):
    _, b = MRS_ARM
    limb("Fore", (0, 0, 0), (0, 0, b), 0.08, 0.06, "berry", c, verts=10)
    torus("Cuff", 0, 0, b - 0.02, 0.06, 0.022, "white", c, segments=(10, 5))
    sphere("Hand", 0, 0, b + 0.05, 0.06, "skin", c, segments=9, rings=7, scale=(0.9, 0.8, 1.15))


def mrs_foot(c):
    """A black boot, peeping out from under the hem."""
    sphere("Boot", 0, -0.04, 0.06, 0.085, "ink", c, segments=10, rings=6, scale=(0.8, 1.6, 0.75))
    cyl("Ankle", 0, 0.04, 0.13, 0.055, 0.12, "Z", "ink", c, verts=9)


def mrs_tray(c):
    box("Tray", 0, 0, 0, 0.62, 0.36, 0.03, "steel", c)
    for k in range(8):
        cyl(f"Cookie.{k}", -0.22 + (k % 4) * 0.147, -0.08 + (k // 4) * 0.16, 0.045, 0.06, 0.025, "Z", ("bear_light", "bear_fur")[k % 2], c, verts=9)


def mrs_spoon(c):
    """A wooden spoon, held at the origin, its bowl below."""
    cyl("Handle", 0, 0, -0.14, 0.013, 0.46, "Z", "log_end", c, verts=7)
    sphere("Bowl", 0, 0, -0.4, 0.045, "log_end", c, segments=9, rings=6, scale=(1, 0.5, 1.3))


def mrs_duster(c):
    cyl("Handle", 0, 0, 0.1, 0.012, 0.28, "Z", "log", c, verts=7)
    for k in range(9):
        a = k * TAU / 9
        limb(f"Feather.{k}", (0, 0, 0.22), (math.cos(a) * 0.09, math.sin(a) * 0.09, 0.4), 0.035, 0.02, ("gift_a", "white", "berry")[k % 3], c, verts=6)
    sphere("Tuft", 0, 0, 0.4, 0.07, "white", c, segments=9, rings=6)


MODELS = {name: (fn, True, name not in ("santa_figure", "mrs_claus", "mrs_foot"))
          for name, fn in list(globals().items()) if name.startswith(("santa_", "mrs_"))}
