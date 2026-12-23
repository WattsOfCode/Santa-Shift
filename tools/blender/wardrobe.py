"""
Things to wear from Elf Outfitters (wear_* models), built by make_northpole_models.py and listed in shop.json.

Everything is modelled on the elf in its rest pose (make_models.py), standing at the origin and facing -Y. The game moves each piece with one bone:
a coat is a chest piece, a hips piece and four sleeve pieces. Parts marked "tint" in shop.json are near-white here and coloured there, so one set of
sleeves serves every coat.
"""
import math

from mathutils import Matrix

from helpers import box, cone, cyl, sphere, torus
from make_models import limb

TAU = math.pi * 2
HEAD = (0, -0.03, 0.74)  # radius 0.17, a little wider than deep; the face's surface is at y -0.20, the mouth at z 0.65


def run(c, name, pts, radii, mat, verts=8):
    """A bent tube through points, with round joints."""
    for k, (a, b) in enumerate(zip(pts, pts[1:])):
        limb(f"{name}.{k}", a, b, radii[k], radii[k + 1], mat, c, verts=verts)
        if k:
            sphere(f"{name} joint.{k}", *a, radii[k], mat, c, segments=verts, rings=5)


# ================================================================ faces (head bone)

def wear_handlebar(c):
    """A waxed handlebar moustache, curled at the ends."""
    for s in (-1, 1):
        run(c, f"Wing.{s}", [(s * 0.006, -0.222, 0.672), (s * 0.05, -0.222, 0.655), (s * 0.10, -0.205, 0.662), (s * 0.135, -0.185, 0.69), (s * 0.135, -0.18, 0.72), (s * 0.115, -0.185, 0.728)],
            [0.02, 0.026, 0.019, 0.012, 0.008, 0.004], "stout")


def wear_walrus(c):
    """A great drooping walrus of a moustache."""
    for s in (-1, 1):
        for k, (x, y, z, r) in enumerate(((0.025, -0.222, 0.668, 0.034), (0.062, -0.215, 0.655, 0.036), (0.096, -0.198, 0.632, 0.033), (0.115, -0.185, 0.598, 0.028), (0.12, -0.18, 0.568, 0.019))):
            sphere(f"Tuft.{s}.{k}", s * x, y, z, r, ("silver", "snow_shade")[k % 2], c, segments=9, rings=6, scale=(1.1, 0.75, 1.15))


def _beard(c, mat, shade, length):
    """Fluff along the jaw from ear to ear, longest at the chin."""
    n = 0
    for row in range(4):
        for k in range(9 - row):
            a = (k - (8 - row) / 2) / 4.6  # -0.87..0.87 round the jaw
            x, front = math.sin(a) * 0.178, math.cos(a) * 0.155
            drop = (1 - (a / 1.05) ** 2) * length
            z = 0.685 - 0.045 * abs(a) * 0 - row * (0.03 + drop / 3.6)
            shrink = 1 - row * 0.13
            sphere(f"Fluff.{row}.{k}", x * shrink, -0.045 - front * (1.0 - 0.10 * row), z - 0.03, 0.046 - row * 0.004, mat if n % 3 else shade, c, segments=8, rings=6, scale=(1, 0.8, 1.1))
            n += 1


def wear_santa_beard(c):
    """The big man's beard, borrowed: a white cloud with its own moustache."""
    _beard(c, "white", "snow_shade", 0.14)
    for s in (-1, 1):
        run(c, f"Moustache.{s}", [(s * 0.008, -0.232, 0.674), (s * 0.055, -0.232, 0.66), (s * 0.105, -0.21, 0.645), (s * 0.135, -0.19, 0.655)], [0.024, 0.032, 0.022, 0.006], "white", verts=9)


def wear_braid_beard(c):
    """A ginger beard in two braids, with gold rings."""
    _beard(c, "bear_fur", "carrot", 0.05)
    for s in (-1, 1):
        for k in range(5):
            sphere(f"Braid.{s}.{k}", s * (0.045 + 0.008 * (k % 2)), -0.2 - 0.004 * k, 0.55 - k * 0.036, 0.026 - k * 0.0025, "carrot" if k % 2 else "bear_fur", c, segments=8, rings=5)
        for z in (0.535, 0.41):
            torus(f"Ring.{s}.{z}", s * 0.048, -0.205, z, 0.024, 0.008, "gold", c, segments=(10, 5))
        sphere(f"Tip.{s}", s * 0.048, -0.216, 0.385, 0.017, "carrot", c, segments=7, rings=5)


