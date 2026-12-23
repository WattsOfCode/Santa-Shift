"""
Christmas things to stand about the village, and Mumbleflake the yeti with his cave. Built by make_northpole_models.py.
"""
import math
import random

import bpy

from helpers import box, cone, cyl, disc, sphere, torus
from make_models import limb

TAU = math.pi * 2
BULBS = ("bulb_yellow", "lamp_red", "bulb_blue", "lamp_green")


def settle(ob):
    """Bakes an object's place and turn into its mesh, so it exports clean."""
    bpy.ops.object.select_all(action="DESELECT")
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)


def yard_canes(c):
    """Two giant candy canes crossed, with a bow, 2.2 m."""
    for s in (-1, 1):
        pts = [(s * (0.75 - 0.95 * t), 0.06 * s, 1.75 * t) for t in [k / 8 for k in range(9)]]
        hx, hz = pts[-1][0], pts[-1][2]
        for k in range(1, 8):
            a = math.pi * k / 7
            pts.append((hx - s * 0.26 * (1 - math.cos(a)), 0.06 * s, hz + 0.3 * math.sin(a)))
        for k in range(len(pts) - 1):
            limb(f"Cane.{s}.{k}", pts[k], pts[k + 1], 0.085, 0.085, "white" if k % 2 else "berry", c, verts=9)
    for d in (-1, 1):
        box(f"Bow.{d}", d * 0.22, -0.16, 0.72, 0.38, 0.1, 0.24, "pine", c, rot=(0, d * 0.35, 0))
        box(f"Bow tail.{d}", d * 0.13, -0.16, 0.32, 0.13, 0.05, 0.42, "pine", c, rot=(0, d * -0.25, 0))
    sphere("Bow knot", 0, -0.19, 0.84, 0.1, "gold", c, segments=8, rings=6)
    sphere("Heap", 0, 0, 0, 0.95, "snow", c, segments=12, rings=5, scale=(1.15, 0.7, 0.22))


def yard_bench(c):
    """A garden bench under a cushion of snow with a forgotten present on it, 1.7 m, facing -Y."""
    for s in (-1, 1):
        box(f"Leg.{s}", s * 0.7, 0, 0, 0.08, 0.5, 0.36, "iron", c)
        box(f"Back leg.{s}", s * 0.7, 0.25, 0.3, 0.08, 0.07, 0.55, "iron", c, rot=(-0.2, 0, 0))
        torus(f"Arm.{s}", s * 0.7, -0.02, 0.5, 0.19, 0.03, "iron", c, rot=(0, math.pi / 2, 0), segments=(12, 5))
    for k in range(4):
        box(f"Slat.{k}", 0, -0.2 + k * 0.135, 0.36, 1.66, 0.11, 0.04, "berry", c)
    for k in range(3):
        box(f"Back.{k}", 0, 0.29 + k * 0.035, 0.5 + k * 0.14, 1.66, 0.04, 0.1, "berry", c, rot=(-0.2, 0, 0))
    sphere("Snow seat", -0.25, 0, 0.4, 0.5, "snow", c, segments=12, rings=6, scale=(1.15, 0.5, 0.2))
    sphere("Snow back", 0, 0.37, 0.89, 0.8, "snow", c, segments=12, rings=5, scale=(1, 0.09, 0.09))
    box("Present", 0.52, -0.02, 0.4, 0.26, 0.26, 0.22, "pine", c, rot=(0, 0, 0.3))
    box("Present band", 0.52, -0.02, 0.398, 0.266, 0.06, 0.226, "gold", c, rot=(0, 0, 0.3))


