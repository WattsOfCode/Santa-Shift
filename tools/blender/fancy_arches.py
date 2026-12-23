"""
The carved arches inside the buildings, one model for each room, standing at the room's origin: arch_hall (Santa's house),
arch_barn (the Reindeer Quarters), arch_tavern and arch_workshop. Built by make_northpole_models.py.

Nothing here reaches the floor where people walk: arches spring from posts that are there already, or hang from the beams. The
shape used most is an ogee, the curve of a fairy-tale window: out, up, and in to a point.
"""
import math
import random

import bmesh
import bpy

from helpers import box, cyl, disc, finish, sphere, torus
from make_models import limb

TAU = math.pi * 2
BULBS = ("bulb_yellow", "lamp_red", "bulb_blue", "lamp_green")
GLASS = ("glass_red", "glass_gold", "glass_green", "glass_blue")


# ================================================================ building blocks

def mesh(c, name, verts, faces, mat):
    """A mesh from raw points, with its faces turned outwards."""
    me = bpy.data.meshes.new(name)
    me.from_pydata(verts, [], faces)
    bm = bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(me)
    bm.free()
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    return finish(ob, name, mat, c)


def along_x(x, y, z):
    """An arch that spans along X: (across, up, out) from its middle to the room. Out is towards -Y."""
    return lambda u, v, w=0.0: (x + u, y - w, z + v)


def along_y(x, y, z, face=1):
    """An arch that spans along Y; out is towards face * X."""
    return lambda u, v, w=0.0: (x + face * w, y + u, z + v)


def bezier(p, n):
    out = []
    for k in range(n + 1):
        t = k / n
        a = (1 - t) ** 3, 3 * t * (1 - t) ** 2, 3 * t * t * (1 - t), t ** 3
        out.append(tuple(sum(w * q[i] for w, q in zip(a, p)) for i in range(2)))
    return out


def ogee(half, rise, n=9):
    """From the left foot over the point to the right foot."""
    right = bezier(((half, 0), (half, rise * 0.72), (half * 0.30, rise * 0.55), (0, rise)), n)
    return [(-u, v) for u, v in right] + right[::-1][1:]


def pointed(half, rise, n=9, belly=0.92):
    right = bezier(((half, 0), (half * belly, rise * 0.5), (half * 0.42, rise * 0.78), (0, rise)), n)
    return [(-u, v) for u, v in right] + right[::-1][1:]


def band(c, name, pts, at, thick, depth, mat, shift=0.0, w=0.0):
    """A bar of wood bent along a line of (across, up) points: thick in the arch's plane, depth through it."""
    verts, faces = [], []
    n = len(pts)
    for k, (u, v) in enumerate(pts):
        a, b = pts[max(k - 1, 0)], pts[min(k + 1, n - 1)]
        du, dv = b[0] - a[0], b[1] - a[1]
        ln = math.hypot(du, dv) or 1
        nu, nv = -dv / ln, du / ln
        for side in (-0.5, 0.5):
            for d in (-0.5, 0.5):
                verts.append(at(u + nu * (shift + side * thick), v + nv * (shift + side * thick), w + d * depth))
    for k in range(n - 1):
        i, j = k * 4, k * 4 + 4
        faces += [(i, i + 1, j + 1, j), (i + 2, j + 2, j + 3, i + 3), (i, j, j + 2, i + 2), (i + 1, i + 3, j + 3, j + 1)]
    e = (n - 1) * 4
    faces += [(0, 2, 3, 1), (e, e + 1, e + 3, e + 2)]
    return mesh(c, name, verts, faces, mat)


def star(c, name, at, u, v, r, mat="star_glow", w=0.0, depth=0.07, points=5):
    """A fat faceted star, the same from both sides."""
    rim = []
    for k in range(points * 2):
        a = math.pi / 2 + k * math.pi / points
        q = r if k % 2 == 0 else r * 0.45
        rim.append(at(u + math.cos(a) * q, v + math.sin(a) * q, w))
    n = len(rim)
    verts = rim + [at(u, v, w + depth), at(u, v, w - depth)]
    faces = [(k, (k + 1) % n, n) for k in range(n)] + [((k + 1) % n, k, n + 1) for k in range(n)]
    return mesh(c, name, verts, faces, mat)


