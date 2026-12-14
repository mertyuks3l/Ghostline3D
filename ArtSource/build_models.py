# Ghostline: Kill Switch - low poly model kit.
# Run: blender -b --factory-startup -P ArtSource/build_models.py -- --export
# Every model is authored facing -Y, Z up, in metres, and exported to
# Assets/Ghostline/Models as FBX. Material names are the contract with Unity:
# the importer remaps them to the URP materials of the same name.
import bpy, bmesh, math, os, sys
from mathutils import Vector, Matrix, Euler

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "Assets", "Ghostline", "Models")
os.makedirs(OUT, exist_ok=True)

MATS = {
    # name: (hex, emission strength, alpha)
    "Dark": ("12141d", 0, 1), "Panel": ("2b3040", 0, 1), "Metal": ("4f5a70", 0, 1),
    "Light": ("a8b3c7", 0, 1), "Wall": ("343a4d", 0, 1), "Floor": ("1d212e", 0, 1),
    "Cloth": ("1b1f2e", 0, 1), "Jacket": ("3a2a5c", 0, 1), "Skin": ("c58d6a", 0, 1),
    "Suit": ("e6e0d4", 0, 1), "Gold": ("c9973f", 0, 1), "Hair": ("191318", 0, 1),
    "Armor": ("3c4254", 0, 1), "Wood": ("5a3a2e", 0, 1), "Plant": ("2d7d5a", 0, 1),
    "Fabric": ("6b2542", 0, 1), "Hazard": ("d9a521", 0, 1), "Concrete": ("3b3d49", 0, 1),
    "Glass": ("5fb9d6", 0, 0.2),
    # the cast
    "Chrome": ("b9c4d6", 0, 1), "Leather": ("20222c", 0, 1), "JacketY": ("e8b21c", 0, 1), "Suitskin": ("10131c", 0, 1), "Crimson": ("8e1526", 0, 1),
    "Olive": ("4a4f3a", 0, 1), "Shell": ("cfd4dc", 0, 1), "SkinDark": ("7a4a32", 0, 1), "SkinPale": ("cfa58c", 0, 1),
    "HairPink": ("e0257f", 0, 1), "HairTip": ("22b8d6", 0, 1), "HairWhite": ("8b91a0", 0, 1),
    "NCyan": ("22e6ff", 4, 1), "NMagenta": ("ff2a9d", 4, 1), "NAmber": ("ffb02e", 4, 1),
    "NRed": ("ff2b3d", 5, 1), "NWhite": ("d9ecff", 4, 1), "NGreen": ("43ff9a", 4, 1),
    "NScreen": ("2a8cff", 2, 1),
}

def lin(c):
    return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4