def wear_red_nose(c):
    """A nose that glows, on loan from the team."""
    sphere("Nose", 0, -0.325, 0.69, 0.047, "lamp_red", c, segments=12, rings=8)
    sphere("Shine", -0.014, -0.362, 0.708, 0.011, "white", c, segments=6, rings=4)


def wear_carrot_nose(c):
    """A snowman wants this back."""
    limb("Carrot", (0, -0.165, 0.738), (0, -0.44, 0.69), 0.045, 0.006, "carrot", c, verts=10)
    for k, t in enumerate((0.2, 0.42, 0.62)):
        torus(f"Line.{k}", 0, -0.165 - 0.275 * t, 0.738 - 0.048 * t, 0.045 - 0.039 * t, 0.0028, "bear_fur", c, rot=(math.pi / 2 - 0.17, 0, 0), segments=(10, 4))


def wear_star_specs(c):
    """Star-shaped spectacles in gold, with rosy glass."""
    for s in (-1, 1):
        cx, cz, y = s * 0.068, 0.762, -0.222
        pts = []
        for k in range(10):
            a, r = math.pi / 2 + k * TAU / 10, 0.064 if k % 2 == 0 else 0.034
            pts.append((cx + math.cos(a) * r, y + 0.10 * abs(cx + math.cos(a) * r) ** 1.4, cz + math.sin(a) * r))
        for k in range(10):
            limb(f"Rim.{s}.{k}", pts[k], pts[(k + 1) % 10], 0.0075, 0.0075, "gold", c, verts=6)
            sphere(f"Rim dot.{s}.{k}", *pts[k], 0.0078, "gold", c, segments=6, rings=4)
        limb(f"Arm.{s}", (s * 0.128, -0.2, 0.77), (s * 0.19, -0.03, 0.77), 0.006, 0.006, "gold", c, verts=5)
    limb("Bridge", (-0.03, -0.232, 0.765), (0.03, -0.232, 0.765), 0.007, 0.007, "gold", c, verts=5)


# ================================================================ coats (chest, hips, arms)

def shell(c, name, rows, y, verts=14):
    """A body of revolution in rings: (z, radius, material of the ring above it)."""
    for k, ((z0, r0, m), (z1, r1, _)) in enumerate(zip(rows, rows[1:])):
        cone(f"{name}.{k}", 0, y, (z0 + z1) / 2, r0, r1, z1 - z0, m, c, verts=verts)


def _front(c, name, z0, z1, y0, y1, w, mat):
    """A strip down the front, leaning with the body."""
    lean = math.atan2(y1 - y0, z1 - z0)
    box(name, 0, (y0 + y1) / 2, (z0 + z1) / 2 - math.hypot(z1 - z0, y1 - y0) / 2, w, 0.03, math.hypot(z1 - z0, y1 - y0), mat, c, rot=(-lean, 0, 0))


def wear_santa_chest(c):
    shell(c, "Coat", [(0.44, 0.172, "berry"), (0.52, 0.158, "berry"), (0.62, 0.112, "berry"), (0.64, 0.1, "berry")], 0)
    torus("Collar", 0, -0.005, 0.632, 0.1, 0.034, "snow", c, segments=(14, 7))
    _front(c, "Trim", 0.44, 0.61, -0.175, -0.12, 0.055, "snow")
    for k in range(2):
        sphere(f"Button.{k}", 0.0, -0.188 + 0.026 * k, 0.49 + k * 0.07, 0.013, "gold", c, segments=7, rings=5)


def wear_santa_hips(c):
    shell(c, "Skirt", [(0.225, 0.202, "berry"), (0.33, 0.196, "berry"), (0.41, 0.196, "berry"), (0.475, 0.184, "berry")], -0.028)
    torus("Hem", 0, -0.028, 0.232, 0.2, 0.03, "snow", c, segments=(18, 7))
    _front(c, "Trim", 0.23, 0.475, -0.234, -0.219, 0.055, "snow")
    torus("Belt", 0, -0.028, 0.355, 0.196, 0.02, "ink", c, segments=(18, 6), scale=(1, 1, 1.5))
    box("Buckle", 0, -0.248, 0.322, 0.085, 0.022, 0.066, "gold", c)
    box("Buckle in", 0, -0.257, 0.338, 0.045, 0.02, 0.034, "ink", c)