def yard_signpost(c):
    """A crooked signpost with five painted fingers, 2.4 m. The game writes the names."""
    cyl("Post", 0, 0, 1.15, 0.07, 2.3, "Z", "log_dark", c, verts=8)
    for k, (z, a, m) in enumerate(((2.0, 0.1, "berry"), (1.72, 2.9, "pine"), (1.44, 0.35, "wall_blue"), (1.16, 3.35, "gold"), (0.88, -0.2, "wall_cream"))):
        x, y = math.cos(a), math.sin(a)
        box(f"Finger.{k}", x * 0.36, y * 0.36 - 0.05, z, 0.78, 0.05, 0.2, m, c, rot=(0, 0.05 * (-1) ** k, a))
        cone(f"Finger tip.{k}", x * 0.82, y * 0.82 - 0.05, z + 0.1, 0.14, 0, 0.17, m, c, verts=4, rot=(0, math.pi / 2, a))
    sphere("Cap", 0, 0, 2.32, 0.15, "snow", c, segments=9, rings=5, scale=(1, 1, 0.6))
    sphere("Foot", 0, 0, 0, 0.4, "snow", c, segments=10, rings=5, scale=(1.2, 1, 0.4))
    for k in range(9):
        a = k * 1.1
        sphere(f"Twine.{k}", math.cos(a) * 0.09, math.sin(a) * 0.09, 0.25 + k * 0.23, 0.04, BULBS[k % 4], c, segments=5, rings=4)


def yard_baubles(c):
    """Three giant glass baubles settled in the snow, the biggest 1.3 m."""
    for k, (x, y, r, m) in enumerate(((-0.5, 0.1, 0.65, "berry"), (0.55, -0.15, 0.48, "gold"), (0.25, 0.6, 0.38, "gift_a"))):
        sphere(f"Bauble.{k}", x, y, r * 0.86, r, m, c, segments=18, rings=12)
        cyl(f"Cap.{k}", x, y, r * 1.86 + 0.03, r * 0.2, 0.12, "Z", "gold", c, verts=12)
        torus(f"Loop.{k}", x, y, r * 1.86 + 0.15, r * 0.13, 0.02, "gold", c, rot=(math.pi / 2, 0, 0), segments=(12, 4))
        for j in range(12):
            a = j * TAU / 12
            sphere(f"Dot.{k}.{j}", x + math.cos(a) * r * 0.99, y + math.sin(a) * r * 0.99, r * 0.86 + 0.06 * r * (-1) ** j, r * 0.09, "white", c, segments=6, rings=4)
        sphere(f"Bed.{k}", x, y, 0, r * 1.15, "snow", c, segments=11, rings=5, scale=(1, 1, 0.26))


def yard_light_deer(c):
    """A reindeer made of wire and fairy lights, grazing, 1.6 m."""
    def run(name, pts):
        for k in range(len(pts) - 1):
            limb(f"{name}.{k}", pts[k], pts[k + 1], 0.018, 0.018, "gold", c, verts=5)
            n = max(1, int(math.dist(pts[k], pts[k + 1]) / 0.11))
            for j in range(n):
                t = j / n
                sphere(f"{name} bulb.{k}.{j}", *(a + (b - a) * t for a, b in zip(pts[k], pts[k + 1])), 0.036, "lamp_glow" if j % 3 else "white", c, segments=5, rings=4)
    for s in (-1, 1):
        x = s * 0.16
        run(f"Flank.{s}", [(x, -0.45, 0.95), (x, 0.1, 1.02), (x, 0.55, 0.95), (x, 0.55, 0.7), (x, 0.0, 0.62), (x, -0.42, 0.68), (x, -0.45, 0.95)])
        run(f"Front leg.{s}", [(x, -0.4, 0.68), (x * 1.1, -0.44, 0.36), (x, -0.4, 0.02)])
        run(f"Back leg.{s}", [(x, 0.5, 0.7), (x * 1.1, 0.62, 0.38), (x, 0.52, 0.02)])
        run(f"Antler.{s}", [(s * 0.05, -0.78, 1.45), (s * 0.2, -0.66, 1.66), (s * 0.17, -0.74, 1.86)])
        run(f"Tine.{s}", [(s * 0.14, -0.7, 1.58), (s * 0.24, -0.86, 1.68)])
    run("Neck", [(0, -0.42, 0.95), (0, -0.68, 1.36), (0, -0.98, 1.26), (0, -0.7, 1.18), (0, -0.44, 0.74)])
    sphere("Nose", 0, -1.0, 1.26, 0.06, "lamp_red", c, segments=8, rings=5)