def carved(c, name, at, pts, thick=0.15, depth=0.16, wood="beam", trim="gold", lights=9, faces=(1, -1), scallops=0, key=0.2):
    """A whole carved arch: the timber, a gold bead along its inside, fairy lights on its face(s), scallops, and a star on the point."""
    band(c, f"{name} wood", pts, at, thick, depth, wood)
    band(c, f"{name} bead", pts, at, 0.035, depth + 0.05, trim, shift=-thick / 2)
    band(c, f"{name} cap", pts, at, 0.03, depth + 0.07, "berry", shift=thick / 2)
    n = len(pts) - 1

    def point(t):
        k = min(int(t * n), n - 1)
        f = t * n - k
        a, b = pts[k], pts[k + 1]
        ln = math.dist(a, b) or 1
        return a[0] + (b[0] - a[0]) * f, a[1] + (b[1] - a[1]) * f, -(b[1] - a[1]) / ln, (b[0] - a[0]) / ln

    for k in range(lights):
        u, v, _, _ = point((k + 0.5) / lights)
        for f in faces:
            sphere(f"{name} light.{k}.{f}", *at(u, v, f * (depth / 2 + 0.02)), 0.036, BULBS[k % 4], c, segments=6, rings=4)
    for k in range(scallops):  # a gingerbread edge: round drops hanging inside the curve
        u, v, nu, nv = point((k + 0.5) / scallops)
        u, v = u - nu * (thick / 2 + 0.06), v - nv * (thick / 2 + 0.06)
        a, b = at(u, v, -0.03), at(u, v, 0.03)
        limb(f"{name} scallop.{k}", a, b, 0.07, 0.07, "white", c, verts=8)
    if key:
        top = max(pts, key=lambda p: p[1])
        star(c, f"{name} star", at, top[0], top[1] + thick * 0.4 + key * 0.55, key, depth=0.08)


def pendant(c, name, x, y, z_top, z_low, r=0.075):
    """A turned, candy-striped drop hanging from a beam, with a gold ball at the bottom."""
    n = 5
    h = (z_top - z_low) / n
    for k in range(n):
        cyl(f"{name}.{k}", x, y, z_low + h * (k + 0.5), r * (1.0 if k % 2 else 1.12), h, "Z", "berry" if k % 2 else "white", c, verts=9)
    sphere(f"{name} ball", x, y, z_low - 0.05, r * 1.15, "gold", c, segments=9, rings=6)
    sphere(f"{name} drop", x, y, z_low - 0.15, r * 0.5, "star_glow", c, segments=7, rings=5)


def knee(c, name, at, reach, drop, trim=True):
    """A curved brace in the corner of a wall and a beam: from the wall, drop below the beam, out to reach along it."""
    pts = bezier(((0, -drop), (0.02, -drop * 0.35), (reach * 0.35, -0.02), (reach, 0)), 8)
    band(c, f"{name} wood", pts, at, 0.12, 0.15, "beam")
    if trim:
        for w in (-0.07, 0.07):  # a gold line along each edge
            band(c, f"{name} bead.{w}", pts, at, 0.03, 0.03, "gold", shift=-0.055, w=w)
        mid = pts[4]
        limb(f"{name} strut", at(0, 0), at(*mid), 0.045, 0.035, "beam", c, verts=6)
        star(c, f"{name} star", at, mid[0] * 0.62, mid[1] * 0.62, 0.1, "gold", depth=0.1)


# ================================================================ Santa's great room