def mat(name):
    m = bpy.data.materials.get(name)
    if m:
        return m
    hx, em, a = MATS[name]
    rgb = [lin(int(hx[i:i + 2], 16) / 255) for i in (0, 2, 4)]
    m = bpy.data.materials.new(name)
    m.diffuse_color = (*rgb, a)
    m.use_nodes = True
    b = next((n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED"), None)
    if b:
        b.inputs["Base Color"].default_value = (*rgb, 1)
        b.inputs["Roughness"].default_value = 0.5
        b.inputs["Alpha"].default_value = a
        if em:
            b.inputs["Emission Color"].default_value = (*rgb, 1)
            b.inputs["Emission Strength"].default_value = em
    return m

class Node:
    """One rigid mesh with its own pivot. Coordinates are given in model space."""
    def __init__(self, name, pivot=(0, 0, 0), parent=None):
        self.name, self.pivot, self.parent = name, Vector(pivot), parent
        self.bm, self.slots = bmesh.new(), []

    def _slot(self, m):
        if m not in self.slots:
            self.slots.append(m)
        return self.slots.index(m)

    def _finish(self, verts, m, at, rot):
        R = Euler([math.radians(a) for a in rot]).to_matrix().to_4x4()
        bmesh.ops.transform(self.bm, matrix=Matrix.Translation(Vector(at) - self.pivot) @ R, verts=verts)
        idx = self._slot(m)
        for f in {f for v in verts for f in v.link_faces}:
            f.material_index = idx
            f.smooth = False
        return self

    def box(self, at, size, m, top=(1, 1), shift=(0, 0), bevel=0, rot=(0, 0, 0)):
        """Box centred on `at`. top scales the upper face, shift slides it."""
        sx, sy, sz = [s / 2 for s in size]
        bm = self.bm
        lo = [bm.verts.new((x * sx, y * sy, -sz)) for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
        hi = [bm.verts.new((x * sx * top[0] + shift[0], y * sy * top[1] + shift[1], sz)) for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
        bm.faces.new(lo[::-1]); bm.faces.new(hi)
        for i in range(4):
            j = (i + 1) % 4
            bm.faces.new((lo[i], lo[j], hi[j], hi[i]))
        verts = lo + hi
        if bevel:
            edges = list({e for v in verts for e in v.link_edges})
            r = bmesh.ops.bevel(bm, geom=edges, offset=bevel, segments=1, affect="EDGES", profile=0.5)
            verts = list({v for f in r["faces"] for v in f.verts})
        return self._finish(verts, m, at, rot)

    def cyl(self, at, r1, r2, h, m, seg=8, rot=(0, 0, 0)):
        r = bmesh.ops.create_cone(self.bm, cap_ends=True, segments=seg, radius1=r1, radius2=max(r2, 0.0001), depth=h)
        return self._finish(r["verts"], m, at, rot)

    def ball(self, at, r, m, scale=(1, 1, 1), sub=1, rot=(0, 0, 0)):
        res = bmesh.ops.create_icosphere(self.bm, subdivisions=sub, radius=r)
        bmesh.ops.scale(self.bm, vec=scale, verts=res["verts"])
        return self._finish(res["verts"], m, at, rot)

    def build(self, objs):
        me = bpy.data.meshes.new(self.name)
        bmesh.ops.recalc_face_normals(self.bm, faces=self.bm.faces)
        self.bm.to_mesh(me); self.bm.free()
        for s in self.slots:
            me.materials.append(mat(s))
        o = bpy.data.objects.new(self.name, me)
        par = objs.get(self.parent) if self.parent else None
        o.location = self.pivot - (self.parent_pivot if par else Vector())
        if par:
            o.parent = par
        objs[self.name] = o
        return o

MODELS = {}

def model(name, *nodes):
    old = bpy.data.collections.get(name)
    if old:
        for o in list(old.objects):
            bpy.data.objects.remove(o, do_unlink=True)
        bpy.data.collections.remove(old)
    col = bpy.data.collections.new(name)
    bpy.context.scene.collection.children.link(col)
    piv, objs = {n.name: n.pivot for n in nodes}, {}
    for n in nodes:
        n.parent_pivot = piv.get(n.parent, Vector())
        col.objects.link(n.build(objs))
    MODELS[name] = [objs[n.name] for n in nodes]

# ------------------------------------------------------------------ characters
exec(compile(open(os.path.join(ROOT, "ArtSource", "characters.py"), encoding="utf8").read(), "characters.py", "exec"), globals())

# ----------------------------------------------------------- building modules
H = 4.0
w = Node("Wall")
w.box((0, 0, H / 2), (2, 0.16, H), "Wall")
w.box((0, 0, 0.14), (2, 0.22, 0.28), "Dark").box((0, 0, 0.3), (2, 0.2, 0.025), "NCyan")
w.box((0, 0, 3.0), (2, 0.2, 0.08), "Dark").box((0, 0, 3.86), (2, 0.24, 0.28), "Dark")
for s in (-1, 1):
    w.box((-0.5, s * 0.085, 1.65), (0.92, 0.03, 2.5), "Panel", bevel=0.012).box((0.5, s * 0.085, 1.65), (0.92, 0.03, 2.5), "Panel", bevel=0.012)
    w.box((0.5, s * 0.1, 2.72), (0.5, 0.015, 0.05), "Metal")
model("Wall", w)

w = Node("WallWindow")
w.box((0, 0, 0.2), (2, 0.2, 0.4), "Dark").box((0, 0, 0.42), (2, 0.24, 0.05), "Metal")
w.box((0, 0, 3.7), (2, 0.2, 0.6), "Dark").box((0, 0, 3.38), (2, 0.22, 0.03), "NCyan")
for x in (-0.97, 0.97):
    w.box((x, 0, 1.9), (0.06, 0.16, 3.0), "Metal")
w.box((0, 0, 2.5), (1.9, 0.06, 0.05), "Metal")
g = Node("Glass", (0, 0, 0)); g.box((0, 0, 1.9), (1.9, 0.02, 2.95), "Glass")
model("WallWindow", w, g)

w = Node("WallVent")
for s in (-1, 1):
    w.box((s * 0.8, 0, H / 2), (0.4, 0.16, H), "Wall").box((s * 0.57, 0, 0.6), (0.06, 0.3, 1.2), "Hazard")
w.box((0, 0, 2.6), (1.2, 0.16, 2.8), "Wall").box((0, 0, 1.2), (1.2, 0.3, 0.07), "Hazard")
w.box((0, 0, 3.86), (2, 0.24, 0.28), "Dark").box((0, 0, 3.0), (2, 0.2, 0.08), "Dark")
for s in (-1, 1):
    w.box((0, s * 0.085, 2.1), (1.6, 0.03, 1.5), "Panel", bevel=0.012).box((0, s * 0.11, 1.36), (0.7, 0.02, 0.05), "NAmber")
    w.box((s * 0.8, 0, 0.14), (0.4, 0.22, 0.28), "Dark")
model("WallVent", w)

w = Node("DoorFrame")
for s in (-1, 1):
    w.box((s * 0.88, 0, 1.3), (0.24, 0.34, 2.6), "Dark", bevel=0.02)
    w.box((s * 0.775, -0.172, 1.3), (0.02, 0.012, 2.3), "NWhite").box((s * 0.775, 0.172, 1.3), (0.02, 0.012, 2.3), "NWhite")
w.box((0, 0, 2.65), (2, 0.34, 0.3), "Dark", bevel=0.02).box((0, 0, 3.4), (2, 0.16, 1.2), "Wall").box((0, 0, 3.86), (2, 0.24, 0.28), "Dark")
for s in (-1, 1):
    w.box((0, s * 0.175, 2.65), (0.7, 0.012, 0.14), "Panel")
dl = Node("DoorL", (0.38, 0, 0)); dr = Node("DoorR", (-0.38, 0, 0))
for n, s in ((dl, 1), (dr, -1)):
    n.box((s * 0.38, 0, 1.25), (0.76, 0.09, 2.5), "Metal")
    for y in (-0.05, 0.05):
        n.box((s * 0.4, y, 1.75), (0.5, 0.02, 1.1), "Panel", bevel=0.008).box((s * 0.4, y, 0.6), (0.5, 0.02, 0.8), "Panel", bevel=0.008)
        n.box((s * 0.035, y, 1.25), (0.03, 0.02, 2.3), "Dark")
st = Node("Status")
for s in (-1, 1):
    st.box((0, s * 0.185, 2.65), (0.56, 0.012, 0.05), "NWhite")
model("Door", w, dl, dr, st)

p = Node("Post"); p.box((0, 0, H / 2), (0.28, 0.28, H), "Dark"); model("Post", p)
f = Node("FloorTile"); f.box((0, 0, -0.06), (2, 2, 0.1), "Dark").box((0, 0, -0.02), (1.96, 1.96, 0.04), "Floor", top=(0.985, 0.985)); model("FloorTile", f)
f = Node("GroundTile"); f.box((0, 0, -0.05), (2, 2, 0.1), "Concrete"); model("GroundTile", f)
c = Node("CeilTile"); c.box((0, 0, 0.05), (2, 2, 0.1), "Dark"); c.box((0, 0, -0.03), (0.08, 2, 0.08), "Panel").box((0, 0.6, -0.06), (2, 0.1, 0.1), "Metal"); model("CeilTile", c)
l = Node("CeilLamp"); l.box((0, 0, -0.07), (1.5, 0.34, 0.12), "Dark", top=(1.08, 1.2)).box((0, 0, -0.135), (1.34, 0.2, 0.02), "NWhite"); model("CeilLamp", l)
p = Node("Pillar"); p.cyl((0, 0, 2), 0.36, 0.36, 4, "Panel", 8).cyl((0, 0, 0.2), 0.5, 0.42, 0.4, "Dark", 8).cyl((0, 0, 3.8), 0.42, 0.5, 0.4, "Dark", 8)
for z in (1.1, 1.2, 2.9): p.cyl((0, 0, z), 0.375, 0.375, 0.03, "NMagenta", 8)
model("Pillar", p)
r = Node("Railing"); r.box((0, 0, 1.05), (2, 0.09, 0.07), "Metal").box((0, 0, 0.05), (2, 0.14, 0.1), "Dark").box((0, 0, 1.0), (2, 0.03, 0.02), "NCyan")
for x in (-0.97, 0, 0.97): r.box((x, 0, 0.55), (0.06, 0.06, 1.0), "Dark")
g = Node("Glass"); g.box((0, 0, 0.55), (1.9, 0.02, 0.8), "Glass"); model("Railing", r, g)

# -------------------------------------------------------------- hackable props
m = Node("Mount"); m.box((0, 0.1, 0.0), (0.2, 0.06, 0.26), "Dark", bevel=0.015).box((0, -0.03, 0.03), (0.06, 0.24, 0.06), "Metal")
c = Node("Head", (0, -0.15, 0.0), "Mount")
c.ball((0, -0.15, 0), 0.07, "Dark").box((0, -0.27, -0.01), (0.19, 0.42, 0.17), "Light", top=(0.85, 1), bevel=0.02).box((0, -0.25, 0.09), (0.22, 0.5, 0.02), "Dark")
c.cyl((0, -0.49, -0.015), 0.07, 0.07, 0.06, "Dark", 8, rot=(90, 0, 0)).cyl((0, -0.52, -0.015), 0.045, 0.035, 0.03, "NRed", 8, rot=(90, 0, 0))
model("SecurityCamera", m, c)

t = Node("Terminal")
t.box((0, 0, 0.08), (0.8, 0.6, 0.16), "Dark", bevel=0.03).box((0, 0.05, 0.55), (0.4, 0.3, 0.8), "Panel", top=(1.3, 0.8), bevel=0.03)
t.box((0, -0.02, 1.02), (0.86, 0.5, 0.07), "Dark", rot=(18, 0, 0), bevel=0.01).box((0, -0.04, 1.065), (0.7, 0.3, 0.012), "NGreen", rot=(18, 0, 0))
t.box((0, 0.22, 1.5), (0.95, 0.06, 0.62), "Dark", rot=(-8, 0, 0), bevel=0.015).box((0, 0.18, 1.5), (0.86, 0.02, 0.52), "NGreen", rot=(-8, 0, 0))
t.box((0.2, -0.12, 0.6), (0.02, 0.02, 0.6), "NGreen").box((-0.2, -0.12, 0.6), (0.02, 0.02, 0.6), "NGreen")
model("Terminal", t)

v = Node("Vending")
v.box((0, 0, 1.0), (1.0, 0.75, 2.0), "Fabric", bevel=0.04).box((-0.12, -0.375, 1.2), (0.62, 0.03, 1.3), "Dark").box((0, -0.38, 1.88), (0.9, 0.03, 0.16), "NMagenta")
for r_ in range(4):
    v.box((-0.12, -0.385, 0.68 + r_ * 0.32), (0.58, 0.02, 0.02), "NWhite")
    for c_ in range(4): v.cyl((-0.33 + c_ * 0.14, -0.4, 0.78 + r_ * 0.32), 0.04, 0.04, 0.14, ("NCyan", "Hazard", "NMagenta", "Light")[(r_ + c_) % 4], 6)
v.box((0.35, -0.385, 1.3), (0.2, 0.02, 0.3), "NScreen").box((-0.1, -0.38, 0.28), (0.6, 0.02, 0.2), "Dark")
model("Vending", v)

f = Node("FuseBox"); f.box((0, 0, 1.4), (0.7, 0.2, 1.0), "Metal", bevel=0.02).box((0, -0.1, 1.4), (0.58, 0.03, 0.86), "Panel").box((0, -0.12, 1.62), (0.3, 0.01, 0.2), "Hazard")
for i in range(4): f.box((-0.18 + i * 0.12, -0.12, 1.25), (0.06, 0.02, 0.14), "NAmber")
for x in (-0.2, 0, 0.2): f.cyl((x, 0, 2.95), 0.03, 0.03, 2.1, "Dark", 6)
model("FuseBox", f)

s = Node("Speaker"); s.box((0, 0, 0.6), (0.5, 0.45, 1.2), "Dark", bevel=0.03).cyl((0, -0.23, 0.4), 0.18, 0.14, 0.04, "Metal", 10, rot=(90, 0, 0)).cyl((0, -0.23, 0.85), 0.11, 0.08, 0.04, "Metal", 10, rot=(90, 0, 0)).box((0, -0.23, 1.1), (0.3, 0.01, 0.03), "NMagenta"); model("Speaker", s)
e = Node("LaserEmitter"); e.box((0, 0, 1.1), (0.16, 0.22, 2.2), "Dark", bevel=0.02)
for z in (0.35, 0.8, 1.25, 1.7): e.box((0, 0, z), (0.2, 0.1, 0.08), "NRed")
model("LaserEmitter", e)
lb = Node("LaserBeam"); lb.cyl((0, 0, 0), 0.012, 0.012, 1, "NRed", 5, rot=(0, 90, 0)); model("LaserBeam", lb)

# --------------------------------------------------------------------- props
d = Node("Desk"); d.box((0, 0, 0.74), (1.6, 0.8, 0.06), "Light", bevel=0.01)
for x in (-0.72, 0.72): d.box((x, 0, 0.36), (0.06, 0.72, 0.7), "Dark")
d.box((0, 0.36, 0.45), (1.4, 0.03, 0.5), "Panel").box((0.45, 0, 0.5), (0.4, 0.6, 0.42), "Panel")
d.box((-0.2, 0.15, 0.8), (0.24, 0.16, 0.03), "Dark").box((-0.2, 0.17, 0.95), (0.03, 0.03, 0.3), "Dark").box((-0.2, 0.15, 1.15), (0.66, 0.04, 0.38), "Dark", bevel=0.008).box((-0.2, 0.127, 1.15), (0.6, 0.01, 0.32), "NScreen")
d.box((-0.2, -0.15, 0.785), (0.46, 0.15, 0.02), "Dark").cyl((0.45, -0.1, 0.83), 0.04, 0.045, 0.11, "Fabric", 6)
model("Desk", d)
c = Node("Chair"); c.box((0, 0, 0.48), (0.5, 0.48, 0.08), "Cloth", bevel=0.02).box((0, 0.24, 0.85), (0.46, 0.07, 0.62), "Cloth", top=(0.85, 1), shift=(0, 0.05), bevel=0.02).cyl((0, 0, 0.26), 0.035, 0.035, 0.36, "Metal", 6)
for i in range(5):
    a = i / 5 * 360; c.box((math.cos(math.radians(a)) * 0.14, math.sin(math.radians(a)) * 0.14, 0.06), (0.3, 0.05, 0.05), "Dark", rot=(0, 0, a))
model("Chair", c)
r = Node("ServerRack"); r.box((0, 0, 1.1), (0.8, 0.9, 2.2), "Dark", bevel=0.02)
for i in range(8):
    r.box((0, -0.455, 0.3 + i * 0.235), (0.7, 0.02, 0.19), "Panel")
    for k in range(4): r.box((-0.27 + k * 0.075, -0.47, 0.3 + i * 0.235), (0.04, 0.01, 0.03), ("NCyan", "NGreen", "NCyan", "NMagenta")[(i * 3 + k) % 4])
    r.box((0.17, -0.47, 0.3 + i * 0.235), (0.28, 0.01, 0.015), "NCyan" if i % 3 else "NAmber")
model("ServerRack", r)
s = Node("Sofa"); s.box((0, 0, 0.25), (2.0, 0.85, 0.3), "Dark", bevel=0.03).box((0, -0.04, 0.46), (1.7, 0.7, 0.16), "Fabric", bevel=0.04).box((0, 0.36, 0.65), (2.0, 0.18, 0.6), "Fabric", bevel=0.05)
for x in (-0.94, 0.94): s.box((x, 0, 0.5), (0.18, 0.85, 0.36), "Fabric", bevel=0.04)
s.box((0, -0.43, 0.14), (1.9, 0.01, 0.02), "NMagenta"); model("Sofa", s)
p = Node("Planter"); p.box((0, 0, 0.4), (1.8, 0.6, 0.8), "Panel", bevel=0.03).box((0, 0, 0.81), (1.66, 0.46, 0.02), "Dark").box((0, -0.305, 0.12), (1.7, 0.01, 0.03), "NGreen").box((0, 0.305, 0.12), (1.7, 0.01, 0.03), "NGreen")
for i in range(7):
    x = -0.72 + i * 0.24
    p.cyl((x, 0.06 * (-1) ** i, 1.0), 0.15, 0.0, 0.42 + 0.1 * (i % 3), "Plant", 5, rot=(8 * (-1) ** i, 6 * ((i % 3) - 1), i * 40))
model("Planter", p)
p = Node("Plant"); p.cyl((0, 0, 0.25), 0.22, 0.3, 0.5, "Panel", 6).cyl((0, 0, 0.75), 0.03, 0.02, 0.6, "Wood", 5)
for i in range(7):
    a = i / 7 * math.tau; p.box((math.cos(a) * 0.26, math.sin(a) * 0.26, 1.12 + 0.12 * (i % 2)), (0.6, 0.16, 0.015), "Plant", top=(0.8, 0.5), rot=(0, -38 - 14 * (i % 2), math.degrees(a)))
model("Plant", p)
c = Node("Crate"); c.box((0, 0, 0.55), (1.1, 1.1, 1.1), "Metal", bevel=0.04)
for a in (0, 90, 180, 270):
    v_ = Vector((0, -0.555, 0)); v_.rotate(Euler((0, 0, math.radians(a)))); c.box((v_.x, v_.y, 0.55), (0.82, 0.03, 0.82), "Panel", rot=(0, 0, a))
    v_ = Vector((0, -0.575, 0)); v_.rotate(Euler((0, 0, math.radians(a)))); c.box((v_.x, v_.y, 0.55), (0.5, 0.01, 0.07), "Hazard", rot=(0, 0, a))
model("Crate", c)
r = Node("Reception"); r.box((0, 0, 0.55), (4.6, 0.7, 1.1), "Panel", bevel=0.05).box((0, 0, 1.12), (4.8, 0.86, 0.06), "Light", bevel=0.01).box((0, -0.36, 0.3), (4.4, 0.01, 0.05), "NCyan").box((0, -0.36, 0.8), (1.5, 0.02, 0.3), "Dark").box((0, -0.375, 0.8), (1.2, 0.01, 0.06), "NCyan")
for x in (-1.4, 1.4): r.box((x, 0.1, 1.38), (0.62, 0.04, 0.4), "Dark").box((x, 0.125, 1.38), (0.56, 0.01, 0.34), "NScreen")
model("Reception", r)
t = Node("LabTable"); t.box((0, 0, 0.88), (2.0, 0.9, 0.08), "Light", bevel=0.015).box((0, 0, 0.44), (1.8, 0.7, 0.84), "Panel", bevel=0.02).box((0, -0.355, 0.7), (1.6, 0.01, 0.03), "NCyan")
t.box((-0.6, 0.1, 1.08), (0.4, 0.4, 0.32), "Dark", bevel=0.02).box((-0.6, -0.105, 1.1), (0.3, 0.01, 0.2), "NGreen")
for i in range(3): t.cyl((0.1 + i * 0.16, 0.1, 1.03), 0.05, 0.03, 0.22, ("NGreen", "NMagenta", "NCyan")[i], 6)
t.box((0.72, 0, 1.0), (0.22, 0.34, 0.16), "Metal", bevel=0.02); model("LabTable", t)
t = Node("Tank"); t.cyl((0, 0, 0.2), 0.6, 0.52, 0.4, "Dark", 10).cyl((0, 0, 2.7), 0.52, 0.6, 0.4, "Dark", 10).cyl((0, 0, 0.42), 0.5, 0.5, 0.04, "NGreen", 10).cyl((0, 0, 2.48), 0.5, 0.5, 0.04, "NGreen", 10)
t.box((0, 0.02, 1.62), (0.24, 0.17, 0.5), "Metal", top=(1.3, 1), bevel=0.03).box((0, 0, 2.02), (0.18, 0.2, 0.22), "Light", bevel=0.04).box((0, -0.1, 2.04), (0.13, 0.02, 0.025), "NRed")
for x in (-0.08, 0.08): t.box((x, 0.02, 1.08), (0.1, 0.11, 0.6), "Metal", bevel=0.02)
for x in (-0.2, 0.2): t.box((x, 0.02, 1.55), (0.08, 0.09, 0.55), "Metal", bevel=0.02)
g = Node("Glass"); g.cyl((0, 0, 1.45), 0.48, 0.48, 2.06, "Glass", 10); model("Tank", t, g)
h = Node("HoloTable"); h.cyl((0, 0, 0.4), 0.7, 0.95, 0.8, "Panel", 8).cyl((0, 0, 0.83), 1.05, 1.05, 0.08, "Dark", 8).cyl((0, 0, 0.88), 0.9, 0.9, 0.02, "NCyan", 8)
for i, (x, y, z) in enumerate(((0, 0, 0.8), (0.3, 0.2, 0.5), (-0.3, 0.1, 0.6), (0.1, -0.35, 0.35), (-0.25, -0.3, 0.45), (0.45, -0.15, 0.3))): h.box((x, y, 0.9 + z / 2), (0.2, 0.2, z), "Glass")
model("HoloTable", h)
b_ = Node("Bar"); b_.box((0, 0, 0.55), (4.0, 0.7, 1.1), "Wood", bevel=0.03).box((0, -0.05, 1.12), (4.2, 0.9, 0.06), "Dark", bevel=0.01).box((0, -0.36, 0.2), (3.9, 0.01, 0.04), "NAmber").box((0, -0.36, 0.98), (3.9, 0.01, 0.03), "NAmber")
b_.box((0, 1.35, 1.2), (4.0, 0.3, 2.4), "Dark", bevel=0.02)
for z in (1.0, 1.5, 2.0):
    b_.box((0, 1.19, z), (3.8, 0.05, 0.03), "NAmber")
    for i in range(12): b_.cyl((-1.75 + i * 0.32, 1.14, z + 0.15), 0.045, 0.03, 0.26, ("Glass", "Gold", "Plant", "Fabric", "NCyan")[(i * 2 + int(z * 2)) % 5], 6)
for x in (-1.4, -0.5, 0.5, 1.4): b_.cyl((x, -0.85, 0.74), 0.2, 0.2, 0.08, "Fabric", 8).cyl((x, -0.85, 0.36), 0.03, 0.03, 0.7, "Metal", 6).cyl((x, -0.85, 0.02), 0.18, 0.18, 0.04, "Metal", 8)
model("Bar", b_)
d = Node("ExecDesk"); d.box((0, 0, 0.78), (2.6, 1.1, 0.08), "Dark", bevel=0.015).box((0, -0.1, 0.4), (1.9, 0.3, 0.72), "Wood", top=(1.2, 1), bevel=0.03).box((0, -0.26, 0.4), (0.8, 0.01, 0.05), "NAmber").box((0, 0, 0.825), (2.4, 0.9, 0.01), "Panel")
d.box((0, -0.1, 1.15), (1.2, 0.015, 0.5), "Glass").box((0, -0.1, 0.88), (1.2, 0.03, 0.03), "NAmber").ball((0.95, 0.1, 0.95), 0.12, "Gold"); model("ExecDesk", d)
c = Node("NeuroChair")   # the CEO's immersion chair: first accident kill
c.cyl((0, 0.05, 0.08), 0.75, 0.6, 0.16, "Dark", 8).cyl((0, 0.05, 0.17), 0.58, 0.58, 0.02, "NMagenta", 8).box((0, 0.05, 0.32), (0.3, 0.4, 0.3), "Metal")
c.box((0, -0.05, 0.5), (0.72, 0.75, 0.14), "Fabric", bevel=0.04).box((0, 0.45, 0.95), (0.68, 0.16, 0.95), "Fabric", rot=(-18, 0, 0), bevel=0.05).box((0, -0.55, 0.36), (0.6, 0.45, 0.12), "Fabric", rot=(35, 0, 0), bevel=0.03)
for s_ in (-1, 1): c.box((s_ * 0.43, 0, 0.68), (0.13, 0.7, 0.1), "Dark", bevel=0.02).box((s_ * 0.43, -0.1, 0.735), (0.06, 0.4, 0.01), "NMagenta")
c.box((0, 0.85, 1.3), (0.2, 0.16, 1.7), "Metal", bevel=0.03).box((0, 0.55, 2.1), (0.22, 0.75, 0.14), "Metal", bevel=0.03)
for k in range(8):
    a = k / 8 * math.tau; c.box((math.cos(a) * 0.24, 0.25 + math.sin(a) * 0.24, 1.95), (0.05, 0.2, 0.12), "NMagenta" if k % 2 else "Dark", rot=(0, 0, math.degrees(a)))
model("NeuroChair", c)
s = Node("Statue")       # founder monument, hung from a magnetic winch: second accident kill
s.box((0, 0, 0.12), (1.5, 1.5, 0.24), "Dark", bevel=0.04).cyl((0, 0, 0.9), 0.26, 0.5, 1.3, "Gold", 6).ball((0, 0, 1.95), 0.62, "Gold")
for a in (0, 60, 120): s.cyl((0, 0, 1.95), 0.92, 0.92, 0.05, "Metal", 12, rot=(70, 0, a))
for k in range(6):
    a = k / 6 * math.tau; s.cyl((math.cos(a) * 0.5, math.sin(a) * 0.5, 2.55), 0.1, 0.0, 0.7, "Gold", 4, rot=(math.degrees(-math.sin(a) * 0.5), math.degrees(math.cos(a) * 0.5), 0))
model("Statue", s)
w = Node("Winch"); w.box((0, 0, 0), (1.2, 1.2, 0.3), "Dark", bevel=0.04).cyl((0, 0, -0.2), 0.45, 0.5, 0.15, "Metal", 8).cyl((0, 0, -0.29), 0.4, 0.4, 0.03, "NAmber", 8); model("Winch", w)
e = Node("Elevator")     # faces -Y, sits against a wall
e.box((0, 0.2, 1.7), (2.8, 0.5, 3.4), "Panel", bevel=0.04).box((0, -0.06, 1.35), (1.9, 0.06, 2.7), "Dark")
for s_ in (-1, 1): e.box((s_ * 0.42, -0.1, 1.28), (0.8, 0.05, 2.5), "Light", bevel=0.01).box((s_ * 0.42, -0.13, 1.28), (0.06, 0.01, 2.2), "Metal").box((s_ * 1.02, -0.08, 1.4), (0.05, 0.05, 2.8), "NAmber")
e.box((0, -0.08, 2.95), (1.4, 0.06, 0.3), "Dark").box((0, -0.115, 2.95), (0.9, 0.01, 0.12), "NAmber").box((1.22, -0.08, 1.2), (0.16, 0.05, 0.36), "Dark").box((1.22, -0.11, 1.24), (0.07, 0.01, 0.07), "NGreen")
model("Elevator", e)
v = Node("VTOL")         # extraction craft
v.box((0, 0, 1.1), (1.9, 4.4, 1.2), "Panel", top=(0.75, 0.8), bevel=0.15).box((0, -2.5, 1.0), (1.5, 1.2, 0.8), "Dark", top=(0.6, 0.4), shift=(0, 0.3), bevel=0.08).box((0, -2.0, 1.55), (1.1, 1.0, 0.5), "NCyan", top=(0.7, 0.4), shift=(0, 0.25))
v.box((0, 2.6, 1.5), (0.5, 1.6, 0.5), "Dark", bevel=0.05).box((0, 3.2, 2.1), (0.12, 0.8, 1.1), "Panel", shift=(0, 0.3))
for s_ in (-1, 1):
    v.box((s_ * 1.5, 0.2, 1.4), (1.6, 0.8, 0.16), "Metal").box((s_ * 0.6, 0, 0.25), (0.14, 3.0, 0.12), "Dark").box((s_ * 0.965, 0.3, 1.1), (0.02, 1.6, 0.06), "NMagenta")
    for y in (-1, 1): v.box((s_ * 0.6, y, 0.45), (0.08, 0.1, 0.4), "Metal")
    v.cyl((s_ * 2.6, 0.2, 1.4), 0.75, 0.75, 0.4, "Dark", 12).cyl((s_ * 2.6, 0.2, 1.17), 0.55, 0.6, 0.06, "NCyan", 12).cyl((s_ * 2.6, 0.2, 1.62), 0.2, 0.1, 0.1, "Metal", 8)
model("VTOL", v)
p = Node("LandingPad"); p.cyl((0, 0, 0.05), 4.4, 4.3, 0.1, "Dark", 16).cyl((0, 0, 0.105), 4.0, 4.0, 0.01, "Hazard", 16).cyl((0, 0, 0.112), 3.8, 3.8, 0.01, "Dark", 16)
for k in range(8):
    a = k / 8 * math.tau; p.cyl((math.cos(a) * 4.1, math.sin(a) * 4.1, 0.14), 0.08, 0.05, 0.1, "NGreen", 6)
model("LandingPad", p)
d = Node("Dumpster"); d.box((0, 0, 0.6), (1.9, 1.0, 1.0), "Plant", top=(1.06, 1.1), bevel=0.03).box((0, 0.05, 1.15), (2.0, 1.1, 0.08), "Dark", rot=(4, 0, 0)).box((0, -0.54, 0.75), (1.5, 0.04, 0.08), "Metal")
for x in (-0.75, 0.75): d.cyl((x, -0.3, 0.07), 0.07, 0.07, 0.08, "Dark", 6, rot=(0, 90, 0))
model("Dumpster", d)
c = Node("Car"); c.box((0, 0, 0.55), (1.9, 4.2, 0.5), "Jacket", top=(0.94, 0.96), bevel=0.08).box((0, 0.2, 1.0), (1.7, 2.3, 0.5), "Dark", top=(0.72, 0.62), bevel=0.05).box((0, -2.08, 0.6), (1.6, 0.05, 0.06), "NWhite").box((0, 2.08, 0.62), (1.6, 0.05, 0.06), "NRed")
for x in (-0.86, 0.86):
    for y in (-1.3, 1.3): c.cyl((x, y, 0.34), 0.34, 0.34, 0.24, "Dark", 10, rot=(0, 90, 0)).cyl((x * 1.12, y, 0.34), 0.2, 0.2, 0.05, "NCyan", 8, rot=(0, 90, 0))
model("Car", c)
l = Node("StreetLamp"); l.cyl((0, 0, 2.4), 0.07, 0.05, 4.8, "Dark", 6).box((0, -0.6, 4.75), (0.14, 1.4, 0.08), "Dark").box((0, -1.0, 4.7), (0.18, 0.6, 0.04), "NAmber").cyl((0, 0, 0.15), 0.16, 0.1, 0.3, "Dark", 6); model("StreetLamp", l)

# ----------------------------------------------------------------------- city
import random
def tower(name, w, d, h, neon, seed, steps):
    rnd = random.Random(seed); n = Node(name); z = 0; W, D = w, d
    for s in range(steps):
        hh = h / steps; n.box((0, 0, z + hh / 2), (W, D, hh), "Dark")
        for fl in range(int(hh / 3.2)):
            zz = z + 2 + fl * 3.2
            for side in range(4):
                L = W if side % 2 == 0 else D; off = (D if side % 2 == 0 else W) / 2 + 0.03; x = -L / 2 + 0.8
                while x < L / 2 - 1.2:
                    ln = rnd.choice((0.9, 1.6, 2.6, 4.2)); ln = min(ln, L / 2 - 0.6 - x)
                    if rnd.random() < 0.42:
                        c = x + ln / 2; m_ = rnd.choice(("NScreen", "NWhite", "NAmber", neon, "Panel", "Panel", "Panel", "Panel"))
                        pos = ((c, -off), (off, c), (c, off), (-off, c))[side]
                        n.box((pos[0], pos[1], zz), (ln if side % 2 == 0 else 0.04, 0.04 if side % 2 == 0 else ln, 0.7), m_)
                    x += ln + 0.5
        z += hh; n.box((0, 0, z), (W + 0.5, D + 0.5, 0.4), "Panel"); W *= 0.78; D *= 0.78
    n.cyl((0, 0, z + h * 0.06), 0.25, 0.05, h * 0.12, "Metal", 5).ball((0, 0, z + h * 0.12), 0.4, "NRed")
    n.box((-w / 2 - 0.2, 0, h * 0.22), (0.3, 2.4, h * 0.2), neon)
    model(name, n)
tower("CityA", 14, 14, 70, "NMagenta", 3, 2)
tower("CityB", 18, 12, 110, "NCyan", 7, 3)
tower("CityC", 11, 11, 150, "NAmber", 11, 4)
tower("CityD", 22, 16, 48, "NMagenta", 19, 1)


# ------------------------------------------------------- tower skin and signs
def facade(name, w, d, h, seed):
    rnd = random.Random(seed); n = Node(name); n.box((0, 0, h / 2), (w, d, h), "Dark")
    for fl in range(int(h / 4) - 1):
        z = 3 + fl * 4
        n.box((0, 0, z - 1.5), (w + 0.5, d + 0.5, 0.3), "Panel")
        for side in range(4):
            L, off = (w, d / 2 + 0.05) if side % 2 == 0 else (d, w / 2 + 0.05)
            for k in range(int(L / 4)):
                c = -L / 2 + 2 + k * 4; r = rnd.random()
                m_ = "NScreen" if r < 0.1 else "NWhite" if r < 0.16 else "NAmber" if r < 0.2 else "Glass" if r < 0.5 else "Panel"
                pos = ((c, -off), (off, c), (c, off), (-off, c))[side]
                n.box((pos[0], pos[1], z), (3.2 if side % 2 == 0 else 0.08, 0.08 if side % 2 == 0 else 3.2, 1.9), m_)
    for x in (-w / 2, w / 2):
        for y in (-d / 2, d / 2): n.box((x, y, h / 2), (0.7, 0.7, h), "Metal").box((x * 1.012, y * 1.02, h / 2), (0.16, 0.16, h), "NCyan")
    model(name, n)
facade("FacadeA", 52, 24, 55, 5)
facade("FacadeB", 52, 32, 55, 9)

# A walk-over platform: one deck with a ramp at each end. TowerBuilder gives it matching box colliders,
# so these numbers are a contract: deck 2.4 long and 0.6 high, each ramp 2.4 long, 3.4 wide.
n = Node("Platform")
n.box((0, 0, 0.29), (3.4, 2.4, 0.58), "Panel").box((0, 0, 0.59), (3.2, 2.4, 0.02), "Floor")
for s in (-1, 1):
    a = math.degrees(math.atan2(0.6, 2.4)) * s
    n.box((0, s * 2.4, 0.6 / 2 - 0.05), (3.4, math.hypot(2.4, 0.6), 0.1), "Metal", rot=(-a, 0, 0))
    for k in range(5):
        f = (k + 0.5) / 5
        n.box((0, s * (1.2 + 2.4 * f), 0.6 * (1 - f) + 0.004), (3.0, 0.07, 0.02), "Hazard" if k in (0, 4) else "Dark", rot=(-a, 0, 0))
    for x in (-1.72, 1.72):
        n.box((x, s * 2.4, 0.3), (0.06, math.hypot(2.4, 0.6), 0.06), "NAmber", rot=(-a, 0, 0))
        n.box((s * 1.72, 0, 0.6), (0.06, 2.4, 0.06), "NAmber")
model("Platform", n)

# Something to throw: small enough to hold, bright enough to spot on the floor.
n = Node("Can")
n.cyl((0, 0, 0), 0.04, 0.04, 0.12, "Crimson", 8).cyl((0, 0, 0.066), 0.04, 0.03, 0.014, "Chrome", 8).cyl((0, 0, -0.066), 0.03, 0.04, 0.014, "Chrome", 8)
n.cyl((0, 0, 0.012), 0.0415, 0.0415, 0.03, "NCyan", 8)
model("Can", n)

def sign(key, text, size, m_, backing=True):
    cu = bpy.data.curves.new("txt", "FONT"); cu.body = text; cu.size = size; cu.extrude = size * 0.05
    cu.align_x = "CENTER"; cu.align_y = "CENTER"; cu.resolution_u = 2
    o = bpy.data.objects.new("txt", cu); bpy.context.scene.collection.objects.link(o)
    bpy.context.view_layer.update()
    me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    wd, ht = o.dimensions.x, o.dimensions.y
    bpy.data.objects.remove(o); bpy.data.curves.remove(cu)
    n = Node("Sign")
    n._slot(m_)
    me.transform(Matrix.Rotation(math.radians(90), 4, "X")); n.bm.from_mesh(me); bpy.data.meshes.remove(me)
    for f in n.bm.faces: f.material_index = 0; f.smooth = False
    if backing: n.box((0, size * 0.14, 0), (wd + size * 0.8, size * 0.1, ht + size * 0.6), "Dark")
    model("Sign_" + key, n)
for key, text, size, m_ in (
    ("Mordane", "MORDANE", 5.5, "NCyan"), ("Noodles", "NOODLES", 1.3, "NMagenta"), ("Hotel", "HOTEL ZERO", 1.1, "NAmber"), ("Neuro", "NEURO BAR", 1.2, "NGreen"),
    ("Security", "SECURITY", 0.26, "NRed"), ("StaffLift", "STAFF LIFT", 0.26, "NAmber"), ("Dock", "LOADING DOCK", 0.26, "NAmber"), ("Maint", "MAINTENANCE", 0.24, "NAmber"),
    ("Offices", "OFFICES", 0.26, "NWhite"), ("Cafe", "CAFETERIA", 0.26, "NMagenta"), ("Robotics", "ROBOTICS", 0.26, "NRed"), ("Core", "SERVER CORE", 0.26, "NCyan"),
    ("Monitor", "MONITORING", 0.26, "NMagenta"), ("Genetics", "GENETICS", 0.26, "NGreen"), ("ExecLift", "EXECUTIVE LIFT", 0.24, "NAmber"), ("Office", "S. MORDANE", 0.26, "NAmber"),
    ("Panic", "PANIC ROOM", 0.26, "NRed"), ("Immersion", "IMMERSION SUITE", 0.22, "NMagenta"), ("Bar", "BAR", 0.4, "NAmber"), ("Lobby", "MORDANE CORPORATION", 0.55, "NCyan")):
    sign(key, text, size, m_, key != "Mordane")

# -------------------------------------------------------------- Halo Arena
exec(compile(open(os.path.join(ROOT, "ArtSource", "arena.py"), encoding="utf8").read(), "arena.py", "exec"), globals())

# --------------------------------------------------------------------- export
# "-- --export Can Platform" writes only those two.
only = sys.argv[sys.argv.index("--export") + 1:] if "--export" in sys.argv else []

def export():
    bpy.ops.object.select_all(action="DESELECT")
    bpy.context.view_layer.update()
    sizes = {}
    # Object names are unique per .blend, so park them under a prefix and give
    # each model its clean node names only while it is being written.
    nodes = {name: [o.name.split(".")[0].split("__")[-1] for o in objs] for name, objs in MODELS.items()}
    for name, objs in MODELS.items():
        for o, n in zip(objs, nodes[name]): o.name = name + "__" + n
    for name, objs in MODELS.items():
        if only and name not in only: continue
        # The exporter's axis baking breaks nested children, so parts go out flat, each at its
        # own pivot. TowerBuilder.Reparent puts the joint hierarchy back together in Unity.
        tree = [(o, o.parent, o.location.copy(), o.matrix_world.translation.copy()) for o in objs]
        for o, _, _, w in tree: o.parent = None; o.location = w
        for o, n in zip(objs, nodes[name]): o.name = n
        for o in objs: o.select_set(True)
        bpy.context.view_layer.objects.active = objs[0]
        bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, name + ".fbx"), use_selection=True, apply_scale_options="FBX_SCALE_ALL",
                                 axis_forward="-Z", axis_up="Y", bake_space_transform=True, object_types={"MESH"}, use_mesh_modifiers=False,
                                 mesh_smooth_type="FACE", add_leaf_bones=False, bake_anim=False, path_mode="AUTO")
        sizes[name] = sum(len(o.data.polygons) for o in objs)
        for o, par, loc, _ in tree: o.parent = par; o.location = loc
        for o, n in zip(objs, nodes[name]): o.select_set(False); o.name = name + "__" + n
    return sizes

if "--export" in sys.argv: print("exported", len(export()), "models to", OUT)