def wear_candy_chest(c):
    z, rows = [0.44, 0.475, 0.51, 0.545, 0.58, 0.615, 0.64], [0.172, 0.167, 0.16, 0.146, 0.13, 0.114, 0.1]
    shell(c, "Jacket", [(a, r, ("berry", "white")[k % 2]) for k, (a, r) in enumerate(zip(z, rows))], 0)
    torus("Collar", 0, -0.004, 0.632, 0.098, 0.024, "wall_green", c, segments=(12, 6))
    for d in (-1, 1):  # a green bow tie
        cone(f"Bow.{d}", d * 0.045, -0.13, 0.605, 0.034, 0.012, 0.07, "wall_green", c, verts=4, rot=(0, -d * math.pi / 2, 0))
    sphere("Knot", 0, -0.137, 0.605, 0.017, "gold", c, segments=7, rings=5)


def wear_candy_hips(c):
    z = [0.235, 0.27, 0.305, 0.34, 0.375, 0.41, 0.445, 0.475]
    r = [0.2, 0.2, 0.198, 0.196, 0.194, 0.195, 0.192, 0.184]
    shell(c, "Jacket", [(a, q, ("white", "berry")[k % 2]) for k, (a, q) in enumerate(zip(z, r))], -0.028)
    for k in range(3):
        sphere(f"Button.{k}", 0, -0.232 + 0.004 * k, 0.27 + k * 0.075, 0.016, "wall_green", c, segments=8, rings=5)


def wear_jumper_chest(c):
    shell(c, "Wool", [(0.44, 0.172, "pine"), (0.485, 0.166, "snow"), (0.5, 0.163, "pine"), (0.6, 0.122, "berry"), (0.615, 0.115, "pine"), (0.64, 0.1, "pine")], 0)
    torus("Neck", 0, -0.004, 0.638, 0.088, 0.03, "berry", c, segments=(12, 7), scale=(1, 1, 1.3))


def wear_jumper_hips(c):
    """The front has a reindeer on it. Its nose lights up. Of course it does."""
    shell(c, "Wool", [(0.24, 0.196, "berry"), (0.265, 0.199, "pine"), (0.29, 0.199, "snow"), (0.303, 0.199, "pine"), (0.44, 0.191, "snow"), (0.455, 0.188, "pine"), (0.475, 0.184, "pine")], -0.028)
    sphere("Deer face", 0, -0.208, 0.365, 0.05, "deer", c, segments=10, rings=7, scale=(0.9, 0.45, 1.05))
    sphere("Deer muzzle", 0, -0.228, 0.343, 0.029, "deer_light", c, segments=8, rings=6, scale=(1.1, 0.6, 0.85))
    sphere("Deer nose", 0, -0.248, 0.352, 0.017, "lamp_red", c, segments=9, rings=6)
    for s in (-1, 1):
        sphere(f"Deer eye.{s}", s * 0.019, -0.228, 0.383, 0.0075, "ink", c, segments=6, rings=4)
        limb(f"Deer antler.{s}", (s * 0.024, -0.205, 0.405), (s * 0.058, -0.193, 0.45), 0.007, 0.004, "antler", c, verts=5)
        limb(f"Deer tine.{s}", (s * 0.04, -0.2, 0.427), (s * 0.028, -0.193, 0.452), 0.005, 0.003, "antler", c, verts=5)
        limb(f"Deer ear.{s}", (s * 0.04, -0.205, 0.39), (s * 0.07, -0.2, 0.385), 0.012, 0.003, "deer", c, verts=5)