def arch_hall(c):
    """Pointed ribs down the nave, an arcade of hanging arches along both sides, a rose window, and arches for the hearth and door."""
    bays = [-6.25 + 2.5 * k for k in range(6)]
    for k, y in enumerate(bays):  # the ribs, tied to the rafters with turned struts
        if k in (0, 5):
            y += 0.16 if k == 0 else -0.16
        at = along_x(0, y, 3.3)
        pts = [(-u, v) for u, v in bezier(((2.85, 0), (2.75, 1.6), (1.2, 2.4), (0, 3.2)), 10)]
        pts = pts + [(-u, v) for u, v in pts[::-1][1:]]
        carved(c, f"Rib.{k}", at, pts, 0.17, 0.2, lights=17, faces=(1, -1) if 0 < k < 5 else (1,) if k == 5 else (-1,), key=0.26)
        for s in (-1, 1):
            for j, (u, v) in enumerate(((2.42, 1.35), (1.62, 2.15), (0.85, 2.75))):
                limb(f"Strut.{k}.{s}.{j}", at(s * u, v), at(s * (u + 0.16), v + 0.5), 0.035, 0.035, "gold", c, verts=6)
    for s in (-1, 1):  # the arcades
        for k, (a, b) in enumerate(zip(bays, bays[1:])):
            carved(c, f"Arcade.{s}.{k}", along_y(s * 3.1, (a + b) / 2, 2.42), ogee(1.17, 0.62), 0.1, 0.12, lights=9, scallops=10, key=0)
            star(c, f"Arcade star.{s}.{k}", along_y(s * 3.1, (a + b) / 2, 2.42), 0, 0.66, 0.15, depth=0.13)
        for k, y in enumerate(bays[1:-1]):
            pendant(c, f"Pendant.{s}.{k}", s * 3.1, y, 3.04, 2.4)
    # over the mantel, round the clock; and over the front door
    carved(c, "Overmantel", along_x(0, 5.05, 1.95), ogee(1.75, 1.35, 11), 0.13, 0.14, lights=15, faces=(1,), scallops=16, key=0.22)
    carved(c, "Door arch", along_x(0, -6.32, 3.1), ogee(1.6, 0.85, 11), 0.15, 0.18, lights=13, faces=(-1,), scallops=14, key=0)
    # the rose window over the door: a snowflake in coloured glass
    at = along_x(0, -6.40, 5.55)
    r = 1.42
    for k in range(12):
        a0, a1 = k * TAU / 12, (k + 1) * TAU / 12
        for ring, (r0, r1) in enumerate(((0.36, 0.86), (0.9, 1.34))):
            pts = [(math.cos(a) * q, math.sin(a) * q) for q, a in ((r0, a0), (r1, a0), (r1 * 1.0, (a0 + a1) / 2), (r1, a1), (r0, a1))]
            mesh(c, f"Glass.{ring}.{k}", [at(u, v, -0.02) for u, v in pts] + [at(u, v, -0.05) for u, v in pts],
                 [(0, 1, 2, 3, 4), (9, 8, 7, 6, 5)] + [(i, (i + 1) % 5, (i + 1) % 5 + 5, i + 5) for i in range(5)], GLASS[(k + ring * 2) % 4] if (k + ring) % 3 else "ice", )
        limb(f"Lead.{k}", at(math.cos(a0) * 0.3, math.sin(a0) * 0.3, -0.07), at(math.cos(a0) * r, math.sin(a0) * r, -0.07), 0.022, 0.022, "gold", c, verts=5)
    for q, t in ((0.33, 0.03), (0.88, 0.022), (r, 0.075)):
        torus(f"Ring.{q}", *at(0, 0, -0.07), q, t, "gold" if q < r else "beam", c, rot=(math.pi / 2, 0, 0), segments=(36, 6))
    for k in range(6):  # the snowflake
        a = k * TAU / 6
        for s in (-1, 1):
            b = a + s * 0.7
            p = (math.cos(a) * 0.6, math.sin(a) * 0.6)
            limb(f"Flake.{k}.{s}", at(*p, -0.08), at(p[0] + math.cos(b) * 0.26, p[1] + math.sin(b) * 0.26, -0.08), 0.02, 0.02, "white", c, verts=5)
        limb(f"Flake arm.{k}", at(0, 0, -0.08), at(math.cos(a) * 1.15, math.sin(a) * 1.15, -0.08), 0.028, 0.028, "white", c, verts=5)
    star(c, "Rose star", at, 0, 0, 0.3, w=-0.06, depth=0.09, points=6)


# ================================================================ the Reindeer Quarters

STALLS = [(-6.8 + k * 3.4, 1) for k in range(5)] + [(-6.8, -1), (-3.4, -1), (3.4, -1), (6.8, -1)]
STAG = [(0, 0), (0.5, 0.25), (1.2, 0.3), (1.35, -0.6), (1.2, 0.3), (0.5, 0.25), (0.35, -0.6), (0.5, 0.25), (0, 0), (-0.25, 0.6), (-0.6, 0.55), (-0.25, 0.6), (-0.45, 1.05), (-0.25, 0.6), (0.1, 1.1)]


