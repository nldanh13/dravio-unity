"""U6.5 / U6.7  Origin island base: an open, Clash-of-Clans style build map (presentation only).

Builds ONE mesh, SM_ISLAND_Origin, with the same kit, atlas zones and material slots as the Origin
environment (build_origin_sanctuary.py), so Unity maps it onto the existing M_ENV_Ground / M_ENV_Props
materials by slot name.

U6.7 layout (owner, 2026-11-28: "the map faces like this and is empty so people can create freely"):
  * a big diamond of open grass (the build grid is turned 45 degrees to the camera, so it reads as a
    diamond like Clash of Clans), lightly chequered per 1 m cell;
  * the three habitats, gate and ruins stay as they are in the diamond's back corner (FLAT_RECT, y = 0);
  * a dense belt of round trees around the diamond (a few big cloud-crowned ones, mushrooms and flowers),
    with the front-left edge left open;
  * U6.7c (owner: "more open, not so many trees around, outside the sea shore comes up"): only a few loose tree
    clumps on the meadow ring (none in front), and the grass meets a sandy beach that slopes gently up out of the
    sea (drawn at runtime by IslandScenery at SEA_Y). The outline is a rounded diamond with an organic wobble.

  python scripts/art/environment/build_island_base.py -- --out art-exports/island \
      [--unity Assets/Dravio/Resources/IslandScenery]      (bpy 5.3 module, or blender --background --python)

GRID_CZ, GRID_HALF, ISLAND_HALF, P and SEA_Y are mirrored in IslandShape (C#); keep both in sync.
"""
import math
import shutil
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
import build_origin_sanctuary as K  # noqa: E402  (imports bpy; its main() is guarded)
import bpy  # noqa: E402
import bmesh  # noqa: E402
from mathutils import Vector, noise  # noqa: E402

OUT = Path(K.arg("--out", "art-exports/island")).resolve()
UNITY = K.arg("--unity")

S2 = math.sqrt(0.5)
GRID_CZ = -10.0      # Unity z of the diamond centre (the habitats sit in its back corner)
GRID_HALF = 19       # build grid: cells -GRID_HALF..GRID_HALF-1 on both diagonal axes (38 x 38 m)
ISLAND_HALF = 26.0   # cliff-top outline half size on the diagonal axes (grid + forest belt)
P = 6.0              # superellipse exponent of the outline (rounded diamond)
SEA_Y = -0.6
CORNER_MIN = -4.5    # U6.7d fixed corner (habitats + hatchery): grid cells with u, v > CORNER_MIN; mirrored in C#
FLAT = (-8.6, -7.0, 8.6, 7.4)  # layout.FLAT_RECT: habitats, gate, ruins stay at y = 0
SEGMENTS = 200


def to_uv(x, z):
    """Unity x/z -> diagonal grid axes (u along +x+z, v along -x+z), origin at the diamond centre."""
    dz = z - GRID_CZ
    return (x + dz) * S2, (-x + dz) * S2


def to_xz(u, v):
    return (u - v) * S2, GRID_CZ + (u + v) * S2


def level(u, v, half):
    return (abs(u / half) ** P + abs(v / half) ** P) ** (1.0 / P)


def edge_uv(t, half):
    c, s = math.cos(t), math.sin(t)
    r = (abs(c) ** P + abs(s) ** P) ** (-1.0 / P)
    wob = 1.0 + 0.045 * math.sin(5 * t + 0.4) + 0.03 * math.sin(9 * t + 1.3) + 0.018 * math.sin(17 * t)
    return half * wob * r * c, half * wob * r * s


def V(k, ux, y, uz):
    return k.bm.verts.new((-ux, -uz, y))  # Blender space, as every kit asset


def forest_h(u, v):
    """Gentle hills under the trees; 0 on the grid."""
    d = max(abs(u), abs(v)) - GRID_HALF
    if d <= 0.5:
        return 0.0
    x, z = to_xz(u, v)
    return min(1.0, (d - 0.5) / 2.5) * (0.25 + 0.25 * noise.noise(Vector((x * 0.15, z * 0.15, 5.3))))