def yard_firepit(c):
    """A ring of stones with a merry fire, log seats round it and a kettle, 3 m across."""
    rng = random.Random(2)
    for k in range(11):
        a = k * TAU / 11
        sphere(f"Stone.{k}", math.cos(a) * 0.58, math.sin(a) * 0.58, 0.1, 0.17, rng.choice(("stone_a", "stone_b", "stone_c")), c, segments=7, rings=5, scale=(1.1, 1, 0.8))
    disc("Ash", 0, 0, 0.0, 0.52, 0.52, 0.03, "soot", c, verts=14)
    for k in range(5):
        a = k * TAU / 5
        limb(f"Log.{k}", (math.cos(a) * 0.42, math.sin(a) * 0.42, 0.05), (math.cos(a) * 0.05, math.sin(a) * 0.05, 0.5), 0.06, 0.05, "log_dark", c, verts=7)
    for k, (x, y, h) in enumerate(((0, 0, 0.95), (0.16, 0.1, 0.62), (-0.15, 0.08, 0.7), (0.05, -0.16, 0.6))):
        cone(f"Flame.{k}", x, y, 0.16 + h / 2, 0.17, 0, h, "flame", c, verts=7)
        cone(f"Core.{k}", x, y, 0.12 + h * 0.3, 0.09, 0, h * 0.6, "flame_core", c, verts=6)
    for k, a in enumerate((0.4, 2.3, 4.2)):
        x, y = math.cos(a) * 1.5, math.sin(a) * 1.5
        ob = cyl(f"Seat.{k}", 0, 0, 0, 0.2, 1.15, "X", "log", c, verts=10)
        ob.rotation_euler = (0, 0, a + math.pi / 2)
        ob.location = (x, y, 0.2)
        sphere(f"Seat snow.{k}", x * 1.04, y * 1.04, 0.36, 0.34, "snow", c, segments=9, rings=5, scale=(1, 1, 0.24))
        settle(ob)


def yard_bush(c):
    """A round bush in a snow cap with coloured lights, 0.9 m."""
    for k, (x, y, r) in enumerate(((0, 0, 0.42), (0.34, 0.08, 0.3), (-0.32, 0.05, 0.32), (0.05, -0.28, 0.27))):
        sphere(f"Leaf.{k}", x, y, r * 0.8, r, ("pine", "pine_dark")[k % 2], c, segments=9, rings=6)
        sphere(f"Snow.{k}", x, y, r * 1.35, r * 0.8, "snow", c, segments=9, rings=5, scale=(1, 1, 0.45))
        for j in range(6):
            a = j * TAU / 6 + k
            sphere(f"Bulb.{k}.{j}", x + math.cos(a) * r, y + math.sin(a) * r, r * 0.75 + 0.05 * (-1) ** j, 0.042, BULBS[(j + k) % 4], c, segments=5, rings=4)
    sphere("Foot", 0, 0, 0, 0.72, "snow", c, segments=10, rings=5, scale=(1, 0.85, 0.2))


def yard_bell_arch(c):
    """Two great gold bells under an arch of pine, 3 m high."""
    for s in (-1, 1):
        cyl(f"Post.{s}", s * 1.25, 0, 1.05, 0.09, 2.1, "Z", "white", c, verts=9)
        sphere(f"Foot.{s}", s * 1.25, 0, 0, 0.42, "snow", c, segments=10, rings=5, scale=(1, 1, 0.45))
        for k in range(7):
            sphere(f"Wind.{s}.{k}", s * 1.25 + 0.1 * math.cos(k * 1.3), 0.1 * math.sin(k * 1.3), 0.3 + k * 0.28, 0.11, "pine", c, segments=6, rings=4)
        cone(f"Bell.{s}", s * 0.3, 0, 1.95, 0.32, 0.13, 0.52, "gold", c, verts=16, rot=(0, s * 0.22, 0))
        torus(f"Bell lip.{s}", s * 0.24, 0, 1.7, 0.31, 0.035, "gold", c, rot=(0, s * 0.22, 0), segments=(16, 5))
        sphere(f"Clapper.{s}", s * 0.22, 0, 1.62, 0.08, "berry", c, segments=7, rings=5)
        box(f"Bow.{s}", s * 0.2, -0.16, 2.3, 0.36, 0.1, 0.22, "berry", c, rot=(0, s * 0.3, 0))
    for k in range(17):
        a = math.pi * k / 16
        x, z = math.cos(a) * 1.25, 2.1 + math.sin(a) * 0.8
        sphere(f"Arch.{k}", x, 0, z, 0.17, "pine" if k % 2 else "pine_dark", c, segments=7, rings=5)
        sphere(f"Arch bulb.{k}", x, -0.16, z, 0.055, BULBS[k % 4], c, segments=6, rings=4)
    sphere("Bow knot", 0, -0.2, 2.4, 0.09, "gold", c, segments=7, rings=5)