def arch_barn(c):
    """An ogee arch over every stall, curved trusses, and the painted sky: stars, a stag, a sleigh and a moon under the roof."""
    rng = random.Random(41)
    for n, (x, side) in enumerate(STALLS):
        at = along_x(x, side * 2.24, 2.62)
        pts = ogee(1.62, 0.98, 10)
        carved(c, f"Stall arch.{n}", at, pts, 0.13, 0.15, lights=13, faces=(side,), scallops=16, key=0.2)
        for k in range(7):  # gold spindles between the name board and the arch
            u = -0.93 + k * 0.31
            v = min((p for p in pts), key=lambda p: abs(p[0] - u))[1]
            limb(f"Spindle.{n}.{k}", at(u, -0.06), at(u, v - 0.06), 0.018, 0.018, "gold", c, verts=5)
            sphere(f"Spindle ball.{n}.{k}", *at(u, (v - 0.12) / 2), 0.036, "berry" if k % 2 else "white", c, segments=7, rings=5)
    for k in range(7):  # the trusses: knees at the walls, a pointed arch over the tie beam
        x = -8.35 + k * 16.7 / 6
        for s in (-1, 1):
            knee(c, f"Knee.{k}.{s}", lambda u, v, w=0.0, s=s, x=x: (x + w, s * (4.95 - u), 4.12 + v), 1.7, 1.1, trim=0 < k < 6)
        pts = [(-u, v) for u, v in bezier(((3.6, 0), (3.0, 0.75), (1.2, 1.3), (0, 2.0)), 9)]
        carved(c, f"Truss.{k}", along_y(x, 0, 4.42), pts + [(-u, v) for u, v in pts[::-1][1:]], 0.14, 0.18, lights=13, key=0)
        star(c, f"Truss star.{k}", along_y(x, 0, 4.1), 0, -0.12, 0.2, depth=0.1)
    carved(c, "Door arch", along_x(0, -4.86, 3.12), ogee(1.6, 0.9, 11), 0.15, 0.18, lights=13, faces=(-1,), scallops=14, key=0.22)

    # --- the sky. (x, across) on a slope of the roof: 0 at the ridge, 1 at the eaves.
    def sky(s, x, t, lift=0.12):
        return x, s * 5 * t, 6.8 - 2.4 * t - lift

    for k in range(150):
        s = rng.choice((-1, 1))
        x, t = rng.uniform(-8.3, 8.3), rng.uniform(0.06, 0.9)
        r = rng.choice((0.025, 0.03, 0.035, 0.05))
        sphere(f"Star.{k}", *sky(s, x, t, 0.1), r, ("star_glow", "bulb_yellow", "star_white", "star_white")[k % 4], c, segments=5, rings=3)
    for k in range(9):
        star_at = sky((-1, 1)[k % 2], -7.2 + k * 1.8, 0.35 + 0.3 * rng.random(), 0.16)
        star(c, f"Great star.{k}", lambda u, v, w=0.0, p=star_at: (p[0] + u, p[1] + v, p[2] + w), 0, 0, 0.17, depth=0.04)

    def constellation(name, s, x0, t0, size, pts):
        spots = [sky(s, x0 + u * size, t0 - v * size / 5.55, 0.13) for u, v in pts]
        for k, (a, b) in enumerate(zip(spots, spots[1:])):
            limb(f"{name} line.{k}", a, b, 0.012, 0.012, "star_white", c, verts=4)
        for k, p in enumerate(dict.fromkeys(spots)):
            sphere(f"{name} star.{k}", *p, 0.055, "star_glow", c, segments=6, rings=4)
    for i, (s, x0, t0) in enumerate(((1, -5.6, 0.55), (1, 1.2, 0.5), (-1, -2.4, 0.55), (-1, 4.4, 0.5))):
        constellation(f"Stag.{i}", s, x0, t0, 1.15, STAG)
    constellation("Sleigh", 1, 4.6, 0.55, 1.2, [(-0.9, -0.3), (0.9, -0.3), (0.9, 0.7), (0.5, 0.1), (-0.4, 0.0), (-0.7, 0.45), (-0.9, -0.3)])
    # the gable ends: night-blue boards, a great moon at one end and a star at the other
    for s in (-1, 1):
        x = s * 8.52
        mesh(c, f"Gable.{s}", [(x, -5, 4.4), (x, 5, 4.4), (x, 0, 6.85), (x + s * 0.1, -5, 4.4), (x + s * 0.1, 5, 4.4), (x + s * 0.1, 0, 6.85)],
             [(0, 1, 2), (3, 5, 4), (0, 3, 4, 1), (1, 4, 5, 2), (2, 5, 3, 0)], "night")
        for k in range(16):
            y = rng.uniform(-3.6, 3.6)
            sphere(f"Gable star.{s}.{k}", x - s * 0.02, y, 4.55 + rng.uniform(0, 1) * 2.2 * (1 - abs(y) / 5), 0.04, "star_white", c, segments=5, rings=3)
    cyl("Moon", 8.47, 0.3, 5.45, 0.72, 0.06, "X", "moon", c, verts=28)
    for k, (y, z, r) in enumerate(((0.55, 5.7, 0.13), (0.1, 5.3, 0.17), (0.6, 5.2, 0.08), (0.0, 5.8, 0.07))):
        cyl(f"Crater.{k}", 8.435, y, z, r, 0.02, "X", "snow_shade", c, verts=12)
    for k in range(4):  # the team crossing the moon
        y = 0.75 - k * 0.32
        z = 5.35 + 0.07 * k
        sphere(f"Flyer.{k}", 8.41, y, z, 0.075, "night", c, segments=8, rings=5, scale=(0.3, 1.5, 0.75))
        for d in (-1, 1):
            limb(f"Flyer leg.{k}.{d}", (8.41, y + d * 0.07, z), (8.41, y + d * 0.13 - 0.03, z - 0.13), 0.012, 0.008, "night", c, verts=4)
        limb(f"Flyer neck.{k}", (8.41, y - 0.09, z + 0.02), (8.41, y - 0.15, z + 0.13), 0.022, 0.018, "night", c, verts=5)
        limb(f"Flyer antler.{k}", (8.41, y - 0.14, z + 0.13), (8.41, y - 0.1, z + 0.24), 0.009, 0.004, "night", c, verts=4)
    star(c, "West star", along_y(-8.42, 0, 5.5), 0, 0, 0.72, depth=0.1, points=8)
    star(c, "West star back", along_y(-8.45, 0, 5.5), 0, 0, 0.42, "glass_gold", depth=0.14, points=4)