def smooth(e0, e1, x):
    t = min(1.0, max(0.0, (x - e0) / (e1 - e0)))
    return t * t * (3 - 2 * t)


def rect_dist(x, z, m=0.0):
    x0, z0, x1, z1 = FLAT
    dx = max(x0 - m - x, 0.0, x - x1 - m)
    dz = max(z0 - m - z, 0.0, z - z1 - m)
    return math.hypot(dx, dz)


def hill_h(x, z):
    """U6.7d: hills in the fixed corner around the habitats (flat on the habitats and at the grid edge)."""
    u, v = to_uv(x, z)
    corner = smooth(0.0, 3.0, min(u, v) - CORNER_MIN)
    if corner <= 0:
        return 0.0
    edge = smooth(0.0, 2.0, GRID_HALF - max(abs(u), abs(v)))
    rise = smooth(0.0, 4.0, rect_dist(x, z, 1.2))
    n = noise.noise(Vector((x * 0.18, z * 0.18, 3.3)))
    return corner * edge * rise * (1.4 + 0.9 * n)


def build(k):
    rng = k.rng
    # Create the painted-light layer up front: adding a layer later invalidates the vertex refs kept in rings.
    if not k.bm.verts.layers.float.get("vis_ao"):
        k.bm.verts.layers.float.new("vis_ao")

    # --- build grid: one quad per 1 m cell (own vertices so each cell can carry its chequer tone) -------
    k.cells = []
    n0 = len(k.bm.faces)
    for i in range(-GRID_HALF, GRID_HALF):
        for j in range(-GRID_HALF, GRID_HALF):
            vs = []
            for du, dv in ((0, 0), (1, 0), (1, 1), (0, 1)):
                x, z = to_xz(i + du, j + dv)
                vs.append(V(k, x, hill_h(x, z), z))
            f = k.bm.faces.new(vs)
            k.cells.append((f, (i + j) % 2))
    k._finish(k._new_faces(n0), "GROUND", False)

    # --- forest ring: from the grid edge out to the beach (GROUND, hilly) ------------------------------
    ts = [2 * math.pi * i / SEGMENTS for i in range(SEGMENTS)]
    # inner ring = the grid square's boundary sampled at the same angles (a square, P = inf)
    def square_uv(t, half):
        c, s = math.cos(t), math.sin(t)
        r = 1.0 / max(abs(c), abs(s))
        return half * r * c, half * r * s
    steps = [0.0, 0.5, 1.5, 3.0, 4.5, 6.0]
    rings = []
    for f in steps:
        ring = []
        for t in ts:
            su, sv = square_uv(t, GRID_HALF)
            eu, ev = edge_uv(t, ISLAND_HALF)
            a = f / steps[-1]
            u, v = su + (eu - su) * a, sv + (ev - sv) * a
            x, z = to_xz(u, v)
            ring.append(V(k, x, forest_h(u, v) * (1 - a ** 4), z))
        rings.append(ring)
    for a, b in zip(rings, rings[1:]):
        n0 = len(k.bm.faces)
        for i in range(SEGMENTS):
            j = (i + 1) % SEGMENTS
            k.bm.faces.new((a[i], a[j], b[j], b[i]))
        k._finish(k._new_faces(n0), "GROUND", True)

    # --- shore: the grass meets a sandy beach that slopes gently up out of the sea (U6.7c) ---------------
    # (outward offset from the grass outline, height, zone, edge jitter)
    bands = [(0.45, -0.03, "stone_warm", 0.15), (1.7, -0.22, "stone_warm", 0.3), (3.0, -0.48, "stone_warm", 0.3),
             (3.9, SEA_Y - 0.18, "earth", 0.2), (6.5, SEA_Y - 1.3, "earth", 0.0)]
    prev = rings[-1]
    for li, (d, y, zone, jit) in enumerate(bands):
        ring = []
        for t in ts:
            u, v = edge_uv(t, ISLAND_HALF + d)
            x, z = to_xz(u, v)
            n = noise.noise(Vector((x * 0.35, z * 0.35, 1.7 * li)))
            u, v = edge_uv(t, ISLAND_HALF + d + jit * n)
            x, z = to_xz(u, v)
            ring.append(V(k, x, y, z))
        n0 = len(k.bm.faces)
        for i in range(SEGMENTS):
            j = (i + 1) % SEGMENTS
            k.bm.faces.new((prev[i], prev[j], ring[j], ring[i]))
        faces = k._finish(k._new_faces(n0), zone, True)
        # dry sand bright, wet sand darker towards the waterline
        K.set_vis_ao(k, faces, lambda co: 0.62 + 0.38 * min(1.0, max(0.0, (co.z - SEA_Y) / -SEA_Y)) ** 0.6)
        prev = ring

    # --- a few rocks on the beach and in the shallows ------------------------------------------------------
    t = 0.0
    while t < 2 * math.pi:
        u, v = edge_uv(t, ISLAND_HALF + rng.uniform(1.5, 4.5))
        x, z = to_xz(u, v)
        rad = rng.uniform(0.35, 0.8)
        f = k.blob((-x, -z, SEA_Y + 0.1 + rad * 0.2), (rad, rad * 0.85, rad * 0.7), rng.choice(("stone_cool", "stone_warm")),
                   subdiv=1, rough=0.28, flat_bottom=-0.6, rot_z=rng.uniform(0, 6.28))
        K.set_vis_ao(k, f, lambda co, z0=SEA_Y: 0.55 + 0.45 * min(1.0, max(0.0, (co.z - z0) / 0.7)))
        t += rng.uniform(0.25, 0.6)

    # --- fixed corner: rocky crags behind the habitats, boulders on the hills, a stone border in front ----------
    rocks = []
    def rock(x, z, rad, tall, zone=None, rough=0.3):
        y = hill_h(x, z)
        f = k.blob((-x, -z, y + rad[2] * tall * 0.35), (rad[0], rad[1], rad[2] * tall), zone or rng.choice(("stone_cool", "stone_warm")),
                   subdiv=2 if max(rad) > 1.0 else 1, rough=rough, freq=1.7 if rough > 0.35 else 1.1, flat_bottom=-0.55,
                   rot_z=rng.uniform(0, 6.28))
        top = y + rad[2] * tall * 1.35
        K.set_vis_ao(k, f, lambda co, y0=y, t=top: 0.5 + 0.5 * min(1.0, max(0.0, (co.z - y0) / max(0.3, t - y0))))
        rocks.append((x, z, max(rad[0], rad[1])))
    # crags: a ridge of tall rocks along the back of the corner
    for x, z, r in ((-3.5, 11.5, 1.8), (0.5, 13.2, 2.3), (4.2, 11.0, 1.7), (-8.0, 9.6, 1.4), (8.6, 9.2, 1.5), (2.0, 15.6, 1.6)):
        x += rng.uniform(-0.6, 0.6); z += rng.uniform(-0.6, 0.6)
        zone = rng.choice(("stone_cool", "stone_warm"))
        rock(x, z, (r * 0.8, r * 0.7, r * 0.8), rng.uniform(1.5, 1.9), zone, rough=0.45)      # peak
        for _ in range(5):                                                               # shoulders
            a2 = rng.uniform(0, 6.28); d2 = rng.uniform(0.6, 1.2) * r
            rr = r * rng.uniform(0.45, 0.7)
            rock(x + math.cos(a2) * d2, z + math.sin(a2) * d2, (rr, rr * 0.85, rr * 0.8), rng.uniform(0.9, 1.4), zone, rough=0.45)
    # boulders on the side hills
    tries = 0
    while tries < 600 and len(rocks) < 70:
        tries += 1
        u, v = rng.uniform(CORNER_MIN, GRID_HALF), rng.uniform(CORNER_MIN, GRID_HALF)
        x, z = to_xz(u, v)
        if rect_dist(x, z, 1.4) <= 0 or hill_h(x, z) < 0.5:
            continue
        r = rng.uniform(0.4, 1.0)
        if any(math.hypot(x - a, z - b) < r + r2 for a, b, r2 in rocks):
            continue
        rock(x, z, (r, r * 0.85, r * 0.75), rng.uniform(0.8, 1.2))
    # low stone border along the corner's front edges (outside the habitats)
    for edge in (0, 1):
        w = CORNER_MIN + 0.4
        q = CORNER_MIN + 0.4
        while q < GRID_HALF - 0.8:
            u, v = (w, q) if edge == 0 else (q, w)
            x, z = to_xz(u, v)
            if rect_dist(x, z, 0.8) > 0:
                r = rng.uniform(0.28, 0.45)
                rock(x, z, (r, r * 0.9, r * 0.7), 1.0)
            q += rng.uniform(0.9, 1.4)

    # --- trees: a few loose clumps on the meadow ring (U6.7c: open map, not a forest wall); front stays open --
    placed = []
    clumps = []
    for _ in range(400):
        if len(clumps) >= 9:
            break
        u, v = rng.uniform(-ISLAND_HALF, ISLAND_HALF), rng.uniform(-ISLAND_HALF, ISLAND_HALF)
        if max(abs(u), abs(v)) < GRID_HALF + 1.8 or level(u, v, ISLAND_HALF - 2.0) > 1.0:
            continue
        if u + v < -6:  # front half (towards the camera) stays open to the sea
            continue
        cx, cz = to_xz(u, v)
        if any(math.hypot(cx - a, cz - b) < 9 for a, b in clumps):
            continue
        clumps.append((cx, cz))
    candidates = []
    for cx, cz in clumps:
        for _ in range(rng.randint(3, 6) * 6):
            candidates.append((cx + rng.uniform(-3, 3), cz + rng.uniform(-3, 3)))
    hill_spots = []
    for _ in range(200):
        u, v = rng.uniform(CORNER_MIN + 2, GRID_HALF - 1), rng.uniform(CORNER_MIN + 2, GRID_HALF - 1)
        x, z = to_xz(u, v)
        if rect_dist(x, z, 2.0) > 0 and hill_h(x, z) > 0.8:
            hill_spots.append((x, z))
    for x, z in candidates + hill_spots[:40]:
        u, v = to_uv(x, z)
        on_hill = (x, z) in hill_spots
        if not on_hill and (max(abs(u), abs(v)) < GRID_HALF + 0.9 or level(u, v, ISLAND_HALF - 1.4) > 1.0):
            continue
        rad = rng.uniform(0.9, 1.6)
        if any(math.hypot(x - a, z - b) < (rad + r2) * 0.75 for a, b, r2 in placed + rocks):
            continue
        if sum(1 for a, b, _ in placed if math.hypot(x - a, z - b) < 4) >= 6:
            continue
        placed.append((x, z, rad))
        y = max(forest_h(u, v), hill_h(x, z))
        h = rng.uniform(0.8, 1.3) * rad
        shade = rng.uniform(0.78, 1.08)
        k.cone((-x, -z, y - 0.1), rad * 0.18, rad * 0.12, h * 0.8, "bark", seg=6)
        crown = (-x, -z, y + h * 0.8 + rad * 0.5)
        if rad > 1.35 and len(placed) % 3 == 0:
            n0 = len(k.bm.faces)
            K.clumpy_crown(k, crown, (rad, rad * 0.95, rad * 0.85), 5, core_subdiv=2, clump_subdiv=1)
            f = k._new_faces(n0)
            lay = k.bm.verts.layers.float.get("vis_ao")
            for vv in {vv for ff in f for vv in ff.verts}:
                vv[lay] = max(0.05, min(1.0, vv[lay] * shade))
        else:
            f = k.blob(crown, (rad, rad * 0.95, rad * 0.9), "leaf_canopy", subdiv=2 if rad > 1.2 else 1,
                       rough=0.2, freq=1.5, rot_z=rng.uniform(0, 6.28))
            top = crown[2] + rad * 0.9
            K.set_vis_ao(k, f, lambda co, tz=top, b0=crown[2] - rad, s=shade:
                         s * (0.5 + 0.5 * max(0.0, min(1.0, (co.z - b0) / (tz - b0)))))

    # --- mushrooms and flower tufts where the forest meets the grass -------------------------------------
    def free(x, z, r):
        return all(math.hypot(x - a, z - b) > r + r2 * 0.8 for a, b, r2 in placed)
    shrooms = 0
    for _ in range(400):
        if shrooms >= 8:
            break
        u, v = rng.uniform(-ISLAND_HALF, ISLAND_HALF), rng.uniform(-ISLAND_HALF, ISLAND_HALF)
        if max(abs(u), abs(v)) < GRID_HALF + 0.6 or level(u, v, ISLAND_HALF - 0.8) > 1.0:
            continue
        x, z = to_xz(u, v)
        if not free(x, z, 0.6):
            continue
        y = forest_h(u, v)
        hgt, cr = rng.uniform(0.9, 1.5), rng.uniform(0.5, 0.8)
        k.cone((-x, -z, y - 0.05), cr * 0.35, cr * 0.28, hgt, "mushroom_stem", seg=7, caps=False)
        f = k.blob((-x, -z, y + hgt), (cr, cr, cr * 0.6), "mushroom_cap", subdiv=1, rough=0.05, flat_bottom=-0.2)
        K.set_vis_ao(k, f, lambda co, c0=y + hgt: 0.7 + 0.3 * min(1.0, max(0.0, (co.z - c0) / 0.3)))
        placed.append((x, z, cr))
        shrooms += 1
    flowers = ("F_flower_pink", "F_flower_blue", "F_flower_gold", "F_flower_lilac", "F_fern", "F_grass_a")
    for _ in range(140):
        u, v = rng.uniform(-ISLAND_HALF, ISLAND_HALF), rng.uniform(-ISLAND_HALF, ISLAND_HALF)
        if max(abs(u), abs(v)) < GRID_HALF + 0.3 or level(u, v, ISLAND_HALF - 0.5) > 1.0:
            continue
        x, z = to_xz(u, v)
        y = forest_h(u, v)
        zone = rng.choice(flowers)
        for c in range(2):
            k.card((-x, -z, y), rng.uniform(0.7, 1.0), rng.uniform(0.6, 0.9), zone,
                   yaw=rng.uniform(0, 3.14) + c * 1.57)
    k.trees = len(placed)
    bmesh.ops.recalc_face_normals(k.bm, faces=k.bm.faces[:])


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    for s in K.FINAL_SLOTS:  # slot names only: Unity remaps them to the existing M_ENV_* materials
        K.MATERIALS[s] = bpy.data.materials.new(s)
    k = K.Kit("SM_ENV_Ground_Sanctuary", seed=6507)  # ground name: to_object paints the same path mask / shade
    build(k)
    chequer = {f.index: odd for f, odd in k.cells}
    obj = K.to_object(k)
    # Chequer the build grid like the reference: odd cells a touch darker (vertex AO is the RGB).
    me = obj.data
    col = me.color_attributes.active_color
    for p in me.polygons:
        if chequer.get(p.index):
            for li in p.loop_indices:
                c = col.data[li].color
                col.data[li].color = (c[0] * 0.93, c[1] * 0.95, c[2] * 0.93, c[3])
    obj.name = me.name = "SM_ISLAND_Origin"
    st = K.stats(obj)
    path = OUT / "SM_ISLAND_Origin.fbx"
    K.export_fbx(obj, path)
    print(f"[island] SM_ISLAND_Origin {st['triangles']} tris, {k.trees} trees {st['materials']} size {st['size_m']} -> {path}")
    if UNITY:
        dst = Path(UNITY).resolve()
        dst.mkdir(parents=True, exist_ok=True)
        shutil.copy2(path, dst / path.name)
        print("[island] copied into", dst)


if __name__ == "__main__":
    main()
