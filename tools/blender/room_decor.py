"""
Decorations for the insides of the buildings: carpets, wreaths, garlands and things that hang. Built by make_northpole_models.py
(deco_* models) and placed by the room data: tavern.json, northpole.json, and make_workshop_room.py for the workshop.

- Carpets lie flat and are no more than 16 mm thick, so the shadow under the elf and the guide arrows stay on top.
- Wall pieces have their wall at y = 0 and stand out towards -Y; z = 0 is their hanging point, so the data sets the height.
- Ceiling pieces hang down from z = 0.
"""
import math
import random

from helpers import box, cone, cyl, disc, sphere, torus
from make_models import limb

TAU = math.pi * 2
BULBS = ("bulb_yellow", "lamp_red", "bulb_blue", "lamp_green")
BAUBLES = ("berry", "gold", "gift_a", "silver")


# ================================================================ building blocks

def pine(c, name, points, r=0.11, seed=1, lights=True, baubles=True, step=0.11, open_back=True):
    """A thick pine garland along a line of points: tufts of needles all round, with cones, berries, bulbs and baubles in it."""
    rng = random.Random(seed)
    line, k = [], 0
    for a, b in zip(points, points[1:]):
        n = max(1, round(math.dist(a, b) / step))
        line += [tuple(p + (q - p) * j / n for p, q in zip(a, b)) for j in range(n)]
    line.append(points[-1])
    for k, p in enumerate(line):
        ahead = line[min(k + 1, len(line) - 1)]
        behind = line[max(k - 1, 0)]
        along = [q - o for q, o in zip(ahead, behind)]
        size = math.hypot(*along) or 1
        along = [v / size for v in along]
        for j in range(5):
            a = j * TAU / 5 + k * 0.8
            out = (math.cos(a), -abs(math.sin(a)) if open_back else math.sin(a), 0)
            if abs(along[2]) < 0.7:  # a level run: needles point up, down and out; an upright one: sideways and out
                out = (0, out[1], out[0])
                out = (-along[2] * out[2], out[1], out[2])
            tip = tuple(p[i] + (out[i] * 1.0 + along[i] * 0.75) * r * rng.uniform(0.95, 1.3) for i in range(3))
            limb(f"{name} tuft.{k}.{j}", p, tip, r * 0.46, 0.004, ("pine", "pine_dark", "pine", "pine_light")[(k + j) % 4], c, verts=4)
        front = (p[0], p[1] - r * 0.85, p[2])
        if lights and k % 3 == 1:
            sphere(f"{name} bulb.{k}", front[0], front[1], front[2] - r * 0.25, r * 0.27, BULBS[(k // 3) % 4], c, segments=6, rings=4)
        elif baubles and k % 9 == 3:
            sphere(f"{name} bauble.{k}", front[0], front[1], front[2] - r * 0.7, r * 0.5, BAUBLES[(k // 9) % 4], c, segments=8, rings=6)
        elif k % 6 == 0:
            for j in range(3):
                sphere(f"{name} berry.{k}.{j}", front[0] + r * 0.28 * math.cos(j * 2.1), front[1], front[2] + r * 0.28 * math.sin(j * 2.1), r * 0.17, "berry", c, segments=5, rings=3)


def bow(c, name, x, y, z, s=1.0, mat="berry", tails=True):
    """A soft ribbon bow: two full loops, a knot and two tails."""
    for d in (-1, 1):
        sphere(f"{name} loop.{d}", x + d * 0.13 * s, y, z + 0.03 * s, 0.11 * s, mat, c, segments=8, rings=5, scale=(1.25, 0.5, 0.8))
        sphere(f"{name} hollow.{d}", x + d * 0.145 * s, y - 0.035 * s, z + 0.03 * s, 0.065 * s, "wall_red" if mat == "berry" else mat, c, segments=7, rings=4, scale=(1.2, 0.5, 0.7))
        if tails:
            box(f"{name} tail.{d}", x + d * 0.09 * s, y + 0.01 * s, z - 0.36 * s, 0.09 * s, 0.025 * s, 0.36 * s, mat, c, rot=(0, d * -0.26, 0))
    sphere(f"{name} knot", x, y - 0.04 * s, z + 0.02 * s, 0.055 * s, mat, c, segments=7, rings=5)


def ring(r, x=0.0, y=0.0, z=0.0, n=28, a0=0.0, a1=TAU):
    return [(x + math.cos(a0 + (a1 - a0) * k / n) * r, y, z + math.sin(a0 + (a1 - a0) * k / n) * r) for k in range(n + 1)]


def sagging(x0, x1, z0, z1, sag, y=-0.08, n=14):
    return [(x0 + (x1 - x0) * k / n, y, z0 + (z1 - z0) * k / n - sag * 4 * (k / n) * (1 - k / n)) for k in range(n + 1)]


def flat(c, name, x, y, w, d, top, mat):
    """One flat piece of a carpet, from the floor up to its height."""
    box(name, x, y, 0, w, d, top, mat, c)


def stitch(c, name, art, colours, x, y, cell, put, wide=1.0):
    """
    Draws a pattern from rows of letters (top row first, centred on x, y), one flat piece for each run of a letter.
    put(name, x, y, w, h, colour) places a piece, so the same patterns serve carpets and hangings.
    """
    rows = [r for r in art.strip("\n").split("\n")]
    for j, row in enumerate(rows):
        k = 0
        while k < len(row):
            m = row[k]
            e = k
            while e < len(row) and row[e] == m:
                e += 1
            if m in colours:
                put(f"{name}.{j}.{k}", x + ((k + e) / 2 - len(row) / 2) * cell * wide, y + (len(rows) / 2 - j - 0.5) * cell, (e - k) * cell * wide, cell, colours[m])
            k = e


DEER = """
.#.#.....#.#.
.#.#.#.#.#.#.
.###.#.#.###.
...###.###...
.....###.....
....#####....
....#####....
.....###.....
"""
STAG = """
#.#...#.#.....
#.#.#.#.#.....
.###.###......
...###........
..####........
#####.......#.
..###########.
...##########.
...##########.
...##.....###.
...#.#....#.#.
...#.#....#.#.
...#.#....#.#.
"""
TREE = """
....o....
....#....
...###...
..#####..
...###...
..#####..
.#######.
..#####..
.#######.
#########
....|....
"""
FLAKE = """
...#.#.#...
#...###...#
.#...#...#.
..#..#..#..
#..#.#.#..#
##########.
#..#.#.#..#
..#..#..#..
.#...#...#.
#...###...#
...#.#.#...
""".replace("##########.", "###########")
HEART = """
.##.##.
#######
#######
.#####.
..###..
...#...
"""


def carpet_base(c, w, d, edge, field, band, fringe="crate_light"):
    flat(c, "Edge", 0, 0, w, d, 0.006, edge)
    flat(c, "Band", 0, 0, w - 0.14, d - 0.14, 0.0085, band)
    flat(c, "Field", 0, 0, w - 0.26, d - 0.26, 0.011, field)
    return w, d, fringe


def fringe_ends(c, w, d, mat="crate_light"):
    n = round(w / 0.075)
    for s in (-1, 1):
        for k in range(n):
            flat(c, f"Fringe.{s}.{k}", -w / 2 + (k + 0.5) * w / n, s * (d / 2 + 0.05), 0.035, 0.11 + 0.02 * (k % 2), 0.005, mat)


# ================================================================ carpets

def deco_carpet_runner(c):
    """A long red hall runner, 1.5 x 4.6 along Y: green edge, gold line, a snowflake or a tree every pace."""
    w, d = 1.5, 4.6
    carpet_base(c, w, d, "pine_dark", "rug_a", "gold")
    fringe_ends(c, w, d)
    put = lambda n, x, y, ww, h, m: flat(c, n, x, y, ww, h, 0.0145, m)
    for k in range(5):
        y = -1.72 + k * 0.86
        if k % 2:
            stitch(c, f"Tree.{k}", TREE, {"#": "pine", "o": "gold", "|": "boot"}, 0, y, 0.058, put)
        else:
            stitch(c, f"Flake.{k}", FLAKE, {"#": "snow"}, 0, y, 0.056, put)
        for s in (-1, 1):
            flat(c, f"Dot.{k}.{s}", s * 0.48, y, 0.07, 0.07, 0.0145, "gold")
    for k in range(6):
        y = -2.15 + k * 0.86
        for s in (-1, 1):
            flat(c, f"Side.{k}.{s}", s * 0.48, y, 0.12, 0.05, 0.0145, "snow")


def deco_carpet_fair(c):
    """A big Fair Isle carpet, 3.4 x 2.3: rows of reindeer, trees, hearts and zigzags like a Christmas jumper."""
    w, d = 3.4, 2.3
    carpet_base(c, d and w, d, "wall_red", "wall_cream", "pine")
    fringe = round(d / 0.08)
    for s in (-1, 1):
        for k in range(fringe):
            flat(c, f"Fringe.{s}.{k}", s * (w / 2 + 0.05), -d / 2 + (k + 0.5) * d / fringe, 0.11 + 0.02 * (k % 2), 0.035, 0.005, "crate_light")
    put = lambda n, x, y, ww, h, m: flat(c, n, x, y, ww, h, 0.0145, m)
    for k in range(3):  # the middle band: stags either side of a tree
        x = -1.05 + k * 1.05
        if k == 1:
            stitch(c, "Mid tree", TREE, {"#": "pine", "o": "gold", "|": "boot"}, x, 0, 0.058, put)
        else:
            art = STAG if k == 0 else "\n".join(r[::-1] for r in STAG.strip("\n").split("\n"))
            stitch(c, f"Stag.{k}", art, {"#": "rug_a"}, x, 0, 0.052, put)
    for s in (-1, 1):
        flat(c, f"Stripe a.{s}", 0, s * 0.43, w - 0.26, 0.05, 0.0145, "rug_a")
        flat(c, f"Stripe b.{s}", 0, s * 0.98, w - 0.26, 0.05, 0.0145, "pine")
        for k in range(9):
            x = -1.36 + k * 0.34
            if k % 2:
                stitch(c, f"Heart.{s}.{k}", HEART, {"#": "rug_a"}, x, s * 0.7, 0.036, put)
            else:
                for j in range(5):
                    flat(c, f"Star.{s}.{k}.{j}", x, s * 0.7 + (j - 2) * 0.045, 0.045 * (5 - 2 * abs(j - 2)), 0.045, 0.0145, "pine")


def deco_carpet_snowflake(c):
    """A round midnight-blue carpet, 3 m across, with one great snowflake."""
    disc("Edge", 0, 0, 0, 1.5, 1.5, 0.006, "snow", c, verts=36)
    disc("Band", 0, 0, 0, 1.42, 1.42, 0.0085, "wall_blue", c, verts=36)
    disc("Line", 0, 0, 0, 1.26, 1.26, 0.0105, "ice", c, verts=36)
    disc("Field", 0, 0, 0, 1.22, 1.22, 0.0125, "wall_blue", c, verts=36)
    for k in range(6):
        a = k * TAU / 6
        x, y = math.cos(a), math.sin(a)
        box(f"Arm.{k}", x * 0.55, y * 0.55, 0, 1.06, 0.075, 0.0155, "snow", c, rot=(0, 0, a))
        for r, ln in ((0.42, 0.24), (0.68, 0.32), (0.92, 0.2)):
            for s in (-1, 1):
                b = a + s * 0.95
                box(f"Barb.{k}.{r}.{s}", x * r + math.cos(b) * ln / 2, y * r + math.sin(b) * ln / 2, 0, ln, 0.055, 0.0155, "snow", c, rot=(0, 0, b))
        a += TAU / 12
        disc(f"Dot.{k}", math.cos(a) * 1.02, math.sin(a) * 1.02, 0, 0.055, 0.055, 0.0155, "ice", c, verts=8)
    disc("Heart", 0, 0, 0, 0.16, 0.16, 0.016, "ice", c, verts=6)


def deco_carpet_star(c):
    """A poinsettia carpet, 2.4 m across: two rounds of red petals on green leaves."""
    def petal(name, a, r0, r1, w, top, m):
        mid = (r0 + r1) / 2
        disc(name, 0, 0, 0, 1, 1, top, m, c, verts=12)
        ob = c.objects[name]
        ca, sa = math.cos(a), math.sin(a)
        for v in ob.data.vertices:
            lx, ly = v.co.x * (r1 - r0) / 2, v.co.y * w * (1 - 0.35 * v.co.x)
            v.co.x, v.co.y = (mid + lx) * ca - ly * sa, (mid + lx) * sa + ly * ca
    for k in range(8):
        petal(f"Leaf.{k}", (k + 0.5) * TAU / 8, 0.2, 1.22, 0.27, 0.005 + 0.0004 * k, "pine" if k % 2 else "pine_dark")
    for k in range(8):
        petal(f"Petal.{k}", k * TAU / 8, 0.05, 1.08, 0.25, 0.0095 + 0.0004 * (k % 2) * 3, "rug_a" if k % 2 else "berry")
    for k in range(6):
        petal(f"Inner.{k}", (k + 0.3) * TAU / 6, 0.0, 0.62, 0.17, 0.0135 + 0.0012 * (k % 2), "berry" if k % 2 else "rug_a")
    for k in range(7):
        a = k * TAU / 6
        r = 0.1 if k < 6 else 0
        disc(f"Middle.{k}", math.cos(a) * r, math.sin(a) * r, 0, 0.05, 0.05, 0.016, "gold", c, verts=8)


def deco_carpet_braided(c):
    """A cosy oval of braided rag, 2.7 x 1.7, each round a different colour."""
    mats = ("rug_c", "rug_b", "rug_a", "wall_cream", "wall_blue", "rug_b", "rug_a", "rug_c", "wall_cream")
    n = len(mats)
    for k, m in enumerate(mats):
        t = 1 - k / n
        disc(f"Round.{k}", 0, 0, 0, 0.5 + 0.85 * t if k else 1.35, 0.85 * t, 0.005 + k * 0.00125, m, c, verts=30)
    for k in range(40):  # the outside round shows its plait
        a = k * TAU / 40
        box(f"Plait.{k}", math.cos(a) * 1.33, math.sin(a) * 0.835, 0, 0.12, 0.07, 0.0085, ("rug_a", "rug_b", "rug_c")[k % 3], c, rot=(0, 0, math.atan2(math.cos(a) * 0.835, -math.sin(a) * 1.33) + 0.5))


def deco_rug_fleece(c):
    """A soft white fleece, about 1.7 x 1.1: rounded, low clumps. It lies in reading corners, never under the player's work."""
    rng = random.Random(3)
    disc("Hide", 0, 0, 0, 0.8, 0.5, 0.02, "snow_shade", c, verts=18)
    for k in range(34):
        a, r = rng.uniform(0, TAU), math.sqrt(rng.uniform(0, 1))
        sphere(f"Clump.{k}", math.cos(a) * r * 0.76, math.sin(a) * r * 0.46, 0.018, rng.uniform(0.12, 0.18), ("snow", "white", "snow")[k % 3], c, segments=7, rings=4, scale=(1.1, 1, 0.22))


def deco_doormat(c):
    """A bristly mat that says HO HO HO."""
    flat(c, "Mat", 0, 0, 1.5, 0.72, 0.012, "burlap")
    flat(c, "Edge", 0, 0, 1.4, 0.62, 0.0135, "bear_fur")
    flat(c, "Middle", 0, 0, 1.34, 0.56, 0.0145, "burlap")
    art = """
#.#.###...#.#.###...#.#.###
#.#.#.#...#.#.#.#...#.#.#.#
###.#.#...###.#.#...###.#.#
#.#.#.#...#.#.#.#...#.#.#.#
#.#.###...#.#.###...#.#.###
"""
    stitch(c, "Ho", art, {"#": "rug_a"}, 0, 0, 0.062, lambda n, x, y, w, h, m: flat(c, n, x, y, w, h, 0.016, m), wide=0.72)


# ================================================================ wreaths and garlands

def deco_wreath_grand(c):
    """The big one, 1.3 m across: thick pine, bulbs, glass baubles and a proper bow."""
    pine(c, "Wreath", ring(0.5, y=-0.1), r=0.15, seed=4)
    for k in range(6):
        a = k * TAU / 6 + 0.3
        sphere(f"Glass.{k}", math.cos(a) * 0.5, -0.26, math.sin(a) * 0.5, 0.068, BAUBLES[k % 4], c, segments=9, rings=6)
    bow(c, "Bow", 0, -0.3, -0.5, 1.35)


def deco_wreath_holly(c):
    """A holly ring, 0.8 m across: pointed leaves, berries and two gold bells."""
    torus("Twigs", 0, -0.05, 0, 0.3, 0.035, "log", c, rot=(math.pi / 2, 0, 0), segments=(18, 5))
    for k in range(22):
        a = k * TAU / 22
        lean = 0.75 if k % 2 else -0.75
        p = (math.cos(a) * 0.3, -0.07, math.sin(a) * 0.3)
        q = (p[0] + math.cos(a + lean) * 0.17, -0.12, p[2] + math.sin(a + lean) * 0.17)
        m = [(p[i] + q[i]) / 2 for i in range(3)]
        limb(f"Leaf a.{k}", p, m, 0.012, 0.05, "pine" if k % 3 else "pine_light", c, verts=4)
        limb(f"Leaf b.{k}", m, q, 0.05, 0.004, "pine" if k % 3 else "pine_light", c, verts=4)
        if k % 3 == 0:
            for j in range(3):
                sphere(f"Berry.{k}.{j}", p[0] + 0.03 * math.cos(j * 2.1), -0.14, p[2] + 0.03 * math.sin(j * 2.1), 0.026, "berry", c, segments=6, rings=4)
    for s in (-1, 1):
        cone(f"Bell.{s}", s * 0.07, -0.12, -0.33, 0.075, 0.025, 0.12, "gold", c, verts=10, rot=(0, s * 0.35, 0))
        sphere(f"Clapper.{s}", s * 0.09, -0.12, -0.4, 0.02, "boot", c, segments=6, rings=4)
    bow(c, "Bow", 0, -0.13, -0.22, 0.75)


def deco_wreath_candy(c):
    """A candy-striped ring, 0.8 m across, with a sprig of pine and a green bow."""
    n = 18
    for k in range(n):
        a0, a1 = k * TAU / n, (k + 1) * TAU / n
        limb(f"Stripe.{k}", (math.cos(a0) * 0.32, -0.08, math.sin(a0) * 0.32), (math.cos(a1) * 0.32, -0.08, math.sin(a1) * 0.32), 0.07, 0.07, "berry" if k % 2 else "white", c, verts=8)
    pine(c, "Sprig", ring(0.32, y=-0.12, n=8, a0=math.pi * 1.25, a1=math.pi * 1.75), r=0.1, seed=8, lights=False)
    bow(c, "Bow", 0, -0.24, -0.32, 0.95, "wall_green")


def deco_swag(c):
    """2.6 m of garland looped along a wall, with a bow and a hanging tail at each end so they join up in a row."""
    pine(c, "Swag", sagging(-1.3, 1.3, 0, 0, 0.36), r=0.12, seed=2)
    for s in (-1, 1):
        bow(c, f"Bow.{s}", s * 1.3, -0.21, 0.02, 0.85)


def deco_window_dress(c):
    """Greenery for the head of a window 2.4 m wide: a swag with drops down both sides and a holly heart in the middle."""
    pine(c, "Head", sagging(-1.25, 0, 0, 0, 0.16) + sagging(0, 1.25, 0, 0, 0.16)[1:], r=0.1, seed=5)
    for s in (-1, 1):
        pine(c, f"Drop.{s}", [(s * 1.28, -0.08, 0), (s * 1.3, -0.08, -0.75)], r=0.085, seed=6 + s)
        cone(f"Drop bell.{s}", s * 1.3, -0.12, -0.86, 0.07, 0.025, 0.11, "gold", c, verts=10)
        bow(c, f"Side bow.{s}", s * 1.28, -0.2, 0.02, 0.6)
    bow(c, "Middle bow", 0, -0.21, 0.02, 0.9)


def deco_door_garland(c):
    """Garland round a doorway 2.9 m wide and 3 m high: up both sides and over the top. Stands on the floor."""
    w, h = 1.45, 2.95
    left = [(-w, -0.12, z) for z in (0.12, 0.9, 1.7, h - 0.25)]
    over = [(-w + 0.12, -0.12, h - 0.06), (-w / 2, -0.12, h + 0.02), (0, -0.12, h + 0.05), (w / 2, -0.12, h + 0.02), (w - 0.12, -0.12, h - 0.06)]
    pine(c, "Round", left + over + [(-x, y, z) for x, y, z in reversed(left)], r=0.13, seed=9)
    bow(c, "Top bow", 0, -0.29, h + 0.05, 1.5)
    for s in (-1, 1):
        bow(c, f"Corner bow.{s}", s * w, -0.27, h - 0.14, 0.95)
        for k in range(3):
            sphere(f"Foot bauble.{s}.{k}", s * (w + 0.1 * (k - 1)), -0.24, 0.1 + 0.07 * (k == 1), 0.09, BAUBLES[k], c, segments=9, rings=6)


def deco_garland_post(c):
    """A garland wound up a post 0.3 m thick and 2.4 m high. Stands on the floor, centred on the post."""
    n = 40
    pts = [(math.cos(k * TAU * 3 / n) * 0.25, math.sin(k * TAU * 3 / n) * 0.25, 0.25 + 2.1 * k / n) for k in range(n + 1)]
    pine(c, "Spiral", pts, r=0.075, seed=12, open_back=False, step=0.12)


# ================================================================ things that hang on walls

def _banner(c, w, h, field, trim):
    cyl("Pole", 0, -0.06, 0, 0.025, w + 0.24, "X", "gold", c, verts=8)
    for s in (-1, 1):
        sphere(f"Knob.{s}", s * (w / 2 + 0.13), -0.06, 0, 0.045, "gold", c, segments=8, rings=5)
    box("Cloth edge", 0, -0.045, -h, w, 0.03, h, trim, c)
    box("Cloth", 0, -0.053, -h + 0.05, w - 0.1, 0.03, h - 0.08, field, c)
    n = 5
    for k in range(n):  # a pointed hem with a tassel on each point
        x = -w / 2 + (k + 0.5) * w / n
        cone(f"Hem.{k}", x, -0.045, -h - 0.07, 0.006, w / n / 1.42, 0.14, trim, c, verts=4, rot=(0, 0, math.pi / 4))
        ob = c.objects[f"Hem.{k}"]
        for v in ob.data.vertices:
            v.co.y *= 0.03 / (w / n)
        sphere(f"Tassel.{k}", x, -0.05, -h - 0.16, 0.03, "gold", c, segments=6, rings=4)


def _on_banner(c, top=0.075):
    return lambda n, x, y, w, h, m: box(n, x, -top + 0.012, y - h / 2, w, 0.02, h, m, c)


def deco_banner_deer(c):
    """A woven hanging, 1.2 x 1.7: a stag under a star, hearts below. Hung from its pole."""
    _banner(c, 1.2, 1.7, "rug_a", "gold")
    put = _on_banner(c)
    stitch(c, "Stag", STAG, {"#": "crate_light"}, 0, -0.78, 0.068, put)
    for k in range(5):
        stitch(c, f"Flake.{k}", ".#.\n###\n.#.", {"#": "snow"}, -0.42 + k * 0.21, -0.2 - 0.07 * (k % 2), 0.032, put)
    for z in (-1.3, -1.6):
        box(f"Line.{z}", 0, -0.063, z, 1.08, 0.02, 0.03, "gold", c)
    for k in range(4):
        stitch(c, f"Heart.{k}", HEART, {"#": "crate_light"}, -0.39 + k * 0.26, -1.43, 0.026, put)


def deco_banner_tree(c):
    """A woven hanging, 1.2 x 1.7: a tree with a star and candles, on green."""
    _banner(c, 1.2, 1.7, "wall_green", "berry")
    put = _on_banner(c)
    stitch(c, "Tree", TREE, {"#": "pine_light", "o": "star_glow", "|": "log_end"}, 0, -0.72, 0.093, put)
    for k, (x, z) in enumerate(((0.0, -0.45), (-0.14, -0.62), (0.12, -0.7), (-0.02, -0.84), (0.24, -0.98), (-0.24, -1.0), (0.05, -1.05))):
        box(f"Bauble.{k}", x, -0.077, z, 0.05, 0.02, 0.05, ("gold", "berry", "bulb_blue")[k % 3], c)
    for k in range(6):
        x = (-0.44, 0.42, -0.4, 0.44, -0.46, 0.46)[k]
        stitch(c, f"Flake.{k}", ".#.\n###\n.#.", {"#": "snow"}, x, -0.25 - (k // 2) * 0.36 - 0.1 * (k % 2), 0.034, put)
    box("Line", 0, -0.063, -1.4, 1.08, 0.02, 0.035, "gold", c)
    for k in range(3):
        box(f"Gift.{k}", -0.32 + k * 0.32, -0.065, -1.38 - 0.24, 0.2, 0.02, 0.17, ("berry", "gold", "gift_a")[k], c)
        box(f"Gift ribbon.{k}", -0.32 + k * 0.32, -0.069, -1.38 - 0.24, 0.035, 0.02, 0.17, "snow", c)


def deco_stockings(c):
    """Six stockings on a cord, 2 m long, all knitted differently and all stuffed."""
    pts = sagging(-1.0, 1.0, 0, 0, 0.1, y=-0.05, n=10)
    for k, (a, b) in enumerate(zip(pts, pts[1:])):
        limb(f"Cord.{k}", a, b, 0.01, 0.01, "gold", c, verts=4)
    looks = (("berry", "snow"), ("pine", "gold"), ("gift_a", "snow"), ("snow", "berry"), ("gold", "pine"), ("berry", "pine"))
    for k, (a, b) in enumerate(looks):
        x = -0.83 + k * 0.33
        z = -0.1 * 4 * ((x + 1) / 2) * (1 - (x + 1) / 2)
        for j in range(4):  # striped leg
            cyl(f"Leg.{k}.{j}", x, -0.08, z - 0.13 - j * 0.075, 0.075, 0.075, "Z", b if j % 2 and k % 2 else a, c, verts=9)
        sphere(f"Heel.{k}", x + 0.01, -0.08, z - 0.42, 0.08, b, c, segments=8, rings=6)
        sphere(f"Toe.{k}", x + 0.09, -0.09, z - 0.44, 0.07, a, c, segments=8, rings=6, scale=(1.4, 1, 0.9))
        torus(f"Cuff.{k}", x, -0.08, z - 0.07, 0.072, 0.03, "snow" if a != "snow" else "berry", c, segments=(10, 5))
        if k % 3 == 0:  # a candy cane, a parcel or a bear's ears stick out
            limb(f"Cane.{k}", (x, -0.08, z - 0.06), (x, -0.08, z + 0.12), 0.013, 0.013, "white", c, verts=6)
            limb(f"Cane hook.{k}", (x, -0.08, z + 0.12), (x + 0.06, -0.08, z + 0.13), 0.013, 0.013, "berry", c, verts=6)
        elif k % 3 == 1:
            box(f"Parcel.{k}", x, -0.08, z - 0.06, 0.09, 0.08, 0.12, "gift_a", c, rot=(0, 0.2, 0))
            box(f"Parcel ribbon.{k}", x, -0.08, z - 0.06, 0.02, 0.084, 0.123, "gold", c, rot=(0, 0.2, 0))
        else:
            sphere(f"Bear.{k}", x, -0.08, z + 0.01, 0.055, "bear_fur", c, segments=8, rings=6)
            for s in (-1, 1):
                sphere(f"Bear ear.{k}.{s}", x + s * 0.042, -0.08, z + 0.055, 0.02, "bear_light", c, segments=6, rings=4)


def deco_cards(c):
    """Christmas cards pegged on a string, 2.2 m long."""
    pts = sagging(-1.1, 1.1, 0, 0, 0.14, y=-0.04, n=12)
    for k, (a, b) in enumerate(zip(pts, pts[1:])):
        limb(f"String.{k}", a, b, 0.007, 0.007, "straw", c, verts=4)
    for k in range(9):
        x = -0.92 + k * 0.23
        t = (x + 1.1) / 2.2
        z = -0.14 * 4 * t * (1 - t)
        tilt = 0.07 * math.sin(k * 2.3)
        w, h = (0.17, 0.23) if k % 2 else (0.2, 0.18)
        box(f"Card.{k}", x, -0.05, z - h, w, 0.012, h, ("white", "berry", "crate_light", "wall_green", "wall_blue")[k % 5], c, rot=(0, tilt, 0))
        box(f"Peg.{k}", x, -0.06, z - 0.03, 0.018, 0.02, 0.055, "log_end", c)
        m = k % 4
        if m == 0:
            cone(f"Print.{k}", x, -0.06, z - h * 0.5, 0.055, 0, 0.12, "pine", c, verts=4)
        elif m == 1:
            sphere(f"Print.{k}", x, -0.06, z - h * 0.6, 0.045, "snow", c, segments=7, rings=5, scale=(1, 0.3, 1))
            sphere(f"Print b.{k}", x, -0.06, z - h * 0.33, 0.03, "snow", c, segments=7, rings=5, scale=(1, 0.3, 1))
        elif m == 2:
            sphere(f"Print.{k}", x, -0.06, z - h * 0.5, 0.05, "berry", c, segments=8, rings=5, scale=(1, 0.3, 1))
        else:
            box(f"Print.{k}", x, -0.058, z - h * 0.75, 0.1, 0.012, 0.09, "gold", c)


def deco_bells(c):
    """Two sleigh-sized bells on a ribbon, with holly."""
    for s in (-1, 1):
        limb(f"Ribbon.{s}", (0, -0.05, 0), (s * 0.13, -0.1, -0.26), 0.018, 0.018, "berry", c, verts=4)
        cone(f"Bell.{s}", s * 0.15, -0.13, -0.39, 0.14, 0.07, 0.2, "gold", c, verts=14, rot=(0, -s * 0.3, 0))
        sphere(f"Crown.{s}", s * 0.125, -0.13, -0.29, 0.075, "gold", c, segments=10, rings=6)
        torus(f"Lip.{s}", s * 0.18, -0.13, -0.485, 0.138, 0.018, "gold", c, rot=(0, -s * 0.3, 0), segments=(14, 5))
        sphere(f"Clapper.{s}", s * 0.19, -0.13, -0.53, 0.04, "boot", c, segments=7, rings=5)
        for k in range(3):
            a = math.pi / 2 + s * (0.5 + k * 0.55)
            limb(f"Holly.{s}.{k}", (0, -0.08, -0.02), (math.cos(a) * 0.24, -0.1, math.sin(a) * 0.2 - 0.02), 0.05, 0.004, "pine", c, verts=4)
    bow(c, "Bow", 0, -0.13, 0, 1.0)


# ================================================================ things that hang from the ceiling

def deco_paper_chain(c):
    """A paper chain, 3.2 m long, looping down from two pins."""
    n = 26
    for k in range(n):
        t = k / (n - 1)
        x, z = -1.6 + 3.2 * t, -0.04 - 0.42 * 4 * t * (1 - t)
        slope = math.atan(-0.42 * 4 * (1 - 2 * t) / 3.2)
        torus(f"Link.{k}", x, 0, z, 0.075, 0.012, ("berry", "snow", "pine", "gold")[k % 4], c, rot=(math.pi / 2 if k % 2 else 0.35, slope, 0), scale=(1.15, 1, 1), segments=(9, 4))


def deco_snowflakes(c):
    """Five cut-paper snowflakes on threads of different lengths."""
    for n, (x, y, drop, r) in enumerate(((0, 0, 0.62, 0.17), (-0.42, 0.12, 0.38, 0.12), (0.4, -0.08, 0.42, 0.13), (-0.2, -0.22, 0.86, 0.1), (0.24, 0.2, 0.8, 0.11))):
        cyl(f"Thread.{n}", x, y, -drop / 2, 0.004, drop, "Z", "silver", c, verts=3)
        turn = n * 0.7
        for k in range(3):
            a = k * math.pi / 3
            box(f"Arm.{n}.{k}", x, y, -drop - r - 0.016, r * 2, 0.012, 0.032, "white", c, rot=(0, a, turn))
        for k in range(6):
            a = k * math.pi / 3
            px, pz = math.cos(a) * r * 0.66, math.sin(a) * r * 0.66
            sphere(f"Tip.{n}.{k}", x + px * math.cos(turn), y + px * math.sin(turn), -drop - r + pz, r * 0.17, "ice", c, segments=6, rings=4, scale=(1, 0.5, 1))


def deco_baubles(c):
    """A bunch of great glass baubles on ribbons, under a tuft of pine."""
    for k in range(9):
        a = k * TAU / 9
        limb(f"Tuft.{k}", (0, 0, -0.02), (math.cos(a) * 0.26, math.sin(a) * 0.26, -0.1), 0.055, 0.004, ("pine", "pine_dark")[k % 2], c, verts=4)
    for k, (x, y, drop, r) in enumerate(((0, 0, 0.62, 0.15), (0.17, 0.06, 0.36, 0.11), (-0.15, 0.09, 0.42, 0.12), (0.03, -0.17, 0.3, 0.1), (-0.08, -0.1, 0.84, 0.085))):
        m = ("berry", "gold", "gift_a", "silver", "pine_light")[k]
        cyl(f"Ribbon.{k}", x, y, -drop / 2, 0.007, drop, "Z", "berry" if k % 2 else "gold", c, verts=4)
        sphere(f"Bauble.{k}", x, y, -drop - r, r, m, c, segments=12, rings=8)
        cyl(f"Cap.{k}", x, y, -drop - 0.004, r * 0.26, 0.035, "Z", "gold", c, verts=8)
        torus(f"Band.{k}", x, y, -drop - r, r * 0.985, r * 0.07, "snow" if k % 2 == 0 else "gold", c, segments=(14, 4))


# ================================================================ things that stand

def deco_poinsettia(c):
    """A potted poinsettia, 0.55 m high: for sills, counters and corners."""
    cone("Pot", 0, 0, 0.1, 0.1, 0.14, 0.2, "gold", c, verts=12)
    torus("Rim", 0, 0, 0.2, 0.14, 0.018, "gold", c, segments=(12, 5))
    disc("Earth", 0, 0, 0.18, 0.13, 0.13, 0.02, "boot", c, verts=12)
    limb("Stem", (0, 0, 0.18), (0, 0, 0.36), 0.02, 0.02, "pine_dark", c, verts=5)
    def leaf(name, a, r, z0, z1, w, m, y=0, x=0):
        p, q = (x, y, z0), (x + math.cos(a) * r, y + math.sin(a) * r, z1)
        mid = tuple((i + j) / 2 + (0.02 if n == 2 else 0) for n, (i, j) in enumerate(zip(p, q)))
        limb(name + " a", p, mid, 0.008, w, m, c, verts=4)
        limb(name + " b", mid, q, w, 0.003, m, c, verts=4)
    for k in range(8):
        leaf(f"Leaf.{k}", k * TAU / 8, 0.26, 0.28, 0.24 + 0.05 * (k % 2), 0.045, ("pine", "pine_dark")[k % 2])
    for f, (x, y, z, s) in enumerate(((0, -0.02, 0.42, 1.0), (0.13, 0.07, 0.36, 0.75), (-0.13, 0.05, 0.37, 0.75))):
        for k in range(7):
            leaf(f"Petal.{f}.{k}", k * TAU / 7 + f, 0.19 * s, z, z + 0.035 * (k % 2), 0.038 * s, ("berry", "rug_a")[k % 2], y, x)
        for k in range(3):
            sphere(f"Bud.{f}.{k}", x + 0.02 * math.cos(k * 2.1), y + 0.02 * math.sin(k * 2.1), z + 0.03, 0.017, "gold", c, segments=5, rings=4)


def deco_candle_bridge(c):
    """A wooden arch of seven candles for a window sill, 0.9 m wide."""
    box("Foot", 0, 0, 0, 0.92, 0.12, 0.05, "log", c)
    for s in (-1, 1):
        box(f"Slope.{s}", s * 0.22, 0, 0.1, 0.48, 0.05, 0.05, "log_end", c, rot=(0, s * 0.42, 0))
    for k in range(7):
        x = -0.39 + k * 0.13
        z = 0.24 - abs(k - 3) * 0.055
        box(f"Stem.{k}", x, 0, 0.05, 0.022, 0.03, z - 0.05, "log_end", c)
        cyl(f"Cup.{k}", x, 0, z, 0.028, 0.02, "Z", "gold", c, verts=8)
        cyl(f"Candle.{k}", x, 0, z + 0.06, 0.016, 0.11, "Z", "snow", c, verts=7)
        cone(f"Flame.{k}", x, 0, z + 0.145, 0.017, 0, 0.065, "flame_core", c, verts=6)
    for k in range(9):
        sphere(f"Moss.{k}", -0.4 + k * 0.1, -0.05, 0.05, 0.04, ("pine", "pine_light")[k % 2], c, segments=5, rings=4)
        if k % 2:
            sphere(f"Moss berry.{k}", -0.4 + k * 0.1, -0.09, 0.07, 0.016, "berry", c, segments=5, rings=3)


def deco_little_tree(c):
    """A little lit tree in a basket, 1.45 m high."""
    cone("Basket", 0, 0, 0.14, 0.2, 0.25, 0.28, "straw", c, verts=12)
    for z in (0.06, 0.16, 0.26):
        torus(f"Weave.{z}", 0, 0, z, 0.2 + z * 0.19, 0.02, "burlap", c, segments=(14, 4))
    bow(c, "Basket bow", 0, -0.27, 0.25, 0.6)
    for k in range(4):
        z, r = 0.34 + k * 0.25, 0.46 - k * 0.1
        cone(f"Tier.{k}", 0, 0, z + 0.17, r, 0.03, 0.4, "pine" if k % 2 else "pine_dark", c, verts=11)
        for j in range(7 - k):
            a = j * TAU / (7 - k) + k * 0.5
            m = BULBS[(j + k) % 4]
            sphere(f"Light.{k}.{j}", math.cos(a) * r * 0.94, math.sin(a) * r * 0.94, z + 0.01, 0.032, m, c, segments=6, rings=4)
        for j in range(3):
            a = j * TAU / 3 + k * 1.1
            sphere(f"Bauble.{k}.{j}", math.cos(a) * r * 0.7, math.sin(a) * r * 0.7, z + 0.09, 0.045, BAUBLES[(j + k) % 4], c, segments=8, rings=5)
    for k in range(5):
        a = math.pi / 2 + k * TAU / 5
        limb(f"Star.{k}", (0, 0, 1.4), (math.cos(a) * 0.12, 0, 1.4 + math.sin(a) * 0.12), 0.04, 0.004, "star_glow", c, verts=4)


def deco_cushions(c):
    """A heap of floor cushions and a folded blanket for a reading corner."""
    def cushion(name, x, y, z, s, m, trim, tilt=0.0, turn=0.0):
        sphere(name, x, y, z, s, m, c, segments=10, rings=6, scale=(1, 0.9, 0.32))
        torus(name + " piping", x, y, z, s * 0.9, 0.018, trim, c, scale=(1.06, 0.96, 1), segments=(14, 4))
        sphere(name + " button", x, y, z + s * 0.31, 0.03, trim, c, segments=6, rings=4)
    cushion("Red", -0.28, 0.02, 0.13, 0.4, "berry", "gold")
    cushion("Green", 0.42, 0.1, 0.12, 0.37, "wall_green", "snow")
    cushion("Blue", -0.2, 0.08, 0.34, 0.33, "wall_blue", "snow")
    cushion("Cream", 0.1, -0.42, 0.1, 0.31, "wall_cream", "berry")
    for k in range(3):
        box(f"Blanket.{k}", 0.44, 0.1, 0.235 + k * 0.05, 0.5, 0.36, 0.045, ("rug_a", "crate_light", "rug_a")[k], c, rot=(0, 0, 0.15))
    box("Book", 0.1, -0.42, 0.2, 0.2, 0.26, 0.04, "gift_a", c, rot=(0, 0, 0.5))
    box("Pages", 0.1, -0.42, 0.205, 0.21, 0.24, 0.028, "white", c, rot=(0, 0, 0.5))


def deco_blanket(c):
    """A tartan sleigh blanket hung over a stall's side (a rail 1.33 m high and 0.16 wide, running along X)."""
    for s in (-1, 1):
        box(f"Fall.{s}", 0, s * 0.14, 0.62, 0.95, 0.025, 0.74, "rug_a", c)
        for k in range(4):
            box(f"Check up.{s}.{k}", -0.35 + k * 0.235, s * 0.148, 0.62, 0.05 if k % 2 else 0.09, 0.025, 0.74, "pine" if k % 2 == 0 else "gold", c)
        for k in range(3):
            box(f"Check across.{s}.{k}", 0, s * 0.152, 0.72 + k * 0.23, 0.95, 0.025, 0.04 if k % 2 else 0.08, "pine" if k % 2 == 0 else "gold", c)
        for k in range(12):
            box(f"Fringe.{s}.{k}", -0.44 + k * 0.08, s * 0.14, 0.55, 0.03, 0.015, 0.08, "crate_light", c)
    box("Top", 0, 0, 1.345, 0.95, 0.305, 0.02, "rug_a", c)
    for k in range(4):
        box(f"Top check.{k}", -0.35 + k * 0.235, 0, 1.35, 0.05 if k % 2 else 0.09, 0.315, 0.02, "pine" if k % 2 == 0 else "gold", c)


# name: (builder, solid, wall-mounted). None is solid: they are placed where nobody walks, or lie flat.
MODELS = {name: (fn, False, name in ("deco_wreath_grand", "deco_wreath_holly", "deco_wreath_candy", "deco_swag", "deco_window_dress", "deco_door_garland",
                                     "deco_banner_deer", "deco_banner_tree", "deco_stockings", "deco_cards", "deco_bells"))
          for name, fn in list(globals().items()) if name.startswith("deco_")}