def wear_guard_chest(c):
    shell(c, "Tunic", [(0.44, 0.172, "wall_blue"), (0.52, 0.158, "wall_blue"), (0.62, 0.112, "wall_blue"), (0.64, 0.1, "gold")], 0)
    torus("Collar", 0, 0, 0.635, 0.095, 0.022, "gold", c, segments=(12, 6))
    for k in range(3):  # frogging across the front
        z = 0.465 + k * 0.05
        y = -0.176 + 0.017 * k
        limb(f"Braid.{k}", (-0.075 + 0.008 * k, y + 0.022, z), (0.075 - 0.008 * k, y + 0.022, z), 0.008, 0.008, "gold", c, verts=6)
        for s in (-1, 1):
            sphere(f"Stud.{k}.{s}", s * (0.075 - 0.008 * k), y + 0.018, z, 0.014, "gold", c, segments=7, rings=5)
    for s in (-1, 1):  # epaulettes
        sphere(f"Epaulette.{s}", s * 0.128, 0, 0.615, 0.055, "gold", c, segments=10, rings=6, scale=(1.1, 1.1, 0.42))
        for k in range(6):
            a = -1.2 + k * 0.48
            limb(f"Fringe.{s}.{k}", (s * (0.13 + 0.05 * math.cos(a)), 0.05 * math.sin(a), 0.61), (s * (0.135 + 0.056 * math.cos(a)), 0.056 * math.sin(a), 0.575), 0.007, 0.005, "gold", c, verts=5)


def wear_guard_hips(c):
    shell(c, "Tunic", [(0.235, 0.2, "gold"), (0.255, 0.2, "wall_blue"), (0.34, 0.196, "wall_blue"), (0.41, 0.196, "wall_blue"), (0.475, 0.184, "wall_blue")], -0.028)
    torus("Belt", 0, -0.028, 0.36, 0.196, 0.018, "white", c, segments=(18, 6), scale=(1, 1, 1.4))
    box("Buckle", 0, -0.246, 0.332, 0.06, 0.02, 0.056, "gold", c)


def _sleeve(side, lower):
    def build(c):
        sh, el, wr = (side * 0.13, 0.0, 0.58), (side * 0.2, -0.04, 0.42), (side * 0.22, -0.08, 0.28)
        if not lower:
            sphere("Shoulder", *sh, 0.06, "ribbon_white", c, segments=10, rings=7)
            limb("Upper", sh, el, 0.057, 0.048, "ribbon_white", c, verts=10)
            sphere("Elbow", *el, 0.048, "ribbon_white", c, segments=9, rings=6)
        else:
            end = tuple(a + (b - a) * 0.72 for a, b in zip(el, wr))
            sphere("Elbow", *el, 0.0475, "ribbon_white", c, segments=9, rings=6)
            limb("Lower", el, end, 0.047, 0.044, "ribbon_white", c, verts=10)
    return build


def _cuff(side, mat):
    def build(c):
        el, wr = (side * 0.2, -0.04, 0.42), (side * 0.22, -0.08, 0.28)
        p = [a + (b - a) * 0.74 for a, b in zip(el, wr)]
        torus("Cuff", *p, 0.036, 0.02, mat, c, segments=(11, 6), rot=(-0.28, side * -0.14, 0))
    return build


# ================================================================ on the back (chest bone)

def wear_toy_sack(c):
    """A sack nearly as big as the elf, with half a toyshop sticking out."""
    sphere("Sack", 0, 0.235, 0.47, 0.17, "burlap", c, segments=13, rings=9, scale=(1.05, 0.85, 1.15))
    cone("Neck", 0, 0.215, 0.665, 0.085, 0.115, 0.08, "burlap", c, verts=12)
    torus("Rope", 0, 0.215, 0.63, 0.085, 0.014, "berry", c, segments=(12, 5))
    box("Patch", 0.08, 0.372, 0.42, 0.08, 0.012, 0.08, "patch", c, rot=(0, 0.2, 0.25))
    box("Parcel", -0.045, 0.2, 0.68, 0.085, 0.085, 0.1, "gift_a", c, rot=(0.15, -0.2, 0.3))
    box("Parcel ribbon", -0.045, 0.2, 0.679, 0.02, 0.088, 0.103, "gold", c, rot=(0.15, -0.2, 0.3))
    sphere("Bear", 0.05, 0.215, 0.725, 0.043, "bear_fur", c, segments=10, rings=7)
    for s in (-1, 1):
        sphere(f"Bear ear.{s}", 0.05 + s * 0.033, 0.215, 0.762, 0.016, "bear_light", c, segments=7, rings=5)
        limb(f"Strap.{s}", (s * 0.095, 0.09, 0.61), (s * 0.115, -0.09, 0.55), 0.014, 0.014, "boot", c, verts=6)
        limb(f"Strap low.{s}", (s * 0.115, -0.09, 0.55), (s * 0.14, -0.06, 0.45), 0.014, 0.014, "boot", c, verts=6)
    limb("Cane", (0.0, 0.25, 0.66), (0.0, 0.265, 0.82), 0.013, 0.013, "white", c, verts=7)
    torus("Cane hook", 0.03, 0.265, 0.82, 0.03, 0.013, "berry", c, rot=(math.pi / 2, 0, 0), segments=(10, 5))