def yard_old_sled(c):
    """An old sled stuck upright in a drift, laden with presents and a fir branch."""
    for s in (-1, 1):
        box(f"Runner.{s}", s * 0.24, 0.05, 0, 0.05, 0.06, 1.35, "berry", c, rot=(0.2, 0, 0))
        torus(f"Curl.{s}", s * 0.24, -0.02, 1.4, 0.13, 0.025, "berry", c, rot=(0, math.pi / 2, 0), segments=(12, 5))
    for k in range(6):
        box(f"Slat.{k}", 0, 0.0 - (0.35 + k * 0.17 - 0.67) * -0.2, 0.32 + k * 0.17, 0.62, 0.04, 0.1, "plank_c", c, rot=(0.2, 0, 0))
    sphere("Drift", 0, 0, 0, 0.85, "snow", c, segments=12, rings=5, scale=(1.25, 0.9, 0.36))
    for k, (x, y, z, s, w, b) in enumerate(((-0.45, -0.38, 0.12, 0.36, "gift_a", "white"), (0.2, -0.45, 0.14, 0.3, "berry", "gold"), (0.58, -0.2, 0.1, 0.26, "pine", "berry"))):
        box(f"Gift.{k}", x, y, z, s, s, s * 0.8, w, c, rot=(0.1, 0, 0.3 * k))
        box(f"Band.{k}", x, y, z - 0.002, s * 1.012, s * 0.2, s * 0.81, b, c, rot=(0.1, 0, 0.3 * k))
    for k in range(6):
        cone(f"Fir.{k}", -0.05 + 0.05 * k, -0.12, 1.0 - k * 0.07, 0.13, 0, 0.3, "pine", c, verts=6, rot=(0.5, 0.35 * (k - 3), 0))
    sphere("Fir bow", 0.05, -0.2, 0.92, 0.07, "berry", c, segments=7, rings=5)


# ================================================================ Mumbleflake

