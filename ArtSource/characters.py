# The cast. exec()'d by build_models.py, which supplies Node, model, bmesh, math, Vector.
# Bodies are lofted from rings; implants, plates, seams and cables are then laid on that surface.
# Everyone faces -Y. Angle 0 is the front, positive angles go round the character's left (+X).

def spow(v, e):
    return math.copysign(abs(v) ** e, v)

class Prof:
    """A lofted surface: rings of (z, cx, cy, rx, ry), low to high."""
    def __init__(self, rings, p=2.3, seg=12):
        self.rings, self.p, self.seg = rings, p, seg

    def vert(self, ring, i):
        z, cx, cy, rx, ry = ring
        a = math.tau * (i + 0.5) / self.seg
        e = 2 / self.p
        return Vector((cx + rx * spow(math.sin(a), e), cy - ry * spow(math.cos(a), e), z))

    def pt(self, deg, z, out=0.0):
        """Point on the faceted surface itself, pushed outwards by `out`."""
        R = self.rings
        z = min(max(z, R[0][0]), R[-1][0])
        k = next((i for i in range(len(R) - 1) if z <= R[i + 1][0]), len(R) - 2)
        t = (z - R[k][0]) / max(1e-6, R[k + 1][0] - R[k][0])
        f = (deg % 360) / 360 * self.seg - 0.5
        i = math.floor(f); u = f - i
        q = lambda r: self.vert(r, i).lerp(self.vert(r, i + 1), u)
        v = q(R[k]).lerp(q(R[k + 1]), t)
        if out:
            c = Vector((R[k][1], R[k][2], 0)).lerp(Vector((R[k + 1][1], R[k + 1][2], 0)), t)
            n = Vector((v.x - c.x, v.y - c.y, 0))
            v += n.normalized() * out
        return v

def _faces(self, verts, faces, m):
    vs = [self.bm.verts.new(Vector(v) - self.pivot) for v in verts]
    idx = self._slot(m) if isinstance(m, str) else None
    for n, f in enumerate(faces):
        try:
            face = self.bm.faces.new([vs[i] for i in f])
        except ValueError:
            continue
        face.material_index = idx if idx is not None else self._slot(m(n))
        face.smooth = False
    return self

def _loft(self, prof, m):
    """m is a material name, or a function (band, degrees) -> name for two-tone clothing."""
    n, R = prof.seg, prof.rings
    verts = [prof.vert(r, i) for r in R for i in range(n)]
    faces, names = [], []
    for k in range(len(R) - 1):
        for i in range(n):
            j = (i + 1) % n
            faces.append((k * n + i, k * n + j, (k + 1) * n + j, (k + 1) * n + i))
            names.append(m if isinstance(m, str) else m(k, (i + 1) / n * 360 % 360))
    faces.append(tuple(range(n))[::-1]); names.append(names[0])
    faces.append(tuple(range((len(R) - 1) * n, len(R) * n))); names.append(names[-1])
    return _faces(self, verts, faces, lambda q: names[q])

def _plate(self, prof, a0, a1, z0, z1, out, m, na=3, nz=2, taper=0.0, lift=0.0):
    """Raised panel that follows the surface. taper narrows the top (+) or bottom (-); lift flares the top out."""
    top, bot = [], []
    mid, half = (a0 + a1) / 2, (a1 - a0) / 2
    for k in range(nz + 1):
        t = k / nz
        w = half * (1 - (taper * t if taper > 0 else -taper * (1 - t)))
        for i in range(na + 1):
            a, z = mid + w * (2 * i / na - 1), z0 + (z1 - z0) * t
            top.append(prof.pt(a, z, out + lift * t)); bot.append(prof.pt(a, z, -0.004))
    n, N = na + 1, (na + 1) * (nz + 1)
    f = []
    for k in range(nz):
        for i in range(na):
            q = (k * n + i, k * n + i + 1, (k + 1) * n + i + 1, (k + 1) * n + i)
            f.append(q); f.append(tuple(N + v for v in q[::-1]))
    rim = [i for i in range(n)] + [k * n + na for k in range(1, nz + 1)] + [nz * n + i for i in range(na - 1, -1, -1)] + [k * n for k in range(nz - 1, 0, -1)]
    for i, a in enumerate(rim):
        b = rim[(i + 1) % len(rim)]
        f.append((b, a, N + a, N + b))
    return _faces(self, top + bot, f, m)

def _seam(self, prof, pts, w, m, out=0.003):
    """Thin line drawn on the surface through (degrees, z) points: panel gaps, light strips, tattoos."""
    for (a0, z0), (a1, z1) in zip(pts, pts[1:]):
        steps = max(1, int(max(abs(a1 - a0) / 18, abs(z1 - z0) / 0.06)))
        P = [(prof.pt(a0 + (a1 - a0) * i / steps, z0 + (z1 - z0) * i / steps, out), prof.pt(a0 + (a1 - a0) * i / steps, z0 + (z1 - z0) * i / steps, out + 0.02)) for i in range(steps + 1)]
        for (p, po), (q, _) in zip(P, P[1:]):
            d = q - p
            if d.length < 1e-5:
                continue
            nrm = (po - p).normalized(); s = d.cross(nrm).normalized() * w / 2; dn = nrm * (out + 0.004); d = d.normalized() * w * 0.2
            p, q = p - d, q + d
            _faces(self, [p - s, p + s, q + s, q - s, p - s - dn, p + s - dn, q + s - dn, q - s - dn],
                   [(0, 1, 2, 3), (7, 6, 5, 4), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)], m)
    return self