# ================================================================ the tavern and the workshop

def arch_tavern(c):
    """Arches over the casks, round the hearth's stag and over the door, and curved braces under the beams."""
    for k in range(4):
        x = 0.35 + k * 1.35
        carved(c, f"Cask arch.{k}", along_x(x, 3.1, 1.5), ogee(0.62, 0.62), 0.08, 0.1, wood="log_dark", lights=7, faces=(1,), key=0)
    for k in range(5):
        x = 0.35 - 0.675 + k * 1.35
        cyl(f"Column.{k}", x, 3.1, 1.26, 0.045, 0.5, "Z", "gold" if k % 2 else "berry", c, verts=9)
        for z in (1.02, 1.48):
            box(f"Column block.{k}.{z}", x, 3.1, z, 0.13, 0.13, 0.05, "log_dark", c)
        sphere(f"Column ball.{k}", x, 3.02, 1.62, 0.05, "gold", c, segments=8, rings=5)
    carved(c, "Hearth arch", along_x(-3.4, 3.03, 1.6), ogee(0.98, 1.15, 10), 0.1, 0.12, lights=11, faces=(1,), scallops=12, key=0.16)
    carved(c, "Door arch", along_x(0, -3.84, 2.02), ogee(0.82, 0.62), 0.1, 0.12, lights=9, faces=(-1,), scallops=9, key=0)
    for k in range(6):
        x = -5.4 + k * 2.16
        for s in (-1, 1):
            if s > 0 and k in (0, 1):  # the hearth is in the way
                continue
            knee(c, f"Knee.{k}.{s}", lambda u, v, w=0.0, s=s, x=x: (x + w, s * (3.9 - u), 2.97 + v), 0.85, 0.75, trim=0 < k < 5)


def arch_workshop(c):
    """A great arch across the wrapping alcove, one over the courtyard doors, and curved braces under every beam."""
    at = along_x(4.375, 6.5, 2.72)
    pts = ogee(2.55, 1.02, 12)
    carved(c, "Alcove", at, pts, 0.17, 0.2, lights=21, faces=(1,), scallops=24, key=0)
    star(c, "Alcove star", at, 0, 1.0, 0.24, w=0.1, depth=0.12)
    carved(c, "Doors", along_y(13.88, 1.0, 3.0, -1), ogee(1.62, 0.84, 11), 0.14, 0.18, lights=13, faces=(1,), scallops=14, key=0)
    for k in range(8):
        x = -12.25 + 3.5 * k
        for s in (-1, 1):
            if s > 0 and k in (4, 5):  # posts and the ribbon rack stand here
                continue
            wall = 7.0 if s > 0 else -6.0
            knee(c, f"Knee.{k}.{s}", lambda u, v, w=0.0, s=s, x=x, wall=wall: (x + w, wall - s * u, 3.92 + v), 1.15, 0.95)


def deco_star(c):
    """A star lantern that floats: the game drifts these about in Santa's hall and the barn."""
    at = along_x(0, 0, 0)
    star(c, "Star", at, 0, 0, 0.17, "star_glow", depth=0.08)
    star(c, "Edge", at, 0, 0, 0.2, "gold", depth=0.035)


MODELS = {name: (fn, False, True) for name, fn in list(globals().items()) if name.startswith("arch_") or name == "deco_star"}