def yeti(c):
    """Mumbleflake: 2.6 m of soft white fluff, pear-shaped, with a big blue face, sleepy-kind eyes, stubby horns, a scarf somebody lost,
    and a wonky bear he won't put down. His fur is rounded clumps laid like shingles: nothing on him is pointed. Faces -Y."""
    rng = random.Random(41)

    def clump(name, x, y, z, a, size, mat, droop=1.35):
        """One soft lock: a flattened egg lying against him, long way down."""
        ob = sphere(name, 0, 0, 0, size, mat, c, segments=8, rings=5, scale=(1.3, 0.42, droop * 0.86))
        ob.rotation_euler = (0.16, 0, a + math.pi / 2)
        ob.location = (x, y, z)
        settle(ob)

    def coat(name, rows, cx=0.0, cy=0.0, gap=None):
        """Rows of clumps round an egg shape, top row last so each lies over the one below. rows: (height, radius x, radius y, how many, size)."""
        for r, (z, rx, ry, n, size) in enumerate(rows):
            for k in range(n):
                a = (k + 0.5 * (r % 2)) * TAU / n
                nx, ny = math.cos(a), math.sin(a)
                if gap and gap(nx, ny, z):
                    continue
                clump(f"{name}.{r}.{k}", cx + nx * rx, cy + ny * ry, z + rng.uniform(-0.03, 0.03), a, size * rng.uniform(0.9, 1.1), "snow" if (r + k) % 3 else "snow_shade")

    # the pear: a wide soft bottom, narrower shoulders
    sphere("Bottom", 0, 0, 0.86, 0.72, "snow", c, segments=18, rings=12, scale=(1.08, 0.94, 0.95))
    sphere("Middle", 0, 0, 1.32, 0.6, "snow", c, segments=16, rings=11, scale=(1.05, 0.9, 0.9))
    front = lambda nx, ny, z: ny < -0.72 and z > 0.75  # his tummy is smooth: it is where toys go
    coat("Fluff", [(0.42, 0.66, 0.58, 13, 0.2), (0.62, 0.77, 0.68, 14, 0.21), (0.84, 0.79, 0.7, 14, 0.21), (1.06, 0.74, 0.65, 13, 0.21), (1.28, 0.66, 0.57, 12, 0.2), (1.5, 0.55, 0.47, 11, 0.19)], gap=front)
    sphere("Tummy", 0, -0.33, 1.0, 0.46, "white", c, segments=14, rings=10, scale=(1.0, 0.78, 1.12))
    for s in (-1, 1):
        # stubby legs with fluffy cuffs and big round feet
        sphere(f"Leg.{s}", s * 0.33, -0.04, 0.3, 0.27, "snow", c, segments=11, rings=8, scale=(1, 1, 1.05))
        coat(f"Leg fluff.{s}", [(0.24, 0.22, 0.24, 8, 0.12)], cx=s * 0.33, cy=-0.05)
        sphere(f"Foot.{s}", s * 0.36, -0.24, 0.1, 0.24, "robot_body", c, segments=12, rings=7, scale=(1.0, 1.4, 0.48))
        for k in range(3):
            sphere(f"Toe.{s}.{k}", s * 0.36 + (k - 1) * 0.14, -0.55 + 0.03 * abs(k - 1), 0.085, 0.08, "robot_body", c, segments=8, rings=6)
        # arms wrapped round the bear
        limb(f"Upper arm.{s}", (s * 0.5, -0.04, 1.62), (s * 0.78, -0.28, 1.2), 0.2, 0.2, "snow", c, verts=11)
        sphere(f"Shoulder.{s}", s * 0.5, -0.02, 1.62, 0.25, "snow", c, segments=11, rings=8)
        sphere(f"Elbow.{s}", s * 0.79, -0.28, 1.18, 0.21, "snow", c, segments=11, rings=8)
        limb(f"Forearm.{s}", (s * 0.79, -0.28, 1.18), (s * 0.3, -0.74, 1.06), 0.2, 0.15, "snow", c, verts=11)
        sphere(f"Cuff.{s}", s * 0.33, -0.71, 1.07, 0.185, "snow_shade", c, segments=10, rings=7)
        for k in range(6):
            t = k / 5
            clump(f"Arm fluff.{s}.{k}", s * (0.6 + 0.3 * t), -0.02 - 0.22 * t, 1.6 - 0.44 * t, 0 if s > 0 else math.pi, 0.15, "snow_shade" if k % 2 else "snow", 1.25)
        for k in range(4):
            t = k / 3
            clump(f"Cuff fluff.{s}.{k}", s * (0.8 - 0.36 * t), -0.4 - 0.3 * t, 1.04 - 0.06 * t, -0.9 if s > 0 else -2.2, 0.12, "snow" if k % 2 else "snow_shade", 1.2)
        sphere(f"Paw.{s}", s * 0.2, -0.82, 1.04, 0.155, "robot_body", c, segments=11, rings=8, scale=(1.1, 0.8, 0.95))
        for k in range(3):
            sphere(f"Finger.{s}.{k}", s * 0.09, -0.9, 0.98 + k * 0.075, 0.05, "robot_body", c, segments=7, rings=5)
    # a big round head with cheeks of fluff
    sphere("Head", 0, -0.08, 2.0, 0.5, "snow", c, segments=17, rings=12, scale=(1.08, 0.95, 0.95))
    for s in (-1, 1):
        for k, (x, y, z, r) in enumerate(((0.47, -0.2, 1.82, 0.19), (0.52, -0.1, 2.0, 0.17), (0.47, -0.06, 2.2, 0.16), (0.32, -0.32, 1.67, 0.17), (0.36, 0.12, 1.74, 0.18))):
            sphere(f"Cheek fluff.{s}.{k}", s * x, y, z, r, "snow" if k % 2 else "snow_shade", c, segments=9, rings=7)
        cone(f"Horn.{s}", s * 0.35, -0.04, 2.45, 0.085, 0.045, 0.2, "antler", c, verts=9, rot=(0, s * 0.45, 0))
        sphere(f"Horn tip.{s}", s * 0.393, -0.04, 2.54, 0.047, "antler", c, segments=8, rings=6)
    for k, (x, y, z, r) in enumerate(((0, -0.24, 2.46, 0.17), (0.13, -0.2, 2.5, 0.14), (-0.14, -0.18, 2.48, 0.15), (0.04, -0.06, 2.55, 0.16), (0.06, -0.36, 2.4, 0.1), (-0.05, 0.12, 2.48, 0.16))):
        sphere(f"Quiff.{k}", x, y, z, r, "snow" if k % 2 else "snow_shade", c, segments=9, rings=7, scale=(1, 1.1, 0.85))
    # the face
    sphere("Face", 0, -0.37, 1.97, 0.35, "robot_body", c, segments=16, rings=11, scale=(1.12, 0.58, 0.95))
    sphere("Muzzle", 0, -0.55, 1.86, 0.16, "robot_body", c, segments=12, rings=8, scale=(1.35, 0.6, 0.85))
    sphere("Nose", 0, -0.66, 1.95, 0.07, "robot_dark", c, segments=10, rings=7, scale=(1.35, 0.8, 0.9))
    for s in (-1, 1):
        sphere(f"Eye.{s}", s * 0.15, -0.525, 2.08, 0.09, "white", c, segments=11, rings=8, scale=(1, 0.7, 1.1))
        sphere(f"Pupil.{s}", s * 0.138, -0.587, 2.075, 0.05, "ink", c, segments=9, rings=7, scale=(1, 0.5, 1.1))
        sphere(f"Glint.{s}", s * 0.12, -0.613, 2.1, 0.016, "white", c, segments=6, rings=4)
        sphere(f"Lid.{s}", s * 0.152, -0.52, 2.125, 0.094, "robot_body", c, segments=11, rings=6, scale=(1.05, 0.72, 0.6))
        sphere(f"Brow.{s}", s * 0.16, -0.54, 2.23, 0.06, "snow", c, segments=9, rings=6, scale=(1.7, 0.7, 0.6))
        sphere(f"Blush.{s}", s * 0.26, -0.505, 1.93, 0.07, "cheek", c, segments=9, rings=6, scale=(1, 0.5, 0.75))
    for k in range(7):  # a shy, crooked smile
        t = (k - 3) / 3
        sphere(f"Smile.{k}", t * 0.13, -0.643 + 0.03 * t * t, 1.815 + 0.045 * t * t + 0.008 * t, 0.018, "ink", c, segments=6, rings=4)
    box("Tooth", 0.055, -0.655, 1.822, 0.045, 0.02, 0.04, "white", c)
    # the scarf, two sizes too small
    torus("Scarf", 0, -0.1, 1.62, 0.45, 0.09, "berry", c, segments=(20, 8))
    for k in range(7):
        a = -math.pi / 2 + (k - 3) * 0.62
        torus(f"Scarf band.{k}", math.cos(a) * 0.45, -0.1 + math.sin(a) * 0.45, 1.62, 0.092, 0.012, "gold", c, rot=(math.pi / 2, 0, a), segments=(10, 4))
    box("Scarf tail", 0.4, -0.55, 1.2, 0.18, 0.07, 0.4, "berry", c, rot=(0.05, 0.12, 0.3))
    # the wonky bear: one ear, odd eyes, a leg where an arm should be
    sphere("Bear body", 0, -0.92, 1.1, 0.15, "bear_fur", c, segments=10, rings=7)
    sphere("Bear head", 0.03, -0.96, 1.32, 0.13, "bear_fur", c, segments=11, rings=8)
    sphere("Bear ear", 0.14, -0.93, 1.42, 0.05, "bear_fur", c, segments=8, rings=6)
    sphere("Bear muzzle", 0.03, -1.07, 1.29, 0.055, "bear_light", c, segments=9, rings=6)
    sphere("Bear nose", 0.03, -1.12, 1.31, 0.018, "ink", c, segments=6, rings=4)
    sphere("Bear eye a", -0.025, -1.07, 1.37, 0.027, "gold", c, segments=7, rings=5)
    sphere("Bear eye b", 0.085, -1.07, 1.36, 0.016, "ink", c, segments=6, rings=4)
    limb("Bear arm", (0.12, -0.94, 1.17), (0.25, -1.0, 1.26), 0.045, 0.05, "bear_fur", c, verts=8)
    limb("Bear leg", (-0.11, -0.94, 1.18), (-0.27, -1.02, 1.13), 0.055, 0.075, "bear_light", c, verts=8)
    box("Bear patch", 0.03, -1.065, 1.05, 0.08, 0.02, 0.08, "patch", c, rot=(0, 0.2, 0))