def _tube(self, pts, r, m, seg=5):
    """Cable through points, rounded off with Catmull-Rom."""
    P = [Vector(p) for p in pts]
    path = []
    for i in range(len(P) - 1):
        a, b, c, d = P[max(i - 1, 0)], P[i], P[i + 1], P[min(i + 2, len(P) - 1)]
        for s in range(4):
            t = s / 4
            path.append(0.5 * ((2 * b) + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    path.append(P[-1])
    verts = []
    for i, p in enumerate(path):
        d = (path[min(i + 1, len(path) - 1)] - path[max(i - 1, 0)]).normalized()
        u = d.cross(Vector((0.31, 0.2, 0.93))).normalized(); v = d.cross(u)
        verts += [p + (u * math.cos(k / seg * math.tau) + v * math.sin(k / seg * math.tau)) * r for k in range(seg)]
    f = [(i * seg + k, i * seg + (k + 1) % seg, (i + 1) * seg + (k + 1) % seg, (i + 1) * seg + k) for i in range(len(path) - 1) for k in range(seg)]
    f += [tuple(range(seg))[::-1], tuple(range(len(verts) - seg, len(verts)))]
    return _faces(self, verts, f, m)

Node.loft, Node.plate, Node.seam, Node.tube, Node.faces = _loft, _plate, _seam, _tube, _faces

# ------------------------------------------------------------------ anatomy
def head_prof(w=1.0, jaw=1.0):
    return Prof([(1.537, 0, -0.050, 0.030 * jaw, 0.036), (1.553, 0, -0.040, 0.050 * jaw, 0.056), (1.583, 0, -0.022, 0.064 * jaw, 0.076),
                 (1.622, 0, -0.008, 0.073 * w, 0.089), (1.660, 0, 0.000, 0.077 * w, 0.094), (1.702, 0, 0.005, 0.079 * w, 0.098),
                 (1.742, 0, 0.012, 0.074 * w, 0.091), (1.775, 0, 0.016, 0.056 * w, 0.071), (1.793, 0, 0.018, 0.026 * w, 0.034)], 2.35, 14)

def face(h, H, skin, eyes, brow="Hair", lips=None, eye2=None, mouth=True):
    """Nose, lids, lit irises, brows, mouth and ears on a head surface."""
    h.faces([(-0.010, -0.088, 1.672), (0.010, -0.088, 1.672), (-0.019, -0.086, 1.618), (0.019, -0.086, 1.618), (0, -0.121, 1.622), (0, -0.099, 1.672)],
            [(0, 5, 4, 2), (5, 1, 3, 4), (2, 4, 3), (0, 2, 3, 1), (0, 1, 5)], skin)
    for s in (-1, 1):
        a = s * 25
        h.plate(H, a - 12, a + 12, 1.648, 1.672, 0.0015, "Dark", 2, 1)
        h.plate(H, a - 6.5, a + 6.5, 1.652, 1.667, 0.004, (eye2 or eyes) if s < 0 else eyes, 1, 1)
        h.plate(H, a - 14, a + 14, 1.671, 1.680, 0.006, skin, 2, 1)
        if brow:
            h.seam(H, [(a - s * 13, 1.684), (a + s * 4, 1.693), (a + s * 15, 1.686)], 0.009, brow, 0.006)
        h.box((s * 0.079, 0.012, 1.650), (0.014, 0.034, 0.055), skin, top=(1, 1.2), rot=(0, s * 10, 0))
    if not mouth:
        return
    h.seam(H, [(-17, 1.588), (0, 1.590), (17, 1.588)], 0.008, lips or "Fabric", 0.003)
    h.plate(H, -14, 14, 1.573, 1.583, 0.005, skin, 2, 1)

def cheek_chrome(h, H, side, metal="Chrome", gap="Dark"):
    """The panel-line look: skin that has clearly been opened and closed again."""
    s = side
    h.seam(H, [(s * 27, 1.646), (s * 30, 1.612), (s * 22, 1.575), (s * 14, 1.556)], 0.0045, gap)
    h.seam(H, [(s * 30, 1.612), (s * 62, 1.622), (s * 80, 1.640)], 0.0045, gap)
    h.seam(H, [(s * 42, 1.668), (s * 55, 1.650), (s * 62, 1.622), (s * 55, 1.580)], 0.0045, gap)
    h.plate(H, s * 48 - 9, s * 48 + 9, 1.598, 1.612, 0.003, metal, 1, 1)

def neck(t, skin, r=0.055):
    t.loft(Prof([(1.43, 0, 0.020, r * 1.25, r * 1.2), (1.48, 0, 0.014, r, r * 1.05), (1.585, 0, 0.004, r * 0.95, r)], 2, 10), skin)

def torso_prof(b=1.0, chest=1.0, waist=1.0):
    return Prof([(1.00, 0, 0.004, 0.152 * b * waist, 0.100 * waist), (1.09, 0, 0.004, 0.140 * b * waist, 0.095 * waist), (1.18, 0, 0.002, 0.150 * b * (waist + 1) / 2, 0.103),
                 (1.28, 0, 0.000, 0.176 * b, 0.117 * chest), (1.37, 0, 0.002, 0.190 * b, 0.122 * chest), (1.43, 0, 0.008, 0.176 * b, 0.104 * chest), (1.472, 0, 0.014, 0.100 * b, 0.076)], 2.7, 16)

def hip_prof(b=1.0):
    return Prof([(0.86, 0, 0.004, 0.120 * b, 0.088), (0.91, 0, 0.004, 0.160 * b, 0.112), (0.97, 0, 0.004, 0.163 * b, 0.112), (1.05, 0, 0.004, 0.150 * b, 0.101)], 2.6, 16)

def hand(f, x, s, m, knuckle=None):
    f.loft(Prof([(0.862, x, -0.004, 0.017, 0.040), (0.905, x, -0.004, 0.021, 0.042), (0.945, x, 0, 0.022, 0.030)], 2.6, 8), m)
    for i in range(4):
        y = -0.034 + i * 0.020
        f.box((x - s * 0.003, y, 0.842), (0.019, 0.017, 0.050), m, rot=(0, s * 8, 0)).box((x - s * 0.011, y, 0.803), (0.016, 0.015, 0.040), m, rot=(0, s * 24, 0))
        if knuckle:
            f.box((x + s * 0.014, y, 0.868), (0.010, 0.012, 0.014), knuckle)
    f.box((x - s * 0.010, -0.048, 0.880), (0.020, 0.020, 0.062), m, rot=(-24, 0, 0))

def arm_parts(side, b=1.0, thick=1.0):
    n = "L" if side > 0 else "R"
    x = side * 0.222 * b
    X = x + side * 0.012
    a = Node("Arm" + n, (x, 0, 1.425), "Torso")
    f = Node("Fore" + n, (X, 0, 1.15), "Arm" + n)
    up = Prof([(1.165, X, 0, 0.040 * thick, 0.043 * thick), (1.25, X, 0, 0.050 * thick, 0.054 * thick), (1.34, X, 0, 0.056 * thick, 0.062 * thick), (1.42, x, 0, 0.064 * thick, 0.072 * thick), (1.468, x - side * 0.012, 0, 0.040 * thick, 0.050 * thick)], 2.2, 10)
    lo = Prof([(0.935, X, 0, 0.027 * thick, 0.031 * thick), (1.00, X, 0, 0.034 * thick, 0.038 * thick), (1.09, X, 0, 0.044 * thick, 0.048 * thick), (1.150, X, 0, 0.040 * thick, 0.044 * thick)], 2.2, 10)
    return a, f, up, lo, X

def sleeve_arm(side, cloth, skin, b=1.0, cuff=None, thick=1.12, roll=False):
    a, f, up, lo, X = arm_parts(side, b, thick)
    a.loft(up, cloth); f.loft(lo, skin if roll else cloth)
    f.ball((X, 0, 1.15), 0.047 * thick, cloth)
    for z in (1.19, 1.215):
        a.plate(up, 0, 359, z, z + 0.010, 0.004, cloth, 10, 1)
    if cuff:
        f.plate(lo, 0, 359, 0.935, 0.962, 0.007, cuff, 10, 1)
    hand(f, X, side, skin)
    return a, f, up, lo, X

def chrome_arm(side, neon, b=1.0, thick=1.0, metal="Chrome", dark="Dark", heavy=False):
    """Full prosthetic: plated upper arm, exposed elbow joint, split forearm with a light line."""
    a, f, up, lo, X = arm_parts(side, b, thick)
    o = 90 * side                      # the outside of the arm
    a.loft(up, dark)
    a.plate(up, o - 85, o + 85, 1.355, 1.462, 0.010 * thick, metal, 5, 3, 0.15)
    a.plate(up, o - 70, o + 20, 1.215, 1.340, 0.007 * thick, metal, 4, 2, -0.2)
    a.plate(up, o + 35, o + 130, 1.205, 1.335, 0.006 * thick, "Panel", 4, 2)
    a.plate(up, o - 165, o - 85, 1.225, 1.330, 0.005 * thick, "Panel", 3, 2)
    a.seam(up, [(o + 27, 1.21), (o + 27, 1.345)], 0.008, neon, 0.005)
    a.cyl((X, 0, 1.152), 0.037 * thick, 0.037 * thick, 0.100 * thick, metal, 8, rot=(0, 90, 0)).cyl((X, 0, 1.152), 0.020, 0.020, 0.112 * thick, neon, 6, rot=(0, 90, 0))
    f.loft(lo, dark)
    f.plate(lo, o - 80, o + 10, 0.965, 1.125, 0.009 * thick, metal, 4, 3, -0.3)
    f.plate(lo, o + 28, o + 120, 0.960, 1.115, 0.007 * thick, metal, 4, 3, -0.2)
    f.plate(lo, o + 150, o + 235, 0.985, 1.105, 0.005 * thick, "Panel", 3, 2)
    f.seam(lo, [(o + 19, 0.965), (o + 19, 1.120)], 0.009, neon, 0.006)
    f.plate(lo, 0, 359, 0.938, 0.952, 0.006, metal, 10, 1)
    f.tube([(X - side * 0.025, 0.040 * thick, 1.21), (X - side * 0.030, 0.068 * thick, 1.15), (X - side * 0.022, 0.040 * thick, 1.08)], 0.007, "Dark")
    if heavy:
        f.box((X + side * 0.045, 0, 1.045), (0.030, 0.085, 0.130), metal, top=(1, 1.1), bevel=0.008)
        for z in (1.01, 1.045, 1.08):
            f.box((X + side * 0.061, 0, z), (0.004, 0.060, 0.010), neon)
        for y in (-0.03, 0.03):
            a.cyl((X + side * 0.040, y, 1.20), 0.009, 0.009, 0.11, "Light", 6)
    hand(f, X, side, dark if metal != "Gold" else metal, metal)
    return a, f, up, lo, X

def leg_parts(side, cloth, b=1.0, loose=1.0, shin=None):
    n = "L" if side > 0 else "R"
    x = side * 0.090 * b
    l = Node("Leg" + n, (x, 0, 0.92), "Hips"); k = Node("Shin" + n, (x, 0, 0.49), "Leg" + n)
    T = Prof([(0.485, x, -0.004, 0.056 * loose, 0.061 * loose), (0.60, x, 0.000, 0.066 * loose, 0.072 * loose), (0.75, x, 0.002, 0.079 * loose * b ** 0.5, 0.087 * loose), (0.87, x, 0.004, 0.084 * b ** 0.5, 0.096), (0.93, x, 0.006, 0.070 * b ** 0.5, 0.086)], 2.3, 10)
    S = Prof([(0.07, x, 0.018, 0.043, 0.050), (0.16, x, 0.014, 0.046 * loose, 0.052 * loose), (0.30, x, 0.012, 0.056 * loose, 0.064 * loose), (0.40, x, 0.006, 0.058 * loose, 0.064 * loose), (0.50, x, -0.004, 0.055 * loose, 0.060 * loose)], 2.3, 10)
    l.loft(T, cloth); k.loft(S, shin or cloth)
    k.ball((x, -0.006, 0.49), 0.058 * loose, cloth)
    return l, k, T, S, x

def boot(k, S, x, m, sole, high=0.22, plate=None, trim=None):
    k.plate(S, 0, 359, 0.075, high, 0.012, m, 10, 2)
    k.faces([(x + dx * w, y, z) for (y, z, w) in ((0.085, 0.018, 0.047), (-0.160, 0.018, 0.043), (-0.172, 0.055, 0.036), (-0.085, 0.100, 0.041), (0.010, 0.135, 0.050), (0.085, 0.120, 0.047)) for dx in (-1, 1)],
            [(0, 1, 3, 2), (2, 3, 5, 4), (4, 5, 7, 6), (6, 7, 9, 8), (8, 9, 11, 10), (10, 11, 1, 0), (0, 2, 4, 6, 8, 10), (11, 9, 7, 5, 3, 1)], m)
    k.box((x, -0.040, 0.013), (0.104, 0.270, 0.026), sole, bevel=0.005)
    for z in (0.118, 0.160) if high > 0.17 else ():
        k.box((x, -0.044, z), (0.098, 0.030, 0.016), trim or "Metal", bevel=0.003)
    if plate:
        k.box((x, -0.150, 0.052), (0.080, 0.055, 0.050), plate, top=(0.9, 0.7), bevel=0.006)

def knee(k, x, m, neon=None):
    k.box((x, -0.066, 0.49), (0.098, 0.034, 0.125), m, top=(0.82, 0.8), bevel=0.012)
    if neon:
        k.box((x, -0.085, 0.50), (0.052, 0.006, 0.010), neon)

def rifle(x, accent, long=True):
    g = Node("Gun", (x, -0.02, 0.86), "ForeR")      # points down the forearm, so an aimed arm aims the gun
    g.box((x, -0.02, 0.735), (0.046, 0.082, 0.30), "Dark", top=(1, 1.15), bevel=0.008)
    g.box((x, -0.024, 0.55 if long else 0.585), (0.036, 0.052, 0.20 if long else 0.11), "Panel", bevel=0.007)
    g.cyl((x, -0.016, 0.42 if long else 0.50), 0.011, 0.011, 0.14 if long else 0.08, "Metal", 6).cyl((x, -0.016, 0.365 if long else 0.46), 0.017, 0.017, 0.045, "Dark", 6)
    g.box((x, -0.090, 0.745), (0.028, 0.085, 0.055), "Panel", rot=(14, 0, 0), bevel=0.006)          # magazine
    g.box((x, -0.072, 0.880), (0.028, 0.070, 0.036), "Dark", rot=(-14, 0, 0))                       # grip
    g.box((x, 0.034, 0.71), (0.020, 0.028, 0.11), "Dark", bevel=0.005).box((x, 0.050, 0.71), (0.010, 0.008, 0.060), accent)   # smart sight
    for s in (-1, 1):
        g.box((x + s * 0.0235, -0.01, 0.70), (0.004, 0.012, 0.16), accent)
    g.box((x, -0.02, 0.945), (0.034, 0.060, 0.12), "Panel", top=(1, 1.25), bevel=0.008)             # stock
    return g

def spine(t, T, z0, z1, metal, neon, n=6):
    for i in range(n):
        z = z0 + (z1 - z0) * i / (n - 1)
        p = T.pt(180, z, 0.006)
        t.box((0, p.y, z), (0.044, 0.026, 0.026), metal, top=(0.8, 0.8), bevel=0.004)
        if i % 2:
            t.box((0, p.y + 0.015, z), (0.018, 0.006, 0.008), neon)

# ------------------------------------------------------------------ the hacker
def ghost():
    b = 0.98
    h = Node("Hips", (0, 0, 0.94)); HP = hip_prof(b)
    h.loft(HP, "Cloth").plate(HP, 0, 359, 0.995, 1.030, 0.010, "Leather", 16, 1).box((0, -0.120, 1.013), (0.055, 0.014, 0.036), "Chrome", bevel=0.004)
    for a, m in ((70, "Leather"), (112, "Panel"), (-78, "Leather"), (-118, "Panel")):
        h.plate(HP, a - 15, a + 15, 0.915, 0.998, 0.034, m, 2, 1)
    h.plate(HP, -70, -62, 0.945, 0.975, 0.038, "NCyan", 1, 1)
    h.tube([(0.10, -0.105, 1.00), (0.135, -0.118, 0.955), (0.16, -0.07, 0.995)], 0.004, "Chrome")

    t = Node("Torso", (0, 0, 1.04), "Hips"); T = torso_prof(b)
    t.loft(T, "Suitskin")
    for a0, a1 in ((24, 180), (180, 336)):                      # open at the front
        t.plate(T, a0, a1, 1.085, 1.455, 0.020, "Leather", 9, 6)
    t.plate(T, 22, 180, 1.075, 1.105, 0.026, "Panel", 9, 1).plate(T, 180, 338, 1.075, 1.105, 0.026, "Panel", 9, 1)
    for s in (-1, 1):
        t.seam(T, [(s * 25, 1.09), (s * 25, 1.28), (s * 21, 1.42)], 0.011, "NCyan", 0.023)
        t.plate(T, s * 62 - 30, s * 62 + 30, 1.385, 1.450, 0.030, "JacketY", 4, 2)
        t.seam(T, [(s * 8, 1.06), (s * 11, 1.20), (s * 7, 1.40)], 0.006, "NMagenta", 0.003)
    t.plate(T, 128, 232, 1.19, 1.40, 0.027, "JacketY", 6, 3, 0.1)
    neck(t, "Skin", 0.050)
    C = Prof([(1.425, 0, 0.020, 0.112, 0.100), (1.50, 0, 0.024, 0.098, 0.094), (1.560, 0, 0.034, 0.104, 0.104)], 2.2, 14)
    t.plate(C, 42, 318, 1.435, 1.555, 0.016, "Leather", 10, 2)                     # popped collar with a lit rim
    t.plate(C, 42, 318, 1.550, 1.564, 0.020, "NCyan", 10, 1)
    # cyberdeck rig, plugged into the nape
    t.box((0, 0.178, 1.275), (0.215, 0.070, 0.250), "Panel", top=(0.9, 0.85), bevel=0.018)
    t.box((0, 0.215, 1.285), (0.135, 0.016, 0.130), "Dark", bevel=0.006)
    for i, m in enumerate(("NCyan", "NMagenta", "NCyan", "NCyan")):
        t.box((-0.012 + 0.012 * (i % 2), 0.2245, 1.240 + i * 0.030), (0.100 - 0.024 * (i % 2), 0.005, 0.010), m)
    for s in (-1, 1):
        t.box((s * 0.092, 0.196, 1.275), (0.018, 0.050, 0.200), "Chrome", bevel=0.005)
        t.tube([(s * 0.060, 0.190, 1.390), (s * 0.072, 0.178, 1.470), (s * 0.030, 0.110, 1.560), (s * 0.016, 0.078, 1.605)], 0.0075, "Dark" if s < 0 else "JacketY")
    t.tube([(0.092, 0.200, 1.180), (0.160, 0.130, 1.130), (0.172, 0.040, 1.090)], 0.007, "Dark")

    d = Node("Head", (0, 0, 1.51), "Torso"); H = head_prof(0.97, 0.94)
    d.loft(H, "Skin"); face(d, H, "Skin", "NCyan", "HairPink")
    cheek_chrome(d, H, 1); cheek_chrome(d, H, -1)
    d.seam(H, [(0, 1.560), (0, 1.545)], 0.006, "Chrome").seam(H, [(-8, 1.700), (0, 1.735), (8, 1.700)], 0.004, "Dark")
    # right side shaved back to the interface hardware, hair thrown over to the left
    d.plate(H, -128, -66, 1.668, 1.738, 0.007, "Chrome", 3, 2, 0.15)
    for i in range(3):
        d.plate(H, -116 + i * 17, -106 + i * 17, 1.690, 1.716, 0.011, "NCyan" if i != 1 else "NMagenta", 1, 1)
    d.plate(H, 152, 208, 1.565, 1.655, 0.010, "Chrome", 3, 2, 0.2)
    for z in (1.585, 1.610, 1.635):
        d.plate(H, 174, 186, z, z + 0.011, 0.014, "NCyan", 1, 1)
    d.plate(H, -150, -60, 1.735, 1.790, 0.012, "Hair", 5, 2).plate(H, -24, 215, 1.712, 1.792, 0.024, "HairPink", 10, 3)
    for a, z0, o in ((52, 1.635, 0.030), (78, 1.590, 0.034), (104, 1.568, 0.036), (130, 1.572, 0.032), (154, 1.600, 0.026), (176, 1.655, 0.022)):
        d.plate(H, a - 15, a + 13, z0, 1.765, 0.020, "HairPink" if a != 104 else "HairTip", 1, 3, -0.75, o * 0.45)
    for a, l in ((-14, 0.052), (6, 0.066), (26, 0.060), (44, 0.052)):     # fringe, swept across
        p = H.pt(a, 1.735, 0.020)
        d.box((p.x + 0.014, p.y - 0.004, p.z + 0.018), (0.040, 0.026, l), "HairPink", top=(1.1, 1), rot=(16, 38, a * 0.8), bevel=0.005)

    aL, fL, *_ = chrome_arm(1, "NCyan", b)
    aR, fR, up, lo, X = sleeve_arm(-1, "Leather", "Skin", b, "JacketY")
    aR.plate(up, -150, -30, 1.290, 1.330, 0.005, "JacketY", 5, 1)
    fR.box((X - 0.038, -0.004, 1.045), (0.026, 0.066, 0.110), "Panel", bevel=0.006).box((X - 0.053, -0.004, 1.045), (0.004, 0.048, 0.085), "NCyan")
    out = [h, t, d, aL, fL, aR, fR]
    for s in (1, -1):
        l, k, TT, S, x = leg_parts(s, "Cloth", b, 1.06)
        l.plate(TT, s * 90 - 38, s * 90 + 38, 0.640, 0.760, 0.022, "Leather", 3, 2)
        l.plate(TT, 0, 359, 0.770, 0.790, 0.007, "Panel", 10, 1)
        l.seam(TT, [(s * 40, 0.60), (s * 55, 0.86)], 0.006, "NMagenta")
        knee(k, x, "Panel", "NCyan"); boot(k, S, x, "Leather", "NMagenta", 0.25, "Panel", "Chrome")
        out += [l, k]
    return out

# ------------------------------------------------------------------ corporate soldier
def soldier():
    b = 1.10
    h = Node("Hips", (0, 0, 0.94)); HP = hip_prof(b)
    h.loft(HP, "Cloth").plate(HP, 0, 359, 0.990, 1.035, 0.014, "Dark", 16, 1)
    for a in (28, -28, 78, -78, 125, -125):
        h.plate(HP, a - 15, a + 15, 0.930, 1.005, 0.034, "Panel", 2, 1)
    h.plate(HP, -15, 15, 0.860, 0.985, 0.016, "Armor", 2, 2, -0.4)
    t = Node("Torso", (0, 0, 1.04), "Hips"); T = torso_prof(b, 1.08)
    t.loft(T, "Cloth")
    for s in (-1, 1):
        t.plate(T, s * 32 - 30, s * 32 + 30, 1.255, 1.425, 0.030, "Armor", 4, 3, 0.2)                # split breastplate
        t.plate(T, s * 34 - 26, s * 34 + 26, 1.405, 1.425, 0.036, "Crimson", 4, 1)
        t.plate(T, s * 30 - 22, s * 30 + 22, 1.145, 1.235, 0.018, "Armor", 3, 1)
        t.plate(T, s * 26 - 19, s * 26 + 19, 1.065, 1.130, 0.014, "Panel", 3, 1)
        t.plate(T, s * 92 - 22, s * 92 + 22, 1.110, 1.330, 0.015, "Panel", 3, 3)
        t.plate(T, s * 148 - 28, s * 148 + 28, 1.180, 1.410, 0.026, "Armor", 4, 3)
    t.box((0, -0.160, 1.335), (0.022, 0.012, 0.130), "NRed").box((0.085, -0.163, 1.362), (0.052, 0.010, 0.012), "NWhite")
    spine(t, T, 1.12, 1.40, "Chrome", "NRed"); t.box((0, 0.160, 1.300), (0.150, 0.050, 0.170), "Dark", bevel=0.014)
    for s in (-1, 1):
        t.tube([(s * 0.060, 0.178, 1.36), (s * 0.100, 0.140, 1.465), (s * 0.052, 0.072, 1.545)], 0.009, "Dark")
    neck(t, "Dark", 0.058)
    C = Prof([(1.43, 0, 0.014, 0.112, 0.100), (1.505, 0, 0.010, 0.096, 0.092)], 2.4, 14)
    t.plate(C, 0, 359, 1.435, 1.505, 0.014, "Armor", 14, 1)
    d = Node("Head", (0, 0, 1.51), "Torso"); H = head_prof(1.0, 1.04)
    d.loft(H, "Skin"); face(d, H, "Skin", "Dark", None)
    d.plate(H, -62, 62, 1.537, 1.574, 0.007, "Chrome", 6, 1).seam(H, [(-60, 1.574), (60, 1.574)], 0.004, "Dark", 0.008)       # chrome jaw
    for s in (-1, 1):
        d.plate(H, s * 92 - 30, s * 92 + 30, 1.565, 1.660, 0.018, "Panel", 3, 2)
        d.cyl((s * 0.102, 0.010, 1.655), 0.034, 0.030, 0.022, "Dark", 8, rot=(0, 90, 0)).cyl((s * 0.115, 0.010, 1.655), 0.013, 0.013, 0.006, "NRed", 6, rot=(0, 90, 0))
    d.plate(H, 0, 359, 1.690, 1.792, 0.020, "Armor", 14, 3).plate(H, 60, 300, 1.575, 1.700, 0.018, "Armor", 10, 2)            # helmet shell
    d.plate(H, -66, 66, 1.634, 1.700, 0.022, "Dark", 8, 2)                                                                  # sensor band over the eyes
    for a, z, r in ((-26, 1.672, 0.015), (-6, 1.658, 0.010), (9, 1.678, 0.008), (30, 1.664, 0.017)):
        p = H.pt(a, z, 0.026); d.cyl(p, r, r * 0.8, 0.014, "NRed", 8, rot=(90, 0, a))
    d.plate(H, -10, 10, 1.702, 1.790, 0.028, "Crimson", 2, 3).plate(H, 170, 190, 1.640, 1.790, 0.026, "Crimson", 2, 4)
    d.cyl((0.108, 0.045, 1.745), 0.005, 0.003, 0.13, "Dark", 4)
    out = [h, t, d]
    for s in (1, -1):
        a, f, up, lo, X = sleeve_arm(s, "Cloth", "Dark", b, "Panel", 1.12)
        o = 90 * s
        a.plate(up, o - 85, o + 85, 1.345, 1.475, 0.028, "Armor", 5, 3, 0.2).plate(up, o - 80, o + 80, 1.335, 1.352, 0.032, "Crimson", 5, 1)
        a.plate(up, o - 45, o + 45, 1.225, 1.315, 0.012, "Panel", 3, 2)
        f.plate(lo, o - 75, o + 75, 0.965, 1.120, 0.015, "Armor", 4, 2).seam(lo, [(o, 0.985), (o, 1.100)], 0.010, "NRed", 0.018)
        l, k, TT, S, x = leg_parts(s, "Cloth", b, 1.06)
        l.plate(TT, s * 20 - 48, s * 20 + 48, 0.600, 0.800, 0.018, "Armor", 4, 3, -0.2).plate(TT, s * 108 - 26, s * 108 + 26, 0.640, 0.760, 0.024, "Dark", 2, 2)
        knee(k, x, "Panel", "NRed"); k.plate(S, -58, 58, 0.180, 0.420, 0.018, "Armor", 4, 3, -0.2); boot(k, S, x, "Dark", "Dark", 0.20, "Armor", "Panel")
        out += [a, f, l, k]
    return out + [rifle(-0.222 * b - 0.012, "NRed")]

# ------------------------------------------------------------------ chromed mercenary
def merc():
    b = 1.08; sk = "SkinDark"
    h = Node("Hips", (0, 0, 0.94)); HP = hip_prof(b)
    h.loft(HP, "Olive").plate(HP, 0, 359, 0.990, 1.032, 0.012, "Leather", 16, 1).box((0, -0.126, 1.010), (0.060, 0.014, 0.040), "Gold", bevel=0.004)
    for a in (60, 100, -95):
        h.plate(HP, a - 16, a + 16, 0.900, 0.998, 0.036, "Leather", 2, 1)
    t = Node("Torso", (0, 0, 1.04), "Hips"); T = torso_prof(b, 1.06, 0.96)
    t.loft(T, lambda k, a: sk if k < 2 else "Cloth")
    for s in (-1, 1):                                       # subdermal abdominal plates and tactical vest
        t.seam(T, [(s * 7, 1.06), (s * 9, 1.17)], 0.005, "Dark").plate(T, s * 24 - 12, s * 24 + 12, 1.085, 1.115, 0.003, "Chrome", 2, 1).plate(T, s * 24 - 12, s * 24 + 12, 1.130, 1.160, 0.003, "Chrome", 2, 1)
        t.plate(T, s * 33 - 31, s * 33 + 31, 1.190, 1.420, 0.024, "Olive", 4, 3, 0.15).plate(T, s * 30 - 12, s * 30 + 12, 1.200, 1.285, 0.048, "Leather", 2, 1)
        t.plate(T, s * 140 - 38, s * 140 + 38, 1.190, 1.420, 0.022, "Olive", 5, 3)
        t.plate(T, s * 66 - 9, s * 66 + 9, 1.350, 1.465, 0.030, "Leather", 2, 2)
    t.box((0, -0.158, 1.385), (0.090, 0.010, 0.014), "NAmber")
    neck(t, sk, 0.060); t.plate(Prof([(1.46, 0, 0.012, 0.064, 0.066), (1.50, 0, 0.010, 0.060, 0.062)], 2, 10), 0, 359, 1.462, 1.498, 0.006, "Chrome", 10, 1)
    spine(t, T, 1.06, 1.20, "Chrome", "NAmber", 4)
    d = Node("Head", (0, 0, 1.51), "Torso"); H = head_prof(1.0, 1.08)
    d.loft(H, sk); face(d, H, sk, "NAmber", "Hair"); cheek_chrome(d, H, -1)
    d.plate(H, 8, 78, 1.540, 1.600, 0.005, "Chrome", 4, 2, 0.2).seam(H, [(12, 1.600), (48, 1.606), (74, 1.598)], 0.004, "Dark", 0.006)     # half a metal jaw
    d.plate(H, 14, 44, 1.640, 1.690, 0.010, "Chrome", 2, 1).plate(H, 22, 35, 1.650, 1.672, 0.016, "NAmber", 1, 1)                         # replaced left eye
    for s in (-1, 1):
        d.plate(H, s * 98 - 26, s * 98 + 26, 1.690, 1.725, 0.004, "Chrome", 3, 1).seam(H, [(s * 60, 1.735), (s * 100, 1.748), (s * 150, 1.735)], 0.006, "NAmber")
        d.ball((s * 0.088, 0.010, 1.625), 0.007, "Gold")
    for i in range(8):                                      # mohawk
        a = 0.16 + i * 0.30; y, z = 0.016 - math.cos(a + 0.5) * 0.085, 1.712 + math.sin(a + 0.5) * 0.082
        d.box((0, y * 1.28, max(z, 1.66) + 0.032), (0.026, 0.044, 0.094 - abs(i - 3) * 0.008), "HairTip" if i % 2 else "HairPink", top=(0.5, 0.55), rot=(math.degrees(math.pi / 2 - a - 0.5), 0, 0))
    out = [h, t, d]
    for s in (1, -1):
        a, f, *_ = chrome_arm(s, "NAmber", b, 1.22, "Chrome" if s > 0 else "Metal", heavy=True)
        l, k, TT, S, x = leg_parts(s, "Olive", b, 1.14)
        l.plate(TT, s * 88 - 34, s * 88 + 34, 0.600, 0.740, 0.026, "Olive", 3, 2).plate(TT, 0, 359, 0.765, 0.785, 0.007, "Leather", 10, 1)
        knee(k, x, "Leather"); boot(k, S, x, "Leather", "Dark", 0.27, "Chrome")
        out += [a, f, l, k]
    return out + [rifle(-0.222 * b - 0.012, "NAmber", False)]

# ------------------------------------------------------------------ the one who gave up his face
def borg():
    b = 1.04; sk = "SkinPale"
    h = Node("Hips", (0, 0, 0.94)); HP = hip_prof(b)
    h.loft(HP, "Leather").plate(HP, 0, 359, 0.995, 1.030, 0.010, "Metal", 16, 1)
    h.tube([(-0.13, -0.100, 1.00), (-0.172, -0.092, 0.930), (-0.170, 0.030, 0.985)], 0.005, "Chrome")
    t = Node("Torso", (0, 0, 1.04), "Hips"); T = torso_prof(b, 0.98, 0.84)
    t.loft(T, lambda k, a: "Dark" if k < 2 else sk)          # no abdomen left, only hydraulics
    for a in (-58, -20, 20, 58, 120, -120):
        p, q = T.pt(a, 1.03, 0.006), T.pt(a, 1.185, 0.004); t.tube([p, (p + q) / 2, q], 0.010, "Chrome" if abs(a) != 20 else "NRed", 6)
    for i in range(4):                                       # external ribs
        z = 1.205 + i * 0.042
        for s in (-1, 1):
            t.seam(T, [(s * 9, z - 0.012), (s * 45, z), (s * 95, z + 0.022), (s * 150, z + 0.012)], 0.015, "Chrome", 0.010)
    t.plate(T, -9, 9, 1.175, 1.400, 0.015, "Metal", 2, 3).cyl((0, -0.140, 1.315), 0.028, 0.024, 0.030, "Dark", 8, rot=(90, 0, 0)).cyl((0, -0.156, 1.315), 0.017, 0.015, 0.010, "NRed", 8, rot=(90, 0, 0))
    for a0, a1 in ((52, 180), (180, 308)):                   # sleeveless long coat
        t.plate(T, a0, a1, 1.06, 1.452, 0.026, "Leather", 7, 5)
    t.plate(Prof([(1.43, 0, 0.022, 0.118, 0.100), (1.54, 0, 0.036, 0.112, 0.108)], 2.2, 14), 70, 290, 1.435, 1.535, 0.016, "Leather", 8, 2)
    for s in (-1, 1):
        h.plate(HP, s * 122 - 54, s * 122 + 54, 0.865, 1.005, 0.030, "Leather", 5, 1)
        t.tube([(s * 0.050, 0.130, 1.30), (s * 0.082, 0.150, 1.43), (s * 0.048, 0.092, 1.56), (s * 0.052, 0.072, 1.640)], 0.010, "Dark" if s > 0 else "NRed")
    neck(t, "Metal", 0.050)
    for a in (-40, 0, 40):
        t.tube([(math.sin(math.radians(a)) * 0.058, -math.cos(math.radians(a)) * 0.056 + 0.014, z) for z in (1.455, 1.50, 1.555)], 0.008, "Dark")
    d = Node("Head", (0, 0, 1.51), "Torso"); H = head_prof(0.98, 0.98)
    d.loft(H, sk)
    d.plate(H, -64, 64, 1.606, 1.718, 0.012, "Metal", 8, 3, 0.1).plate(H, -50, 50, 1.618, 1.706, 0.017, "Dark", 6, 2)          # the optic array
    for a, z, r in ((-30, 1.678, 0.019), (-6, 1.690, 0.011), (-9, 1.654, 0.013), (16, 1.672, 0.016), (36, 1.690, 0.010), (34, 1.652, 0.012), (10, 1.634, 0.008)):
        p = H.pt(a, z, 0.022); d.cyl(p, r * 1.35, r * 1.25, 0.012, "Chrome", 8, rot=(90, 0, a)); p = H.pt(a, z, 0.030); d.cyl(p, r, r * 0.8, 0.010, "NRed", 8, rot=(90, 0, a))
    d.plate(H, -46, 46, 1.540, 1.596, 0.010, "Chrome", 6, 2)                                                                # respirator jaw
    for a in (-27, -9, 9, 27):
        d.plate(H, a - 4, a + 4, 1.550, 1.588, 0.014, "Dark", 1, 1)
    for s in (-1, 1):
        d.seam(H, [(s * 66, 1.700), (s * 92, 1.735), (s * 150, 1.742)], 0.007, "Chrome").plate(H, s * 92 - 16, s * 92 + 16, 1.630, 1.690, 0.012, "Metal", 2, 1)
    d.seam(H, [(0, 1.722), (0, 1.775)], 0.012, "Chrome", 0.005).plate(H, 160, 200, 1.600, 1.760, 0.010, "Chrome", 2, 4)
    for z in (1.63, 1.67, 1.71):
        d.plate(H, 173, 187, z, z + 0.014, 0.014, "NRed", 1, 1)
    aL, fL, up, lo, X = sleeve_arm(1, sk, sk, b, None, 0.98, True)      # last arm he was born with
    for z in (1.02, 1.06, 1.10):
        fL.seam(lo, [(0, z), (120, z + 0.016), (240, z), (359, z)], 0.009, "Dark", 0.002)
    aL.seam(up, [(40, 1.24), (110, 1.30), (60, 1.36), (120, 1.40)], 0.010, "Dark", 0.002); aL.plate(up, 20, 160, 1.205, 1.222, 0.004, "Chrome", 5, 1)
    aR, fR, *_ = chrome_arm(-1, "NRed", b, 1.12, "Metal", heavy=True)
    out = [h, t, d, aL, fL, aR, fR]
    for s in (1, -1):
        l, k, TT, S, x = leg_parts(s, "Cloth" if s > 0 else "Dark", b, 1.0)
        if s < 0:                                            # one leg is a prosthetic
            l.plate(TT, -70, 70, 0.590, 0.820, 0.012, "Metal", 5, 3, -0.2).seam(TT, [(-86, 0.60), (-86, 0.82)], 0.010, "NRed", 0.006)
            k.plate(S, -62, 62, 0.250, 0.430, 0.012, "Metal", 5, 3, -0.2).plate(S, 130, 230, 0.270, 0.420, 0.010, "Chrome", 3, 2)
        else:
            l.plate(TT, 0, 359, 0.700, 0.725, 0.008, "Leather", 10, 1).plate(TT, 0, 359, 0.640, 0.660, 0.008, "Leather", 10, 1)
        knee(k, x, "Metal"); boot(k, S, x, "Leather", "Dark", 0.24, "Metal", "Chrome")
        out += [l, k]
    return out + [rifle(-0.222 * b - 0.012, "NRed", False)]

# ------------------------------------------------------------------ Mordane's full-borg bodyguard
def enforcer():
    b = 1.36
    h = Node("Hips", (0, 0, 0.94)); HP = hip_prof(b)
    h.loft(HP, "Dark").plate(HP, 0, 359, 0.985, 1.040, 0.018, "Metal", 16, 1).plate(HP, -24, 24, 0.850, 1.010, 0.026, "Armor", 3, 2, -0.4)
    for s in (-1, 1):
        h.plate(HP, s * 88 - 34, s * 88 + 34, 0.880, 1.020, 0.030, "Armor", 3, 2)
    t = Node("Torso", (0, 0, 1.04), "Hips"); T = torso_prof(b, 1.34, 0.92)
    t.loft(T, "Dark")
    for a in (-34, -12, 12, 34):
        p, q = T.pt(a, 1.02, 0.010), T.pt(a, 1.200, 0.010); t.tube([p, (p + q) / 2 + Vector((0, -0.008, 0)), q], 0.013, "Metal", 6)
    for s in (-1, 1):
        t.plate(T, s * 36 - 34, s * 36 + 34, 1.230, 1.445, 0.046, "Armor", 5, 3, 0.15).plate(T, s * 36 - 30, s * 36 + 30, 1.222, 1.240, 0.052, "Gold", 5, 1)
        t.plate(T, s * 100 - 26, s * 100 + 26, 1.100, 1.360, 0.026, "Metal", 3, 3).plate(T, s * 148 - 28, s * 148 + 28, 1.130, 1.440, 0.040, "Armor", 4, 3)
        t.box((s * 0.130, 0.205, 1.430), (0.085, 0.120, 0.190), "Panel", top=(0.8, 0.8), bevel=0.016)                       # reactor stacks
        t.cyl((s * 0.130, 0.205, 1.540), 0.026, 0.030, 0.050, "Dark", 8).cyl((s * 0.130, 0.205, 1.560), 0.018, 0.018, 0.016, "NRed", 8)
        t.tube([(s * 0.130, 0.160, 1.36), (s * 0.170, 0.110, 1.490), (s * 0.072, 0.040, 1.540)], 0.015, "Dark")
    t.cyl((0, -0.200, 1.335), 0.046, 0.040, 0.030, "Metal", 8, rot=(90, 0, 0)).cyl((0, -0.216, 1.335), 0.030, 0.026, 0.014, "NRed", 8, rot=(90, 0, 0))
    spine(t, T, 1.08, 1.30, "Chrome", "NRed", 5)
    C = Prof([(1.43, 0, 0.010, 0.150, 0.120), (1.55, 0, 0.020, 0.132, 0.120)], 2.5, 14)
    t.plate(C, 34, 326, 1.430, 1.560, 0.026, "Armor", 12, 2)                                                                # gorget the head sinks into
    neck(t, "Dark", 0.075)
    d = Node("Head", (0, 0, 1.51), "Torso"); H = head_prof(1.06, 1.14)
    d.loft(H, "Metal")
    d.plate(H, -24, 24, 1.612, 1.690, 0.003, "SkinPale", 4, 2)                                                             # a strip of the man who used to be in there
    for s in (-1, 1):
        d.plate(H, s * 14 - 7, s * 14 + 7, 1.654, 1.668, 0.008, "NRed", 1, 1).plate(H, s * 46 - 22, s * 46 + 22, 1.560, 1.700, 0.018, "Armor", 3, 3)
        d.plate(H, s * 105 - 36, s * 105 + 36, 1.570, 1.720, 0.016, "Armor", 4, 3).box((s * 0.102, 0.010, 1.660), (0.022, 0.060, 0.060), "Dark", bevel=0.006).box((s * 0.115, 0.010, 1.660), (0.006, 0.040, 0.010), "NRed")
    d.plate(H, -52, 52, 1.540, 1.608, 0.016, "Chrome", 6, 2, -0.1)
    for i in range(6):
        d.plate(H, -32 + i * 11, -26 + i * 11, 1.552, 1.598, 0.021, "Dark", 1, 1)
    d.plate(H, 0, 359, 1.695, 1.792, 0.016, "Armor", 14, 3).plate(H, -9, 9, 1.695, 1.790, 0.026, "Gold", 2, 3).plate(H, 171, 189, 1.600, 1.790, 0.026, "Gold", 2, 4)
    out = [h, t, d]
    for s in (1, -1):
        a, f, up, lo, X = chrome_arm(s, "NRed", b, 1.45, "Metal", heavy=True)
        o = 90 * s
        a.plate(up, o - 95, o + 95, 1.345, 1.478, 0.050, "Armor", 6, 3, 0.15).plate(up, o - 90, o + 90, 1.335, 1.352, 0.055, "Gold", 6, 1)
        l, k, TT, S, x = leg_parts(s, "Dark", b, 1.24)
        l.plate(TT, s * 12 - 66, s * 12 + 66, 0.580, 0.840, 0.024, "Armor", 5, 3, -0.15).seam(TT, [(s * 92, 0.60), (s * 92, 0.82)], 0.016, "NRed", 0.006)
        l.plate(TT, 140, 220, 0.600, 0.800, 0.016, "Metal", 3, 2)
        k.box((x, -0.086, 0.50), (0.125, 0.050, 0.150), "Metal", top=(0.8, 0.8), bevel=0.016).box((x, -0.114, 0.505), (0.060, 0.008, 0.014), "NRed")
        k.plate(S, -75, 75, 0.160, 0.430, 0.026, "Armor", 5, 3, -0.2).plate(S, 130, 230, 0.200, 0.420, 0.016, "Metal", 3, 2)
        boot(k, S, x, "Dark", "Metal", 0.18, "Armor"); k.box((x, -0.045, 0.020), (0.135, 0.300, 0.040), "Metal", bevel=0.008)
        out += [a, f, l, k]
    return out + [rifle(-0.222 * b - 0.012, "NRed")]

# ------------------------------------------------------------------ Silas Mordane
def mordane():
    b = 1.0; sk = "SkinPale"
    h = Node("Hips", (0, 0, 0.94)); HP = hip_prof(b)
    h.loft(HP, "Suit").plate(HP, 0, 359, 1.000, 1.028, 0.007, "Dark", 16, 1).box((0, -0.112, 1.014), (0.044, 0.010, 0.030), "Gold")
    for a0, a1 in ((26, 180), (180, 334)):                   # coat skirt
        h.plate(HP, a0, a1, 0.845, 1.030, 0.022, "Suit", 9, 2)
    t = Node("Torso", (0, 0, 1.04), "Hips"); T = torso_prof(b, 1.0, 0.98)
    t.loft(T, "Dark")
    for s in (-1, 1):
        t.plate(T, *((20, 180) if s > 0 else (180, 340)), 1.02, 1.458, 0.016, "Suit", 9, 6)
        t.plate(T, s * 25 - 10, s * 25 + 10, 1.180, 1.440, 0.023, "Suit", 2, 3, 0.2)                   # lapels, edged in gold
        t.seam(T, [(s * 17, 1.030), (s * 15, 1.200), (s * 33, 1.420)], 0.006, "Gold", 0.024)
        t.plate(T, s * 64 - 30, s * 64 + 30, 1.410, 1.462, 0.026, "Suit", 4, 1)
    t.plate(T, -6, 6, 1.06, 1.43, 0.004, "Fabric", 1, 4)
    for z in (1.10, 1.16, 1.22):
        t.box((0, T.pt(0, z, 0.008).y, z), (0.012, 0.006, 0.012), "Gold")
    neck(t, sk, 0.052)
    for a in (-34, -12, 12, 34):                             # gold neural lines down the throat
        N = Prof([(1.43, 0, 0.020, 0.065, 0.062), (1.585, 0, 0.004, 0.050, 0.052)], 2, 10); t.seam(N, [(a, 1.470), (a * 0.8, 1.560)], 0.005, "Gold", 0.003)
    C = Prof([(1.43, 0, 0.020, 0.098, 0.088), (1.535, 0, 0.022, 0.086, 0.084)], 2.2, 14)
    t.plate(C, 30, 330, 1.440, 1.532, 0.012, "Suit", 12, 2).plate(C, 30, 330, 1.526, 1.536, 0.015, "Gold", 12, 1)            # mandarin collar
    d = Node("Head", (0, 0, 1.51), "Torso"); H = head_prof(0.96, 0.92)
    d.loft(H, sk); face(d, H, sk, "NAmber", "HairWhite")
    for s in (-1, 1):
        d.seam(H, [(s * 28, 1.642), (s * 34, 1.606), (s * 24, 1.560)], 0.005, "Gold").seam(H, [(s * 34, 1.606), (s * 74, 1.630)], 0.005, "Gold").seam(H, [(s * 18, 1.702), (s * 40, 1.712), (s * 66, 1.690)], 0.005, "Gold")
    d.plate(H, 52, 104, 1.634, 1.704, 0.006, "Gold", 3, 2, 0.2).plate(H, 70, 86, 1.655, 1.680, 0.011, "NAmber", 1, 1)
    d.plate(H, 36, 324, 1.700, 1.792, 0.015, "HairWhite", 14, 3).plate(H, 82, 278, 1.612, 1.712, 0.012, "HairWhite", 10, 2).plate(H, -38, 38, 1.728, 1.792, 0.018, "HairWhite", 5, 2)
    for a in (-24, -8, 8, 24):                               # combed straight back
        d.seam(H, [(a, 1.738), (a * 1.1, 1.782)], 0.006, "Light", 0.020)
    d.plate(H, -9, 9, 1.538, 1.556, 0.006, "HairWhite", 2, 1)
    aR, fR, up, lo, X = sleeve_arm(-1, "Suit", sk, b, "Gold", 1.08)
    aL, fL, *_ = chrome_arm(1, "NAmber", b, 0.98, "Gold")
    aL.plate(arm_parts(1, b, 1.0)[2], 0, 359, 1.330, 1.470, 0.016, "Suit", 10, 2)                                            # sleeve pinned up to show off the arm
    out = [h, t, d, aL, fL, aR, fR]
    for s in (1, -1):
        l, k, TT, S, x = leg_parts(s, "Suit", b, 1.0)
        l.seam(TT, [(0, 0.50), (0, 0.86)], 0.004, "Light"); k.seam(S, [(0, 0.12), (0, 0.46)], 0.004, "Light")
        boot(k, S, x, "Dark", "Gold", 0.10)
        out += [l, k]
    return out

# ------------------------------------------------------------------ combat android
def android():
    b = 1.02
    h = Node("Hips", (0, 0, 0.94))
    h.box((0, 0.004, 0.955), (0.200, 0.150, 0.120), "Dark", top=(1.1, 1), bevel=0.025).box((0, -0.072, 0.945), (0.110, 0.040, 0.140), "Shell", top=(1.5, 1), bevel=0.014)
    for s in (-1, 1):
        h.cyl((s * 0.100, 0, 0.925), 0.062, 0.062, 0.052, "Metal", 10, rot=(0, 90, 0)).box((s * 0.125, 0.010, 0.985), (0.040, 0.130, 0.095), "Shell", top=(0.8, 0.9), bevel=0.014)
    h.box((0, 0.082, 0.965), (0.110, 0.030, 0.085), "Shell", bevel=0.010)
    t = Node("Torso", (0, 0, 1.04), "Hips"); T = torso_prof(b, 1.06, 0.9)
    t.cyl((0, 0.012, 1.10), 0.044, 0.044, 0.20, "Dark", 8)                                                                  # you can see daylight round its spine
    for i in range(4):
        t.cyl((0, 0.012, 1.035 + i * 0.042), 0.058, 0.058, 0.018, "Metal", 8)
    for s in (-1, 1):
        t.cyl((s * 0.078, -0.020, 1.115), 0.011, 0.011, 0.180, "Chrome", 6, rot=(0, s * 8, 0)).cyl((s * 0.078, 0.048, 1.115), 0.011, 0.011, 0.180, "Chrome", 6, rot=(0, s * 8, 0))
    B = Prof([(1.185, 0, 0.004, 0.105, 0.080), (1.235, 0, 0.000, 0.150, 0.108), (1.330, 0, -0.004, 0.188, 0.124), (1.415, 0, 0.004, 0.182, 0.110), (1.462, 0, 0.012, 0.105, 0.072)], 3.0, 16)
    t.loft(B, "Dark")
    for s in (-1, 1):
        t.plate(B, s * 37 - 31, s * 37 + 31, 1.262, 1.440, 0.022, "Shell", 5, 3, 0.2).plate(B, s * 34 - 24, s * 34 + 24, 1.205, 1.248, 0.016, "Shell", 4, 1, -0.2)
        t.plate(B, s * 106 - 28, s * 106 + 28, 1.225, 1.400, 0.014, "Shell", 4, 2).plate(B, s * 152 - 22, s * 152 + 22, 1.230, 1.435, 0.022, "Shell", 3, 3)
        t.plate(B, s * 44 - 14, s * 44 + 14, 1.300, 1.312, 0.026, "Hazard", 2, 1)
    t.plate(B, -4, 4, 1.215, 1.430, 0.012, "NAmber", 1, 3)
    t.box((0, 0.142, 1.335), (0.110, 0.040, 0.150), "Metal", bevel=0.012)
    for i in range(3):
        t.box((0, 0.164, 1.295 + i * 0.038), (0.074, 0.006, 0.014), "NAmber")
    t.cyl((0, 0.010, 1.495), 0.034, 0.034, 0.11, "Metal", 8)
    for a in (40, 140, 220, 320):
        x, y = math.sin(math.radians(a)) * 0.048, -math.cos(math.radians(a)) * 0.048 + 0.010; t.tube([(x * 1.5, y * 1.5, 1.45), (x, y, 1.50), (x, y, 1.555)], 0.007, "Dark")
    d = Node("Head", (0, 0, 1.51), "Torso")
    H = Prof([(1.555, 0, -0.020, 0.038, 0.052), (1.585, 0, -0.014, 0.056, 0.076), (1.640, 0, -0.004, 0.070, 0.094), (1.700, 0, 0.006, 0.074, 0.100), (1.755, 0, 0.014, 0.062, 0.086), (1.785, 0, 0.018, 0.034, 0.052)], 2.6, 14)
    d.loft(H, "Dark")
    d.plate(H, -58, 58, 1.690, 1.784, 0.014, "Shell", 7, 3).plate(H, -40, 40, 1.558, 1.626, 0.013, "Shell", 5, 2, -0.3)        # blank mask, split by the sensor slot
    d.plate(H, -54, 54, 1.640, 1.676, 0.008, "NAmber", 7, 1).plate(H, -7, 7, 1.634, 1.682, 0.014, "Dark", 1, 1)
    for s in (-1, 1):
        d.plate(H, s * 112 - 42, s * 112 + 42, 1.600, 1.770, 0.015, "Shell", 5, 3, 0.1).cyl((s * 0.088, 0.010, 1.655), 0.030, 0.026, 0.020, "Metal", 8, rot=(0, 90, 0)).box((s * 0.096, 0.045, 1.755), (0.010, 0.020, 0.120), "Shell", top=(0.6, 0.5), rot=(-18, 0, 0))
    d.plate(H, 166, 194, 1.600, 1.770, 0.010, "NAmber", 1, 3)
    out = [h, t, d]
    for s in (1, -1):
        a, f, up, lo, X = chrome_arm(s, "NAmber", b, 0.94, "Shell")
        a.ball((s * 0.222 * b, 0, 1.425), 0.066, "Metal").plate(up, 90 * s - 80, 90 * s + 80, 1.375, 1.470, 0.030, "Shell", 5, 2, 0.2)
        x = s * 0.096; n = "L" if s > 0 else "R"
        l = Node("Leg" + n, (x, 0, 0.92), "Hips"); k = Node("Shin" + n, (x, 0, 0.49), "Leg" + n)
        TT = Prof([(0.52, x, 0, 0.034, 0.040), (0.66, x, 0, 0.046, 0.056), (0.82, x, 0, 0.054, 0.068), (0.90, x, 0, 0.040, 0.050)], 2.6, 10)
        S = Prof([(0.09, x, 0.020, 0.026, 0.030), (0.22, x, 0.020, 0.034, 0.040), (0.38, x, 0.014, 0.046, 0.056), (0.46, x, 0.004, 0.036, 0.042)], 2.6, 10)
        l.loft(TT, "Dark").plate(TT, -72, 72, 0.600, 0.870, 0.016, "Shell", 5, 3, -0.2).plate(TT, 135, 225, 0.620, 0.840, 0.012, "Shell", 3, 2).seam(TT, [(s * 90, 0.62), (s * 90, 0.84)], 0.010, "NAmber", 0.004)
        k.cyl((x, 0, 0.49), 0.046, 0.046, 0.098, "Metal", 10, rot=(0, 90, 0)).cyl((x, 0, 0.49), 0.022, 0.022, 0.106, "NAmber", 8, rot=(0, 90, 0))
        k.loft(S, "Dark").plate(S, -70, 70, 0.190, 0.440, 0.016, "Shell", 5, 3, -0.25).plate(S, 130, 230, 0.250, 0.420, 0.016, "Shell", 3, 2)
        k.cyl((x, 0.058, 0.195), 0.009, 0.009, 0.200, "Chrome", 6, rot=(6, 0, 0))
        k.box((x, -0.070, 0.040), (0.088, 0.150, 0.056), "Shell", top=(0.8, 0.6), shift=(0, 0.03), bevel=0.010).box((x, 0.050, 0.035), (0.070, 0.070, 0.060), "Metal", bevel=0.008).box((x, -0.030, 0.010), (0.080, 0.220, 0.020), "Dark").cyl((x, 0.012, 0.085), 0.032, 0.032, 0.080, "Metal", 8, rot=(0, 90, 0))
        out += [a, f, l, k]
    return out + [rifle(-0.222 * b - 0.012, "NAmber")]

model("Player", *ghost())
model("Guard", *soldier())
model("Merc", *merc())
model("Borg", *borg())
model("Enforcer", *enforcer())
model("Android", *android())
model("CEO", *mordane())

# ------------------------------------------------------------------ sentry mech: reverse-jointed walker
b = Node("Base", (0, 0, 0.98))
b.box((0, 0.02, 0.98), (0.36, 0.36, 0.20), "Dark", top=(0.85, 0.85), bevel=0.04).cyl((0, 0.02, 1.10), 0.16, 0.14, 0.10, "Metal", 10)
b.box((0, -0.175, 0.97), (0.22, 0.05, 0.14), "Armor", bevel=0.014).box((0, -0.204, 0.98), (0.14, 0.008, 0.014), "NRed")
t = Node("Turret", (0, 0, 1.13), "Base")
H = Prof([(1.13, 0, 0.00, 0.24, 0.24), (1.24, 0, -0.04, 0.34, 0.38), (1.42, 0, -0.03, 0.36, 0.40), (1.58, 0, 0.03, 0.29, 0.32), (1.66, 0, 0.05, 0.18, 0.21)], 3.2, 16)
t.loft(H, "Dark")
for s in (-1, 1):
    t.plate(H, s * 40 - 26, s * 40 + 26, 1.190, 1.350, 0.034, "Armor", 4, 2, -0.2).plate(H, s * 96 - 26, s * 96 + 26, 1.200, 1.600, 0.030, "Armor", 3, 4).plate(H, s * 148 - 26, s * 148 + 26, 1.200, 1.620, 0.034, "Armor", 3, 4)
    t.plate(H, s * 96 - 22, s * 96 + 22, 1.330, 1.350, 0.038, "Hazard", 3, 1)
    t.ball((s * 0.43, 0.02, 1.40), 0.130, "Metal")
    t.box((s * 0.500, -0.130, 1.370), (0.190, 0.500, 0.230), "Armor", top=(0.8, 0.85), bevel=0.034).box((s * 0.500, -0.140, 1.490), (0.090, 0.300, 0.030), "Panel", bevel=0.010)
    t.box((s * 0.597, -0.130, 1.370), (0.008, 0.300, 0.020), "NRed")
    for k in range(6 if s < 0 else 0):                       # rotary cannon on its right arm
        a = k / 6 * math.tau; t.cyl((s * 0.500 + math.cos(a) * 0.046, -0.520, 1.360 + math.sin(a) * 0.046), 0.016, 0.016, 0.340, "Chrome", 6, rot=(90, 0, 0))
    t.tube([(s * 0.46, 0.130, 1.450), (s * 0.40, 0.300, 1.560), (s * 0.200, 0.320, 1.500)], 0.022, "Dark", 6)
t.cyl((-0.500, -0.420, 1.360), 0.080, 0.080, 0.060, "Metal", 10, rot=(90, 0, 0)).cyl((-0.500, -0.640, 1.360), 0.074, 0.074, 0.040, "Dark", 10, rot=(90, 0, 0))
for dx in (-0.045, 0.045):                                   # rocket cells on the left
    for dz in (-0.045, 0.045):
        t.cyl((0.500 + dx, -0.385, 1.370 + dz), 0.036, 0.036, 0.030, "Dark", 8, rot=(90, 0, 0)).cyl((0.500 + dx, -0.398, 1.370 + dz), 0.020, 0.016, 0.020, "Crimson", 6, rot=(90, 0, 0))
t.plate(H, -62, 62, 1.385, 1.500, 0.026, "Panel", 8, 2).plate(H, -50, 50, 1.405, 1.480, 0.032, "Dark", 7, 1)                  # sensor brow
for a, z, r in ((-22, 1.448, 0.030), (0, 1.438, 0.040), (22, 1.448, 0.030), (-40, 1.440, 0.016), (40, 1.440, 0.016)):
    p = H.pt(a, z, 0.044); t.cyl(p, r, r * 0.8, 0.030, "NRed", 8, rot=(90, 0, a))
t.plate(H, -70, 70, 1.520, 1.640, 0.034, "Armor", 8, 2, 0.1)
for i in range(4):
    t.box((0, 0.345 - i * 0.004, 1.300 + i * 0.058), (0.230, 0.050, 0.028), "Metal", rot=(-12, 0, 0)).box((0, 0.375 - i * 0.004, 1.294 + i * 0.058), (0.200, 0.012, 0.010), "NAmber")
t.cyl((0.17, 0.16, 1.80), 0.009, 0.005, 0.34, "Metal", 4).ball((0.17, 0.16, 1.975), 0.016, "NRed").box((-0.16, 0.14, 1.70), (0.10, 0.13, 0.07), "Panel", bevel=0.014)
parts = [b, t]
for s, n in ((1, "L"), (-1, "R")):                           # thigh forward, calf back, long foot: a bird's leg
    x = s * 0.25
    u = Node("Thigh" + n, (x, 0.02, 0.96), "Base")
    u.cyl((x, 0.02, 0.96), 0.115, 0.115, 0.130, "Metal", 10, rot=(0, 90, 0)).cyl((x + s * 0.070, 0.02, 0.96), 0.060, 0.060, 0.020, "NAmber", 8, rot=(0, 90, 0))
    u.box((x, -0.095, 0.770), (0.130, 0.160, 0.420), "Armor", top=(1.1, 1.25), bevel=0.030, rot=(-31, 0, 0)).box((x + s * 0.072, -0.095, 0.770), (0.010, 0.030, 0.260), "NRed", rot=(-31, 0, 0))
    u.cyl((x, 0.030, 0.790), 0.024, 0.024, 0.300, "Chrome", 6, rot=(-20, 0, 0))
    c = Node("Calf" + n, (x, -0.215, 0.590), "Thigh" + n)
    c.cyl((x, -0.215, 0.590), 0.075, 0.075, 0.160, "Metal", 10, rot=(0, 90, 0))
    c.box((x, -0.045, 0.410), (0.100, 0.110, 0.440), "Armor", top=(1.1, 1.15), bevel=0.022, rot=(42, 0, 0)).cyl((x, 0.010, 0.460), 0.018, 0.018, 0.300, "Chrome", 6, rot=(48, 0, 0))
    c.box((x, -0.130, 0.420), (0.070, 0.020, 0.180), "Hazard", rot=(42, 0, 0))
    o = Node("Foot" + n, (x, 0.120, 0.230), "Calf" + n)
    o.cyl((x, 0.120, 0.230), 0.058, 0.058, 0.130, "Metal", 8, rot=(0, 90, 0)).box((x, 0.040, 0.135), (0.085, 0.100, 0.230), "Dark", bevel=0.016, rot=(-38, 0, 0))
    for dx in (-0.055, 0.055):
        o.box((x + dx, -0.130, 0.040), (0.075, 0.270, 0.075), "Armor", top=(0.8, 0.6), shift=(0, 0.04), bevel=0.014, rot=(0, 0, dx * 160))
    o.box((x, 0.110, 0.038), (0.090, 0.140, 0.070), "Armor", top=(0.8, 0.7), bevel=0.014)
    parts += [u, c, o]
model("Sentry", *parts)

# ------------------------------------------------------------------ hunter drone
d = Node("Body")
B = Prof([(-0.130, 0, 0.00, 0.085, 0.140), (-0.070, 0, -0.01, 0.155, 0.240), (0.000, 0, 0.00, 0.185, 0.290), (0.060, 0, 0.02, 0.150, 0.240), (0.105, 0, 0.04, 0.070, 0.130)], 2.5, 14)
d.loft(B, "Dark")
for s in (-1, 1):
    d.plate(B, s * 96 - 44, s * 96 + 44, -0.060, 0.085, 0.020, "Armor", 5, 3, 0.1).plate(B, s * 96 - 36, s * 96 + 36, -0.012, 0.004, 0.026, "Crimson", 5, 1)
    d.tube([(s * 0.060, -0.200, -0.110), (s * 0.085, -0.070, -0.190), (s * 0.070, 0.120, -0.100)], 0.010, "Metal")
    d.box((s * 0.075, 0.330, 0.020), (0.018, 0.150, 0.090), "Armor", top=(1, 0.6), shift=(0, 0.05))
d.plate(B, -46, 46, 0.030, 0.100, 0.020, "Armor", 5, 2, 0.2).plate(B, 150, 210, -0.050, 0.080, 0.018, "Panel", 3, 2).plate(B, 162, 198, 0.000, 0.016, 0.024, "NAmber", 2, 1)
d.plate(B, -44, 44, -0.075, 0.026, 0.016, "Panel", 5, 2)
for a, z, r in ((0, -0.022, 0.050), (-27, -0.008, 0.024), (27, -0.008, 0.024), (-18, -0.056, 0.014), (18, -0.056, 0.014)):
    p = B.pt(a, z, 0.024); d.cyl(p, r * 1.3, r * 1.2, 0.030, "Dark", 10, rot=(90, 0, a)); p = B.pt(a, z, 0.040); d.cyl(p, r, r * 0.75, 0.020, "NRed", 10, rot=(90, 0, a))
d.box((0, -0.090, -0.165), (0.070, 0.200, 0.060), "Panel", bevel=0.012).cyl((0, -0.270, -0.168), 0.014, 0.014, 0.200, "Chrome", 6, rot=(90, 0, 0)).cyl((0, -0.350, -0.168), 0.021, 0.021, 0.040, "Dark", 6, rot=(90, 0, 0))
parts = [d]
for i, (sx, sy) in enumerate(((-1, -1), (1, -1), (-1, 1), (1, 1))):
    ax, ay = sx * 0.40, sy * 0.33
    d.tube([(sx * 0.130, sy * 0.120, 0.010), (sx * 0.250, sy * 0.230, 0.060), (ax, ay, 0.030)], 0.024, "Metal", 6)
    for k in range(12):                                      # ducted fans
        a = k / 12 * math.tau
        d.box((ax + math.cos(a) * 0.175, ay + math.sin(a) * 0.175, 0.045), (0.020, 0.098, 0.070), "Armor" if k % 3 else "Crimson", top=(0.7, 1), rot=(0, 0, math.degrees(a)))
    d.cyl((ax, ay, 0.015), 0.040, 0.030, 0.075, "Panel", 8).box((ax, ay, 0.018), (0.330, 0.018, 0.014), "Dark").box((ax + sx * 0.130, ay + sy * 0.130, 0.045), (0.026, 0.026, 0.022), "NRed")
    r = Node("Rotor%d" % i, (ax, ay, 0.060), "Body")
    for k in range(3):
        r.box((ax + math.cos(k * math.tau / 3) * 0.080, ay + math.sin(k * math.tau / 3) * 0.080, 0.060), (0.150, 0.030, 0.007), "Light", rot=(14, 0, k * 120))
    r.cyl((ax, ay, 0.062), 0.020, 0.012, 0.030, "Metal", 6)
    parts.append(r)
model("Drone", *parts)

# ------------------------------------------------------------------ Wren, the voice on the radio
def blade(n, pts, w, m, tip=None, thick=0.006, centre=(0, 0.01)):
    """A feather of hair: a flat tapering ribbon through points, its face turned away from the head."""
    P = [Vector(p) for p in pts]; V = []; N = len(P)
    for i, p in enumerate(P):
        d = (P[min(i + 1, N - 1)] - P[max(i - 1, 0)]).normalized()
        o = Vector((p.x - centre[0], p.y - centre[1], 0.02)).normalized()
        k = w * (0.75, 1.0, 0.92, 0.62, 0.30, 0.1)[min(5, round(i / (N - 1) * 5))] / 2
        side = d.cross(o).normalized() * k
        V += [p - side, p + o * thick, p + side, p - o * thick * 0.4]
    f, names = [(3, 2, 1, 0), tuple(range(4 * N - 4, 4 * N))], [m, tip or m]
    for i in range(N - 1):
        for j in range(4):
            f.append((4 * i + j, 4 * i + (j + 1) % 4, 4 * i + 4 + (j + 1) % 4, 4 * i + 4 + j)); names.append(tip if tip and i >= N - 2 else m)
    n.faces(V, f, lambda q: names[q])

def wren():
    """Head and shoulders only: she is seen on a call, never in the building. Eyelids, mouth and lower lip move."""
    b = 0.92; sk = "SkinDark"
    t = Node("Torso", (0, 0, 1.04)); T = torso_prof(b, 1.04, 0.92)
    t.loft(T, "Suitskin")
    for s in (-1, 1):
        t.plate(T, *((20, 180) if s > 0 else (180, 340)), 1.04, 1.458, 0.018, "Crimson", 9, 6)
        t.plate(T, s * 25 - 9, s * 25 + 9, 1.10, 1.440, 0.027, "Leather", 2, 4, 0.1)
        t.seam(T, [(s * 15, 1.06), (s * 15, 1.25), (s * 17, 1.43)], 0.006, "NAmber", 0.028)
        X = s * 0.188
        up = Prof([(1.10, X + s * 0.016, 0.004, 0.050, 0.056), (1.25, X + s * 0.012, 0.004, 0.060, 0.066), (1.36, X, 0.004, 0.068, 0.078), (1.42, X - s * 0.014, 0.006, 0.072, 0.080), (1.462, X - s * 0.040, 0.010, 0.056, 0.060)], 2.2, 10)
        t.loft(up, "Crimson")
        for k in range(3):                                   # shoulder layered like folded feathers
            t.plate(up, s * 90 - 100, s * 90 + 100, 1.395 - k * 0.048, 1.452 - k * 0.048, 0.020 - k * 0.005, "Crimson" if k % 2 == 0 else "Leather", 6, 1, 0, -0.010)
        t.seam(up, [(s * 90 - 80, 1.395), (s * 90 + 80, 1.395)], 0.005, "NAmber", 0.022)
    neck(t, sk, 0.047)
    N = Prof([(1.43, 0, 0.020, 0.059, 0.056), (1.48, 0, 0.014, 0.047, 0.049), (1.585, 0, 0.004, 0.045, 0.047)], 2, 10)
    t.plate(N, -34, 34, 1.492, 1.532, 0.006, "Chrome", 3, 2, 0.2)                                  # voice implant at the throat
    for z in (1.502, 1.512, 1.522):
        t.seam(N, [(-18, z), (18, z)], 0.0035, "NAmber", 0.008)
    for s in (-1, 1):
        t.seam(N, [(s * 36, 1.515), (s * 72, 1.530), (s * 96, 1.575)], 0.005, "Chrome", 0.003)
    C = Prof([(1.425, 0, 0.026, 0.108, 0.096), (1.50, 0, 0.034, 0.104, 0.098), (1.600, 0, 0.052, 0.122, 0.112)], 2.2, 16)
    t.plate(C, 48, 312, 1.435, 1.590, 0.014, "Crimson", 12, 2).plate(C, 50, 310, 1.440, 1.580, -0.002, "Leather", 12, 2)
    t.plate(C, 48, 312, 1.586, 1.597, 0.018, "Chrome", 12, 1)

    d = Node("Head", (0, 0, 1.51), "Torso"); H = head_prof(0.93, 0.84)
    d.loft(H, sk); face(d, H, sk, "NAmber", "Shell", mouth=False)
    d.seam(H, [(-14, 1.591), (-5, 1.5955), (0, 1.594), (5, 1.5955), (14, 1.591)], 0.0075, "Crimson", 0.004)                  # upper lip
    d.plate(H, -10, 10, 1.556, 1.568, 0.004, sk, 2, 1)
    for s in (-1, 1):
        d.seam(H, [(s * 37, 1.664), (s * 48, 1.674)], 0.006, "Dark", 0.005)                        # winged liner
        for k in range(3):                                   # three chrome feathers along the cheekbone
            a, z = s * (40 + k * 13), 1.628 + k * 0.006
            d.seam(H, [(a, z - k * 0.010), (a + s * 13, z + 0.011 - k * 0.010)], 0.0085 - k * 0.0015, "Chrome", 0.004)
        d.plate(H, s * 25 - 13, s * 25 + 13, 1.6635, 1.674, 0.0058, sk, 2, 1).seam(H, [(s * 13, 1.661), (s * 25, 1.664), (s * 38, 1.662)], 0.0045, "Dark", 0.0055)   # heavy lids
    d.seam(H, [(0, 1.712), (0, 1.728)], 0.006, "NAmber", 0.004)
    # silver hair laid like feathers: short and tucked on her right, long on her left, tips dipped in crimson
    d.plate(H, 40, 320, 1.690, 1.791, 0.010, "Shell", 14, 3).plate(H, 96, 264, 1.560, 1.700, 0.012, "HairWhite", 9, 2)
    d.ball((0, 0.022, 1.772), 0.062, "Shell", (1, 1.2, 0.52), 2)
    q = lambda a, z, o: H.pt(a, z, o)
    for i, a in enumerate((34, 18, 2, -14, -30, -46)):                                                   # fringe thrown over from the parting
        blade(d, [q(a, 1.738, 0.004), q(a - 4, 1.768, 0.020), Vector((0.032 - i * 0.013, -0.026, 1.818 - i * 0.004)), Vector((0.028 - i * 0.012, 0.040, 1.814 - i * 0.003)), Vector((0.024 - i * 0.010, 0.094, 1.782)), Vector((0.020 - i * 0.009, 0.118, 1.725))], 0.044, "Shell" if i % 2 == 0 else "HairWhite")
    for k, (a, z1, z0, o) in enumerate(((44, 1.752, 1.500, 0.022), (58, 1.760, 1.462, 0.030), (74, 1.764, 1.430, 0.040))):       # long locks, falling in front of her shoulder
        blade(d, [q(a - 16, z1, 0.010), q(a - 6, 1.728, 0.022), q(a, 1.680, o), q(a + 2, 1.620, o + 0.006), q(a - 2, 1.570, o + 0.018), Vector((0.070 + k * 0.016, -0.086 + k * 0.012, z0 + 0.030)), Vector((0.060 + k * 0.020, -0.094 + k * 0.012, z0))], 0.036, "HairWhite" if k == 1 else "Shell", "Crimson", 0.007)
    for s in (-1, 1):
        for k, (a, z0) in enumerate(((104, 1.585), (124, 1.552), (146, 1.532), (170, 1.526))):
            blade(d, [q(s * (a - 24), 1.752, 0.014), q(s * (a - 12), 1.712, 0.024), q(s * a, 1.655, 0.028), q(s * a, z0 + 0.030, 0.034), q(s * (a + 4), z0, 0.052)], 0.044, "Shell" if k % 2 == 0 else "HairWhite", "Crimson")
    for k in range(3):                                                                                   # her right: cropped, with the interface showing
        d.plate(H, -84 + k * 10, -76 + k * 10, 1.706, 1.732, 0.014, "NAmber" if k == 1 else "Chrome", 1, 1)
    for s in (-1, 1):
        # headset
        d.cyl((s * 0.083, 0.014, 1.648), 0.030, 0.026, 0.022, "Dark", 10, rot=(0, s * 90, 0)).cyl((s * 0.094, 0.014, 1.648), 0.020, 0.018, 0.010, "Chrome", 10, rot=(0, s * 90, 0)).cyl((s * 0.100, 0.014, 1.648), 0.009, 0.009, 0.006, "NAmber", 6, rot=(0, 90, 0))
    d.tube([(0.088, 0.004, 1.636), (0.090, -0.040, 1.606), (0.072, -0.088, 1.580), (0.042, -0.112, 1.572)], 0.0035, "Dark").ball((0.040, -0.113, 1.572), 0.0075, "Chrome").ball((0.037, -0.119, 1.574), 0.003, "NAmber")

    c = H.pt(0, 1.589, 0)
    o = Node("Mouth", (0, c.y, 1.590), "Head"); o.plate(H, -11, 11, 1.574, 1.590, 0.0022, "Dark", 2, 1, -0.25)
    l = Node("Lip", (0, c.y, 1.585), "Head"); l.plate(H, -11, 11, 1.5795, 1.5885, 0.0055, "Crimson", 2, 1, -0.35)
    y = Node("Lids", (0, H.pt(25, 1.66, 0).y, 1.672), "Head")
    for s in (-1, 1):
        y.plate(H, s * 25 - 12, s * 25 + 12, 1.649, 1.672, 0.0065, sk, 2, 1)
        y.seam(H, [(s * 25 - 11, 1.650), (s * 25 + 11, 1.650)], 0.004, "Dark", 0.007)
    return [t, d, o, l, y]
model("Wren", *wren())

# ------------------------------------------------------------------ the singer
def mirelle():
    """Second target. Read from across an arena: long blue hair, a white suit and a lit halo behind her head."""
    b = 0.88; sk = "SkinPale"
    h = Node("Hips", (0, 0, 0.94)); HP = hip_prof(0.95)
    h.loft(HP, "Suitskin").plate(HP, 0, 359, 1.004, 1.030, 0.010, "Chrome", 16, 1).seam(HP, [(-60, 1.017), (60, 1.017)], 0.008, "NMagenta", 0.014)
    for s in (-1, 1):                                        # cut-away stage skirt: open at the front, long at the back
        h.plate(HP, *((48, 180) if s > 0 else (180, 312)), 0.860, 1.000, 0.030, "Shell", 7, 2, 0.25)
        for k, (a, z0) in enumerate(((78, 0.66), (110, 0.58), (142, 0.53), (168, 0.50))):
            q = HP.pt(s * a, 0.90, 0.030); o = Vector((q.x, q.y, 0)).normalized()
            blade(h, [HP.pt(s * a, 0.985, 0.026), q + o * 0.010, q + o * 0.045 + Vector((0, 0, (z0 - 0.90) * 0.5)), q + o * 0.075 + Vector((0, 0, z0 - 0.90))], 0.085, "Shell", "NMagenta", 0.010)

    t = Node("Torso", (0, 0, 1.04), "Hips"); T = torso_prof(b, 1.04, 0.82)
    t.loft(T, "Suitskin")
    for s in (-1, 1):
        t.plate(T, *((26, 180) if s > 0 else (180, 334)), 1.215, 1.455, 0.018, "Shell", 9, 4)                                # short white jacket
        t.seam(T, [(s * 27, 1.220), (s * 30, 1.330), (s * 24, 1.440)], 0.009, "NMagenta", 0.022)
        t.plate(T, *((20, 60) if s > 0 else (300, 340)), 1.385, 1.455, 0.026, "HairPink", 4, 1)                             # turned-up lapels
        t.seam(T, [(s * 10, 1.060), (s * 16, 1.150), (s * 12, 1.240)], 0.006, "NCyan", 0.003)
        X = s * 0.188
        up = Prof([(1.36, X, 0.004, 0.054, 0.062), (1.42, X - s * 0.010, 0.006, 0.060, 0.068), (1.470, X - s * 0.034, 0.008, 0.040, 0.050)], 2.2, 10)
        t.loft(up, "Shell")
        for k in range(3):                                   # shoulders like folded petals
            t.plate(up, s * 90 - 95, s * 90 + 95, 1.405 - k * 0.026, 1.458 - k * 0.026, 0.016 - k * 0.004, "Chrome" if k == 1 else "Shell", 6, 1, 0, 0.008)
        t.seam(up, [(s * 90 - 80, 1.432), (s * 90 + 80, 1.432)], 0.005, "NMagenta", 0.022)
    t.plate(T, 0, 359, 1.205, 1.222, 0.022, "Chrome", 16, 1)
    spine(t, T, 1.06, 1.19, "Chrome", "NMagenta", 4)
    neck(t, sk, 0.046)
    N = Prof([(1.43, 0, 0.020, 0.058, 0.055), (1.48, 0, 0.014, 0.046, 0.048), (1.585, 0, 0.004, 0.044, 0.046)], 2, 10)
    t.plate(N, 0, 359, 1.490, 1.516, 0.006, "Chrome", 10, 1).seam(N, [(-40, 1.503), (40, 1.503)], 0.006, "NMagenta", 0.010)

    d = Node("Head", (0, 0, 1.51), "Torso"); H = head_prof(0.91, 0.76)
    d.loft(H, sk); face(d, H, sk, "NCyan", "HairTip", "HairPink")
    for s in (-1, 1):
        d.seam(H, [(s * 36, 1.664), (s * 50, 1.678)], 0.007, "NMagenta", 0.005)                                              # lit eyeliner
        d.seam(H, [(s * 30, 1.640), (s * 40, 1.615), (s * 34, 1.590)], 0.005, "Chrome", 0.004)
        d.ball((s * 0.079, -0.004, 1.618), 0.008, "NMagenta")
    d.seam(H, [(0, 1.708), (0, 1.730)], 0.007, "NCyan", 0.004)
    # hair: a cap, a fringe and long locks to the small of her back
    d.plate(H, 42, 318, 1.680, 1.791, 0.012, "HairTip", 14, 3).plate(H, 90, 270, 1.560, 1.690, 0.016, "HairTip", 10, 2)
    d.ball((0, 0.022, 1.772), 0.064, "HairTip", (1, 1.2, 0.55), 2)
    q = lambda a, z, o: H.pt(a, z, o)
    for a, z in ((-40, 1.690), (-26, 1.712), (-12, 1.722), (2, 1.722), (16, 1.712), (30, 1.700), (44, 1.684)):
        blade(d, [Vector((0.004, 0.020, 1.818)), q(a * 1.1, 1.775, 0.016), q(a, 1.745, 0.018), q(a, z, 0.014)], 0.036, "HairTip")
    for s in (-1, 1):
        blade(d, [q(s * 50, 1.765, 0.010), q(s * 56, 1.710, 0.020), q(s * 60, 1.640, 0.024), Vector((s * 0.098, -0.052, 1.540)), Vector((s * 0.108, -0.098, 1.420)), Vector((s * 0.098, -0.120, 1.290)), Vector((s * 0.088, -0.112, 1.210))], 0.050, "HairTip", "HairPink", 0.012)
        for k, (a, x, z0) in enumerate(((84, 0.128, 1.20), (112, 0.112, 1.12), (138, 0.080, 1.07), (164, 0.032, 1.04))):
            blade(d, [q(s * (a - 14), 1.765, 0.010), q(s * a, 1.700, 0.026), q(s * a, 1.620, 0.030), Vector((s * x, 0.110 + k * 0.006, 1.500)), Vector((s * x * 1.12, 0.160 + k * 0.006, 1.380)), Vector((s * x, 0.175 + k * 0.004, z0 + 0.10)), Vector((s * x * 0.9, 0.165, z0))], 0.072, "HairTip", "HairPink", 0.014)
    # the halo, held up by two thin arms, and a headset microphone
    R = 0.165
    ring = [(R * math.sin(math.tau * i / 16), 0.120, 1.715 + R * math.cos(math.tau * i / 16)) for i in range(17)]
    d.tube(ring, 0.0065, "NMagenta", 4)
    for s in (-1, 1):
        d.tube([(s * 0.050, 0.085, 1.690), (s * 0.090, 0.115, 1.700), (s * R, 0.120, 1.715)], 0.004, "Chrome")
    d.tube([(0.084, 0.004, 1.636), (0.086, -0.040, 1.604), (0.066, -0.086, 1.580), (0.038, -0.108, 1.572)], 0.0035, "Dark").ball((0.034, -0.112, 1.572), 0.009, "Chrome")

    aL, fL, *_ = chrome_arm(1, "NMagenta", b, 0.84); aR, fR, *_ = chrome_arm(-1, "NCyan", b, 0.84)
    out = [h, t, d, aL, fL, aR, fR]
    for s in (1, -1):
        l, k, TT, S, x = leg_parts(s, "Suitskin", b, 0.92, "Shell")
        l.plate(TT, 0, 359, 0.500, 0.690, 0.008, "Shell", 10, 3, 0, 0.004).plate(TT, 0, 359, 0.690, 0.703, 0.016, "NMagenta" if s > 0 else "NCyan", 10, 1)      # thigh-high boots
        k.seam(S, [(s * 90, 0.10), (s * 90, 0.47)], 0.008, "NMagenta" if s > 0 else "NCyan", 0.004)
        knee(k, x, "Chrome"); boot(k, S, x, "Shell", "Chrome", 0.16, "Chrome")
        out += [l, k]
    return out
model("Mirelle", *mirelle())