def wear_cape(c):
    """A hero's cape: Captain Christmas, probably."""
    rows = 6
    for k in range(rows):
        t0, t1 = k / rows, (k + 1) / rows
        for j in range(6):
            a0, a1 = (-1 + j / 3), (-1 + (j + 1) / 3)
            def at(t, a):
                w = 0.115 + 0.13 * t
                return a * w, 0.085 + 0.13 * t + 0.045 * (1 - a * a) * (0.4 + t) + 0.012 * math.sin(a * 9) * t, 0.625 - 0.47 * t
            p, q, r, s = at(t0, a0), at(t0, a1), at(t1, a1), at(t1, a0)
            for m, d in (("berry", 0.0), ("gold", -0.012)):  # red outside, gold lining
                limb(f"Fold.{k}.{j}.{m}", tuple((x + y) / 2 + (d if i == 1 else 0) for i, (x, y) in enumerate(zip(p, q))), tuple((x + y) / 2 + (d if i == 1 else 0) for i, (x, y) in enumerate(zip(s, r))),
                     math.dist(p, q) * 0.62, math.dist(s, r) * 0.62, m, c, verts=4)
    torus("Collar", 0, 0.01, 0.635, 0.1, 0.02, "gold", c, segments=(14, 6))
    sphere("Clasp", 0, -0.095, 0.625, 0.022, "star_glow", c, segments=8, rings=6)


def wear_wings(c):
    """A snow angel's wings."""
    for s in (-1, 1):
        for k in range(8):
            t = k / 7
            a = 1.15 - t * 1.75
            root = (s * (0.045 + 0.02 * t), 0.125, 0.56 - 0.07 * t)
            ln = 0.36 - 0.17 * t
            tip = (root[0] + s * math.cos(a) * ln, 0.17 + 0.03 * t, root[2] + math.sin(a) * ln)
            mid = tuple((p + q) / 2 for p, q in zip(root, tip))
            limb(f"Feather a.{s}.{k}", root, mid, 0.018, 0.038, ("white", "ice")[k % 2], c, verts=6)
            limb(f"Feather b.{s}.{k}", mid, tip, 0.038, 0.006, ("white", "ice")[k % 2], c, verts=6)
        sphere(f"Shoulder.{s}", s * 0.05, 0.12, 0.555, 0.045, "white", c, segments=9, rings=6)


def wear_wind_key(c):
    """A great brass key. Nobody knows who winds it."""
    cyl("Plate", 0, 0.13, 0.5, 0.055, 0.03, "Y", "gold", c, verts=14)
    cyl("Shaft", 0, 0.2, 0.5, 0.018, 0.14, "Y", "gold", c, verts=9)
    for s in (-1, 1):
        torus(f"Loop.{s}", s * 0.066, 0.275, 0.5, 0.05, 0.019, "gold", c, rot=(math.pi / 2, 0, 0), segments=(14, 6))
    sphere("Hub", 0, 0.275, 0.5, 0.028, "berry", c, segments=9, rings=6)


# ================================================================ on the head (head bone), round the hat's brim

def wear_antlers(c):
    """Antlers on a band, with bells."""
    for s in (-1, 1):
        run(c, f"Beam.{s}", [(s * 0.12, -0.02, 0.89), (s * 0.19, -0.01, 0.97), (s * 0.23, 0.0, 1.07), (s * 0.2, 0.0, 1.17)], [0.022, 0.019, 0.015, 0.007], "antler")
        limb(f"Tine a.{s}", (s * 0.19, -0.01, 0.97), (s * 0.275, -0.03, 1.02), 0.014, 0.006, "antler", c, verts=7)
        limb(f"Tine b.{s}", (s * 0.23, 0.0, 1.07), (s * 0.295, -0.01, 1.14), 0.012, 0.005, "antler", c, verts=7)
        sphere(f"Bell.{s}", s * 0.13, -0.045, 0.885, 0.024, "gold", c, segments=9, rings=6)