def yeti_cave(c):
    """The cave: a dark mouth in a heap of ice and rock, icicles over it, found lights strung round, and a hand-painted sign: a heart.
    8 m wide, 4.4 high; the mouth is at y -1.6 and 2.6 wide. Front -Y."""
    rng = random.Random(19)
    for k in range(44):
        a = math.pi * rng.random()
        r = rng.uniform(1.75, 3.7)
        x, z = math.cos(a) * r, math.sin(a) * r * 0.95
        if abs(x) < 1.35 and z < 2.5:
            continue
        s = rng.uniform(0.7, 1.35)
        sphere(f"Rock.{k}", x, rng.uniform(-0.9, 1.4), max(0, z - 0.3), s, rng.choice(("stone_b", "stone_a", "ice", "snow_shade")), c, segments=7, rings=5, scale=(1, 0.95, 0.85))
    for k in range(20):
        a = math.pi * (k + 0.5) / 20
        x, z = math.cos(a) * 3.2, math.sin(a) * 3.35
        sphere(f"Snow.{k}", x, 0.1, z + 0.35, 0.85, "snow", c, segments=9, rings=6, scale=(1.2, 1.4, 0.6))
    cyl("Mouth", 0, -0.55, 1.15, 1.4, 0.4, "Y", "soot", c, verts=20)
    box("Mouth low", 0, -0.55, 0, 2.6, 0.4, 1.15, "soot", c)
    for k in range(13):
        a = math.pi * k / 12
        x, z = math.cos(a) * 1.48, 1.15 + math.sin(a) * 1.42
        sphere(f"Rim.{k}", x, -0.85, z, 0.32, ("ice", "stone_c")[k % 2], c, segments=7, rings=5)
        sphere(f"Rim light.{k}", x * 0.93, -1.14, z - 0.05, 0.07, BULBS[k % 4], c, segments=6, rings=4)
        if 2 < k < 10:
            cone(f"Icicle.{k}", x * 0.92, -0.95, z - 0.45, 0.09, 0, 0.45 + 0.25 * (k % 3), "ice", c, verts=6, rot=(math.pi, 0, 0))
    sphere("Hearth glow", 0.3, -0.62, 0.5, 0.35, "ember", c, segments=9, rings=6, scale=(1, 0.3, 1))
    # the sign
    cyl("Sign post", -2.0, -1.7, 0.6, 0.05, 1.2, "Z", "log", c, verts=7)
    box("Sign", -2.0, -1.77, 0.95, 0.95, 0.06, 0.5, "plank_a", c, rot=(0, 0.12, 0))
    for s in (-1, 1):
        sphere(f"Heart.{s}", -2.0 + s * 0.075, -1.82, 1.27, 0.1, "berry", c, segments=9, rings=6, scale=(1, 0.3, 1))
    cone("Heart point", -2.0, -1.82, 1.13, 0.165, 0, 0.24, "berry", c, verts=4, rot=(math.pi, 0, 0))
    # a workbench of his own: a flat rock with a needle, thread and a pot of glue
    sphere("Bench rock", 2.15, -1.9, 0.22, 0.62, "stone_c", c, segments=9, rings=6, scale=(1.2, 0.8, 0.55))
    cyl("Glue", 2.45, -1.9, 0.62, 0.08, 0.16, "Z", "gold", c, verts=9)
    cyl("Thread", 2.0, -1.8, 0.62, 0.06, 0.13, "Z", "berry", c, verts=9)
    limb("Needle", (2.15, -2.05, 0.6), (2.3, -2.0, 0.95), 0.012, 0.004, "steel", c, verts=4)


MODELS = {
    "yard_canes": (yard_canes, True, False), "yard_bench": (yard_bench, True, False), "yard_signpost": (yard_signpost, True, False),
    "yard_baubles": (yard_baubles, True, False), "yard_light_deer": (yard_light_deer, True, False), "yard_firepit": (yard_firepit, True, False),
    "yard_bush": (yard_bush, True, False), "yard_bell_arch": (yard_bell_arch, False, False), "yard_old_sled": (yard_old_sled, True, False),
    "yeti": (yeti, True, False), "yeti_cave": (yeti_cave, True, False),
}