def wear_candle_crown(c):
    """A wreath of evergreen with five candles, all lit. Do not run. (You can run.)"""
    n = 20
    for k in range(n):
        a = k * TAU / n
        p = (math.cos(a) * 0.185, -0.02 + math.sin(a) * 0.185, 0.885)
        for j in (-1, 1):
            q = (math.cos(a + j * 0.22) * 0.235, -0.02 + math.sin(a + j * 0.22) * 0.235, 0.895 + 0.02 * j)
            limb(f"Leaf.{k}.{j}", p, q, 0.024, 0.003, ("pine", "pine_light")[k % 2], c, verts=4)
        if k % 4 == 2:
            sphere(f"Berry.{k}", math.cos(a) * 0.21, -0.02 + math.sin(a) * 0.21, 0.905, 0.014, "berry", c, segments=6, rings=4)
    for k in range(5):
        a = -math.pi / 2 + k * TAU / 5
        x, y = math.cos(a) * 0.19, -0.02 + math.sin(a) * 0.19
        cyl(f"Candle.{k}", x, y, 0.955, 0.013, 0.12, "Z", "snow", c, verts=8)
        cone(f"Flame.{k}", x, y, 1.045, 0.014, 0, 0.055, "flame_core", c, verts=7)


def wear_gift_bow(c):
    """A present's bow. To: you. From: Elf Outfitters."""
    for s in (-1, 1):
        for d, (dx, dz) in enumerate(((0.095, 0.045), (0.105, -0.02))):
            sphere(f"Loop.{s}.{d}", s * dx, -0.2, 0.9 + dz, 0.062 - 0.012 * d, "gold", c, segments=10, rings=7, scale=(1.35, 0.55, 0.72))
            sphere(f"Hollow.{s}.{d}", s * (dx + 0.012), -0.222, 0.9 + dz, 0.037 - 0.008 * d, "patch", c, segments=8, rings=5, scale=(1.3, 0.5, 0.65))
        box(f"Tail.{s}", s * 0.06, -0.205, 0.79, 0.05, 0.016, 0.1, "gold", c, rot=(0.1, s * -0.4, 0))
    sphere("Knot", 0, -0.225, 0.905, 0.034, "gold", c, segments=9, rings=6)


def wear_hat_lights(c):
    """Fairy lights wound up the hat. Batteries not included; batteries not needed."""
    bulbs = ("bulb_yellow", "lamp_red", "bulb_blue", "lamp_green")
    last, n = None, 30
    for k in range(n):
        t = k / (n - 1)
        a = -math.pi / 2 + t * TAU * 2.6
        r = 0.163 - 0.05 * t
        p = (math.cos(a) * r, -0.018 + 0.036 * t + math.sin(a) * r, 0.885 + 0.082 * t)
        if last:
            limb(f"Wire.{k}", last, p, 0.004, 0.004, "light_wire", c, verts=4)
        if k % 2 == 0:
            sphere(f"Bulb.{k}", p[0] * 1.06, p[1] + math.sin(a) * 0.01, p[2], 0.016, bulbs[(k // 2) % 4], c, segments=7, rings=5)
        last = p


def _roomy(fn, y, by):
    """A size up, so the patches on the tunic underneath don't show through."""
    def build(c):
        fn(c)
        size = Matrix.Translation((0, y, 0)) @ Matrix.Diagonal((by, by, 1, 1)) @ Matrix.Translation((0, -y, 0))
        for o in c.objects:
            o.matrix_world = size @ o.matrix_basis
    return build


MODELS = {name: (_roomy(fn, -0.028, 1.12) if name.endswith("_hips") else _roomy(fn, 0, 1.09) if name.endswith("_chest") else fn, True, True)
          for name, fn in list(globals().items()) if name.startswith("wear_")}
for _side, _s in ((1, "l"), (-1, "r")):  # as make_models.side_name
    MODELS[f"wear_sleeve_{_s}"] = (_sleeve(_side, False), True, True)
    MODELS[f"wear_forearm_{_s}"] = (_sleeve(_side, True), True, True)
    MODELS[f"wear_cuff_fur_{_s}"] = (_cuff(_side, "snow"), True, True)
    MODELS[f"wear_cuff_gold_{_s}"] = (_cuff(_side, "gold"), True, True)
