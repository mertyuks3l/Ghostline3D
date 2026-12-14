# Halo Arena, the second mission. exec()'d by build_models.py, which supplies Node, model, sign, math, Vector,
# and by characters.py before it: Prof, loft and tube.
# Every wall here is a plain core, and each room hangs its own panels on its side of it: Side_X, Floor_X and Ceil_X
# are 2 m pieces, and TowerData says which room uses which style.
import random

MATS.update({
    "Plaster": ("a39587", 0, 1), "Breeze": ("8f8275", 0, 1), "BreezeB": ("7f7266", 0, 1), "Oxblood": ("74242f", 0, 1), "Cream": ("e0d0b0", 0, 1),
    "Screed": ("6d645e", 0, 1), "Plank": ("94623d", 0, 1), "PlankB": ("7a4d2e", 0, 1), "Walnut": ("4d2f22", 0, 1), "Velvet": ("8a3560", 0, 1),
    "Plum": ("3d2346", 0, 1), "Soot": ("1d181e", 0, 1), "Steel": ("8f878c", 0, 1), "Rosegold": ("dc9680", 0, 1), "Pearl": ("ece4ee", 0, 1),
    "Teal": ("2f8f8a", 0, 1), "Foam": ("3b3048", 0, 1), "Carpet": ("5c2a50", 0, 1), "Blossom": ("ff8fc4", 0, 1), "Rust": ("a3552f", 0, 1),
    "ShirtA": ("c2477a", 0, 1), "ShirtB": ("3f7f9f", 0, 1), "ShirtC": ("d9a441", 0, 1), "ShirtD": ("7a5cc0", 0, 1), "Mirror": ("b9c6d8", 0, 1),
    "NPink": ("ff5fb0", 4, 1), "NWarm": ("ffc98a", 4, 1), "NViolet": ("9a5cff", 4, 1),
})
W = -0.08                       # the face of the wall core; panels grow from here towards -Y

# --------------------------------------------------------------- walls
n = Node("Core"); n.box((0, 0, 2), (2, 0.16, 4), "Plaster"); model("WallCore", n)

n = Node("Side"); r_ = random.Random(1)         # crew corridor: gloss paint below, bare blocks above, pipes along the top
n.box((0, W - 0.005, 2.5), (2, 0.01, 2.5), "BreezeB")
for k in range(10):
    x = -1.0 if k % 2 == 0 else -1.25
    while x < 1:
        a, b = max(x, -1), min(x + 0.5, 1)
        n.box(((a + b) / 2, W - 0.015, 1.375 + k * 0.25), (b - a - 0.02, 0.022 + 0.006 * r_.random(), 0.23), "Breeze" if r_.random() < 0.7 else "BreezeB")
        x += 0.5
n.box((0, W - 0.02, 0.63), (2, 0.04, 1.24), "Oxblood").box((0, W - 0.025, 1.27), (2, 0.05, 0.05), "Cream").box((0, W - 0.03, 0.08), (2, 0.06, 0.16), "Soot")
n.box((0, W - 0.05, 3.87), (2, 0.1, 0.24), "Soot")
n.cyl((0, W - 0.09, 3.5), 0.045, 0.045, 2, "Steel", 6, rot=(0, 90, 0)).cyl((0, W - 0.09, 3.36), 0.03, 0.03, 2, "Rust", 6, rot=(0, 90, 0))
n.box((0.6, W - 0.07, 3.44), (0.06, 0.1, 0.34), "Soot"); model("Side_Crew", n)

n = Node("Side")                                # loading bay: ribbed metal and a kick plate in warning colours
n.box((0, W - 0.01, 2), (2, 0.02, 4), "Plaster")
for k in range(5): n.box((-0.8 + k * 0.4, W - 0.03, 2.1), (0.34, 0.04, 2.7), "Rust" if k == 3 else "Steel", bevel=0.015)
for k in range(8): n.box((-0.875 + k * 0.25, W - 0.04, 0.36), (0.125, 0.05, 0.36), "Hazard" if k % 2 else "Soot")
n.box((0, W - 0.04, 0.09), (2, 0.08, 0.18), "Soot").box((0, W - 0.04, 3.5), (2, 0.07, 0.1), "Hazard").box((0, W - 0.05, 3.85), (2, 0.1, 0.3), "Soot")
model("Side_Dock", n)

n = Node("Side")                                # dressing rooms and suite: padded velvet under a pale wall
n.box((0, W - 0.01, 3.0), (2, 0.02, 2), "Cream").box((0, W - 0.01, 1), (2, 0.02, 2), "Plum")
for k in range(8): n.box((-0.875 + k * 0.25, W - 0.045, 1.12), (0.235, 0.075, 1.75), "Velvet", bevel=0.032)
n.box((0, W - 0.05, 2.04), (2, 0.1, 0.06), "Rosegold").box((0, W - 0.05, 0.1), (2, 0.09, 0.2), "Rosegold").box((0, W - 0.015, 2.11), (2, 0.02, 0.02), "NWarm")
n.box((0, W - 0.03, 2.95), (1.5, 0.02, 1.2), "Pearl").box((0, W - 0.05, 3.86), (2, 0.1, 0.28), "Pearl").box((0, W - 0.1, 3.72), (2, 0.04, 0.03), "Rosegold")
model("Side_Lounge", n)

n = Node("Side")                                # rehearsal hall and booth: wood below, sound foam above
n.box((0, W - 0.01, 2), (2, 0.02, 4), "Soot")
for k in range(13): n.box((-0.923 + k * 0.1538, W - 0.035, 0.82), (0.11, 0.05, 1.5), "Plank" if k % 3 else "PlankB")
n.box((0, W - 0.05, 1.62), (2, 0.09, 0.06), "Walnut").box((0, W - 0.04, 0.06), (2, 0.07, 0.12), "Walnut").box((0, W - 0.06, 3.88), (2, 0.12, 0.24), "Walnut")
for i in range(6):
    for k in range(6):
        m_ = "Foam" if (i + k) % 2 else "Plum"; x, z = -0.833 + i * 0.333, 1.86 + k * 0.318
        n.box((x, W - 0.04, z), (0.325, 0.05, 0.31), m_).box((x, W - 0.085, z), (0.2, 0.05, 0.18), m_)
model("Side_Sound", n)

n = Node("Side")                                # catering: tiles and a cheerful stripe
n.box((0, W - 0.01, 2), (2, 0.02, 4), "Cream")
for i in range(8):
    for k in range(6): n.box((-0.875 + i * 0.25, W - 0.025, 0.31 + k * 0.25), (0.235, 0.02, 0.235), "Teal" if (i + k) % 5 else "Pearl")
n.box((0, W - 0.04, 1.73), (2, 0.07, 0.07), "Rosegold").box((0, W - 0.03, 0.08), (2, 0.06, 0.16), "Walnut").box((0, W - 0.05, 3.86), (2, 0.1, 0.28), "Teal").box((0, W - 0.025, 2.1), (2, 0.02, 0.1), "ShirtC")
model("Side_Cafe", n)

n = Node("Side")                                # security office: hard, grey, one red line
n.box((0, W - 0.01, 2), (2, 0.02, 4), "BreezeB")
for s in (-1, 1):
    n.box((s * 0.5, W - 0.03, 1.35), (0.95, 0.04, 2.3), "Steel", bevel=0.015).box((s * 0.5, W - 0.03, 3.1), (0.95, 0.04, 1.0), "Plaster", bevel=0.015)
    for z in (0.35, 2.35):
        for q in (-0.4, 0.4): n.cyl((s * 0.5 + q, W - 0.055, z), 0.02, 0.02, 0.02, "Soot", 6, rot=(90, 0, 0))
n.box((0, W - 0.04, 2.55), (2, 0.05, 0.05), "NRed").box((0, W - 0.04, 0.09), (2, 0.07, 0.18), "Soot").box((0, W - 0.05, 3.86), (2, 0.1, 0.28), "Soot"); model("Side_Guard", n)

n = Node("Side")                                # the arena itself: dark fins with tubes of light between them
n.box((0, W - 0.01, 2), (2, 0.02, 4), "Plum")
for k in range(5): n.box((-0.8 + k * 0.4, W - 0.06, 2.0), (0.1, 0.1, 3.9), "Soot")
for x, z, h, m_ in ((-0.6, 1.5, 2.2, "NPink"), (-0.2, 2.2, 2.6, "NViolet"), (0.2, 1.2, 1.5, "NPink"), (0.6, 2.5, 1.8, "NViolet")): n.box((x, W - 0.03, z), (0.035, 0.03, h), m_)
n.box((0, W - 0.065, 0.1), (2, 0.13, 0.2), "Soot").box((0, W - 0.065, 3.9), (2, 0.13, 0.2), "Rosegold"); model("Side_Arena", n)

n = Node("Side")                                # the bar: walnut, rose gold and warm light from behind
n.box((0, W - 0.01, 2), (2, 0.02, 4), "Walnut").box((0, W - 0.02, 2.02), (2, 0.015, 0.04), "NWarm")
for k in range(6): n.box((-0.833 + k * 0.333, W - 0.055, 1.0), (0.26, 0.08, 1.8), "PlankB", bevel=0.02).box((-0.833 + k * 0.333, W - 0.05, 3.0), (0.03, 0.08, 1.7), "Rosegold")
n.box((0, W - 0.06, 1.95), (2, 0.11, 0.05), "Rosegold").box((0, W - 0.05, 0.06), (2, 0.09, 0.12), "Rosegold").box((0, W - 0.05, 3.9), (2, 0.1, 0.2), "Walnut"); model("Side_Bar", n)

# --------------------------------------------------------------- floors, ceilings, lamps
def floor(name, *boxes):
    n = Node("Floor"); n.box((0, 0, -0.07), (2, 2, 0.08), "Soot")
    for at, size, m_ in boxes: n.box(at, size, m_)
    model("Floor_" + name, n)
floor("Screed", ((0, 0, -0.015), (2, 2, 0.03), "Screed"), ((0.99, 0, -0.0135), (0.02, 2, 0.03), "Soot"))
floor("Plank", *[((-0.875 + k * 0.25, y, -0.015), (0.24, 0.99, 0.03), "Plank" if (k * 2 + i * 3) % 5 > 1 else "PlankB") for k in range(8) for i, y in enumerate((-0.5, 0.5))])
floor("Walnut", *[((-0.833 + k * 0.333, y, -0.015), (0.32, 0.99, 0.03), "Walnut" if (k + i) % 3 else "PlankB") for k in range(6) for i, y in enumerate((-0.5, 0.5))])
floor("Carpet", ((0, 0, -0.015), (2, 2, 0.03), "Carpet"), *[((x, y, -0.0135), (0.16, 0.16, 0.03), "Velvet") for x in (-0.5, 0.5) for y in (-0.5, 0.5)], *[((x, y, -0.0135), (0.07, 0.07, 0.03), "Rosegold") for x in (-0.96, 0) for y in (-0.96, 0)])
floor("Check", *[((-0.75 + i * 0.5, -0.75 + k * 0.5, -0.015), (0.49, 0.49, 0.03), "Cream" if (i + k) % 2 else "Teal") for i in range(4) for k in range(4)])
floor("Arena", *[((s * 0.5, t * 0.5, -0.015), (0.985, 0.985, 0.03), "Plum" if s == t else "Soot") for s in (-1, 1) for t in (-1, 1)], *[((s * 0.5, t * 0.5, -0.013), (0.05, 0.05, 0.03), "NPink" if s == t else "NViolet") for s in (-1, 1) for t in (-1, 1)])

n = Node("Ceil"); n.box((0, 0, 0.05), (2, 2, 0.1), "Soot")                                    # open: a beam, a duct, pipes and cables
n.box((0, 0.7, -0.11), (2, 0.07, 0.2), "Rust").box((0, 0.7, -0.22), (2, 0.16, 0.02), "Rust").box((-0.45, 0, -0.2), (0.42, 2, 0.26), "Steel").box((-0.45, -0.96, -0.2), (0.46, 0.05, 0.3), "Soot")
n.cyl((0.35, 0, -0.1), 0.05, 0.05, 2, "Oxblood", 6, rot=(90, 0, 0)).cyl((0.5, 0, -0.08), 0.03, 0.03, 2, "Hazard", 6, rot=(90, 0, 0)).box((0.78, 0, -0.07), (0.22, 2, 0.03), "Soot"); model("Ceil_Open", n)
def turned(n, off, z, size, m_):                # the same strip along all four sides
    for a in (0, 90, 180, 270):
        v_ = Vector((0, -off, 0)); v_.rotate(Euler((0, 0, math.radians(a)))); n.box((v_.x, v_.y, z), size, m_, rot=(0, 0, a))
n = Node("Ceil"); n.box((0, 0, 0.05), (2, 2, 0.1), "Pearl"); turned(n, 0.93, -0.05, (2, 0.14, 0.1), "Plum"); turned(n, 0.85, -0.02, (1.7, 0.02, 0.05), "Rosegold"); model("Ceil_Fine", n)

# the light itself must be the last material: Room switches that one off when the power is cut
n = Node("Lamp"); n.cyl((0, 0, -0.2), 0.012, 0.012, 0.4, "Soot", 5).cyl((0, 0, -0.45), 0.24, 0.06, 0.16, "Oxblood", 8)
for k in range(6):
    a = k / 6 * math.tau; n.box((math.cos(a) * 0.15, math.sin(a) * 0.15, -0.63), (0.012, 0.012, 0.22), "Soot")
n.cyl((0, 0, -0.74), 0.16, 0.16, 0.012, "Soot", 8).ball((0, 0, -0.6), 0.09, "NWarm"); model("Lamp_Cage", n)

def ring(n, at, R, w, h, m_, seg=24, flat=True):
    """A hoop of straight pieces: w wide, h thick. flat lies on the floor, otherwise it faces -Y."""
    L = 2 * math.pi * R / seg * 1.03
    for k in range(seg):
        a = math.tau * (k + 0.5) / seg; c, s = math.cos(a) * R, math.sin(a) * R
        if flat: n.box((at[0] + c, at[1] + s, at[2]), (w, L, h), m_, rot=(0, 0, math.degrees(a)))
        else: n.box((at[0] + c, at[1], at[2] + s), (w, h, L), m_, rot=(0, -math.degrees(a), 0))
n = Node("Lamp"); ring(n, (0, 0, -0.5), 0.62, 0.1, 0.07, "Rosegold", 16)
for k in range(3):
    a = k / 3 * math.tau; n.cyl((math.cos(a) * 0.62, math.sin(a) * 0.62, -0.24), 0.006, 0.006, 0.5, "Soot", 4)
ring(n, (0, 0, -0.545), 0.62, 0.065, 0.03, "NWarm", 16); model("Lamp_Halo", n)

# --------------------------------------------------------------- backstage
def case(n, x, y, z, w, d, h, m_="Soot"):
    """A flight case: black board, steel corners, a rail round the lid."""
    n.box((x, y, z + h / 2), (w - 0.03, d - 0.03, h - 0.03), m_)
    for sx in (-1, 1):
        for sy in (-1, 1): n.box((x + sx * (w / 2 - 0.025), y + sy * (d / 2 - 0.025), z + h / 2), (0.05, 0.05, h), "Steel")
    for zz in (z + 0.025, z + h * 0.72, z + h - 0.025):
        for s in (-1, 1): n.box((x, y + s * (d / 2 - 0.012), zz), (w, 0.024, 0.045), "Steel").box((x + s * (w / 2 - 0.012), y, zz), (0.024, d, 0.045), "Steel")
    for s in (-1, 1): n.box((x, y + s * (d / 2 + 0.002), z + h * 0.42), (0.2, 0.02, 0.14), "Steel")
def wheels(n, w, d):
    for sx in (-1, 1):
        for sy in (-1, 1): n.cyl((sx * (w / 2 - 0.12), sy * (d / 2 - 0.12), 0.06), 0.06, 0.06, 0.05, "Oxblood", 8, rot=(0, 90, 0))
n = Node("Case"); wheels(n, 1.1, 1.1); case(n, 0, 0, 0.12, 1.1, 1.1, 0.98)
n.box((-0.22, -0.552, 0.6), (0.34, 0.01, 0.2), "ShirtA", rot=(0, 8, 0)).box((0.3, -0.552, 0.42), (0.2, 0.01, 0.2), "ShirtC", rot=(0, -12, 0)).box((0.552, 0.1, 0.55), (0.01, 0.5, 0.16), "Cream").box((-0.552, -0.1, 0.5), (0.01, 0.4, 0.2), "Teal"); model("FlightCase", n)
n = Node("Case"); wheels(n, 1.1, 1.1); case(n, 0, 0, 0.12, 1.1, 1.1, 0.6, "Plum"); case(n, 0.06, -0.03, 0.73, 0.9, 0.8, 0.5)
n.box((-0.2, -0.452, 0.95), (0.26, 0.01, 0.16), "Teal", rot=(0, -9, 0)).ball((-0.1, 0.1, 1.26), 0.1, "Pearl", (1.4, 1, 0.5)).box((0.25, 0, 1.25), (0.3, 0.2, 0.05), "ShirtC", rot=(0, 0, 20)); model("CaseStack", n)
n = Node("Case"); wheels(n, 1.8, 0.6); case(n, 0, 0, 0.12, 1.8, 0.6, 0.7)
for x in (-0.5, 0, 0.5): n.tube([(x - 0.15, -0.1, 0.84), (x, 0.12, 0.86), (x + 0.15, -0.08, 0.84), (x + 0.02, -0.2, 0.85), (x - 0.14, -0.1, 0.84)], 0.018, "Soot", 5)
n.box((0.4, -0.302, 0.45), (0.5, 0.01, 0.18), "Blossom"); model("CaseLong", n)
n = Node("Rack"); wheels(n, 0.8, 0.9); n.box((0, 0.02, 1.15), (0.8, 0.86, 2.06), "Soot", bevel=0.02)
for s in (-1, 1): n.box((s * 0.38, -0.42, 1.15), (0.04, 0.04, 2.06), "Steel")
for k in range(7):
    z = 0.34 + k * 0.26; n.box((0, -0.425, z), (0.68, 0.02, 0.23), ("Foam", "Steel", "Plum")[k % 3])
    for i in range(5): n.cyl((-0.25 + i * 0.1, -0.445, z + 0.02), 0.02, 0.02, 0.03, "Cream", 6, rot=(90, 0, 0))
    n.box((0.25, -0.44, z), (0.1, 0.01, 0.04), ("NWarm", "NPink", "NGreen")[k % 3])
model("AmpRack", n)

n = Node("Rail"); r_ = random.Random(4)         # stage costumes on wheels
for s in (-1, 1): n.cyl((s * 0.85, 0, 0.95), 0.022, 0.022, 1.75, "Steel", 6).box((s * 0.85, 0, 0.08), (0.05, 0.56, 0.05), "Steel")
n.cyl((0, 0, 1.8), 0.022, 0.022, 1.76, "Steel", 6, rot=(0, 90, 0)).box((0, 0, 0.1), (1.7, 0.05, 0.05), "Steel")
for k in range(13):
    x = -0.75 + k * 0.125; m_ = ("ShirtA", "Pearl", "ShirtD", "Blossom", "Teal", "Rosegold", "Crimson", "Soot", "ShirtC")[(k * 4) % 9]; h = r_.choice((0.75, 0.95, 1.3))
    n.box((x, 0, 1.7 - h / 2), (0.07, 0.42 + 0.08 * r_.random(), h), m_, top=(0.8, 0.75), rot=(0, 0, r_.uniform(-8, 8)))
    if k % 4 == 1: n.box((x, -0.02, 1.35), (0.085, 0.4, 0.03), "NPink")
model("CostumeRail", n)

n = Node("Vanity"); n.box((0, 0, 0.74), (1.6, 0.8, 0.06), "Pearl", bevel=0.015).box((0, 0.1, 0.56), (1.5, 0.55, 0.28), "Velvet", bevel=0.02)
for x in (-0.7, 0.7): n.box((x, 0, 0.36), (0.07, 0.7, 0.72), "Rosegold")
n.box((0, 0.34, 1.42), (1.5, 0.06, 1.2), "Pearl", bevel=0.02).box((0, 0.3, 1.42), (1.16, 0.02, 0.88), "Mirror")
for k in range(6):
    for s in (-1, 1): n.ball((s * 0.66, 0.29, 0.98 + k * 0.176), 0.042, "NWarm")
for k in range(5): n.ball((-0.44 + k * 0.22, 0.29, 1.94), 0.042, "NWarm")
for x, y, r, h, m_ in ((-0.5, 0, 0.04, 0.16, "Blossom"), (-0.38, 0.08, 0.03, 0.22, "Rosegold"), (-0.28, -0.04, 0.045, 0.09, "Teal"), (0.5, 0.05, 0.05, 0.13, "ShirtD")): n.cyl((x, y, 0.77 + h / 2), r, r * 0.8, h, m_, 8)
n.box((0.22, -0.05, 0.8), (0.3, 0.2, 0.05), "Soot", rot=(0, 0, 12)); model("Vanity", n)

n = Node("Buffet"); n.box((0, 0, 0.45), (2.0, 0.9, 0.9), "Cream", top=(0.98, 0.96)).box((0, 0, 0.91), (2.04, 0.94, 0.03), "Pearl").box((0, -0.452, 0.82), (2.0, 0.02, 0.12), "ShirtA")
for x, m_ in ((-0.72, "ShirtC"), (-0.3, "Plant")):
    n.cyl((x, 0.02, 0.97), 0.1, 0.2, 0.1, "Steel", 8)
    for k in range(5): n.ball((x + 0.09 * math.cos(k * 1.26), 0.02 + 0.09 * math.sin(k * 1.26), 1.05), 0.065, m_)
n.cyl((0.2, 0.1, 1.12), 0.13, 0.13, 0.38, "Steel", 10).cyl((0.2, 0.1, 1.34), 0.14, 0.05, 0.08, "Soot", 10).box((0.2, -0.05, 1.0), (0.05, 0.08, 0.05), "Soot").box((0.2, -0.032, 1.16), (0.06, 0.01, 0.03), "NRed")
for k in range(6): n.cyl((0.5 + 0.12 * (k % 3), -0.2 + 0.12 * (k // 3), 0.97), 0.035, 0.045, 0.1, "Pearl", 6)
n.box((0.72, 0.2, 1.0), (0.4, 0.3, 0.16), "Plank").box((-0.5, -0.28, 0.94), (0.5, 0.24, 0.03), "Walnut")
for k in range(6): n.box((-0.68 + k * 0.075, -0.28, 0.98), (0.05, 0.14, 0.05), "ShirtC" if k % 2 else "Rust")
model("Buffet", n)

n = Node("Amp"); n.box((0, 0, 0.55), (1.0, 0.5, 1.1), "Soot", bevel=0.03).box((0, -0.255, 0.45), (0.9, 0.02, 0.8), "Foam").box((0, 0, 1.28), (1.0, 0.42, 0.32), "Soot", bevel=0.03).box((0, -0.215, 1.28), (0.9, 0.02, 0.2), "Rosegold")
for x in (-0.22, 0.22):
    for z in (0.26, 0.66): n.cyl((x, -0.27, z), 0.18, 0.14, 0.03, "Plum", 12, rot=(90, 0, 0)).cyl((x, -0.285, z), 0.06, 0.05, 0.03, "Steel", 8, rot=(90, 0, 0))
for k in range(6): n.cyl((-0.35 + k * 0.1, -0.235, 1.3), 0.022, 0.022, 0.03, "Cream", 6, rot=(90, 0, 0))
n.box((0.36, -0.23, 1.3), (0.06, 0.01, 0.06), "NRed"); model("Amp", n)

n = Node("Drums"); n.box((0, 0, 0.06), (2.1, 1.7, 0.12), "Soot").cyl((0, -0.3, 0.42), 0.3, 0.3, 0.42, "ShirtA", 14, rot=(90, 0, 0)).cyl((0, -0.52, 0.42), 0.27, 0.27, 0.02, "Pearl", 14, rot=(90, 0, 0))
ring(n, (0, -0.535, 0.42), 0.17, 0.03, 0.02, "NPink", 14, False)
for x, y, z, r, h in ((-0.28, -0.3, 0.86, 0.15, 0.2), (0.28, -0.3, 0.86, 0.16, 0.2), (-0.5, 0.1, 0.62, 0.18, 0.14), (0.6, 0.12, 0.46, 0.22, 0.36)):
    n.cyl((x, y, z), r, r, h, "ShirtA", 12).cyl((x, y, z + h / 2 + 0.005), r * 0.96, r * 0.96, 0.01, "Pearl", 12).cyl((x, y, (z - h / 2 + 0.12) / 2), 0.015, 0.015, z - h / 2 - 0.12, "Steel", 5)
for x, y, z, r, t in ((-0.75, -0.3, 1.15, 0.24, 12), (0.75, -0.25, 1.2, 0.26, -12), (-0.82, 0.2, 0.88, 0.17, 0)): n.cyl((x, y, z), r, 0.02, 0.03, "Gold", 14, rot=(8, t, 0)).cyl((x, y, z / 2 + 0.05), 0.014, 0.014, z - 0.1, "Steel", 5)
n.cyl((0, 0.45, 0.52), 0.18, 0.18, 0.08, "Velvet", 10).cyl((0, 0.45, 0.3), 0.03, 0.03, 0.36, "Steel", 6); model("Drums", n)

n = Node("Keys")
for s in (-1, 1): n.box((0, 0, 0.45), (1.15, 0.04, 0.05), "Steel", rot=(0, s * 42, 0))
for z, w_, y in ((0.86, 1.5, 0), (1.1, 1.1, 0.14)):
    n.box((0, y, z), (w_, 0.36, 0.09), "Soot", bevel=0.015).box((0, y + 0.12, z + 0.05), (w_ * 0.9, 0.08, 0.01), "Plum").box((w_ * 0.3, y + 0.12, z + 0.058), (0.18, 0.05, 0.01), "NPink").box((0, y - 0.08, z + 0.048), (w_ * 0.92, 0.16, 0.012), "Pearl")
    for k in range(int(w_ * 14)):
        if k % 7 not in (2, 6): n.box((-w_ * 0.45 + k * w_ * 0.9 / int(w_ * 14) + 0.03, y - 0.05, z + 0.058), (0.02, 0.1, 0.015), "Soot")
n.cyl((0.95, 0, 0.75), 0.015, 0.015, 1.5, "Steel", 5).tube([(0.95, 0, 1.48), (0.8, -0.05, 1.6), (0.6, -0.12, 1.58)], 0.012, "Steel", 5).ball((0.57, -0.13, 1.57), 0.035, "Soot"); model("Keys", n)

n = Node("Guitars")                             # three on one stand
n.box((0, 0.05, 0.1), (1.5, 0.4, 0.05), "Steel").box((0, 0.2, 0.75), (1.5, 0.04, 0.05), "Steel")
for x in (-0.7, 0.7): n.box((x, 0.2, 0.42), (0.04, 0.04, 0.7), "Steel")
for x, m_ in ((-0.45, "ShirtA"), (0, "Teal"), (0.45, "Pearl")):
    t = (-12, 0, 0)
    n.box((x, 0, 0.3), (0.34, 0.06, 0.28), m_, top=(0.75, 1), bevel=0.02, rot=t).box((x, 0.05, 0.52), (0.28, 0.06, 0.2), m_, top=(0.6, 1), bevel=0.02, rot=t)
    n.box((x, 0.13, 0.92), (0.05, 0.03, 0.7), "Walnut", rot=t).box((x, 0.215, 1.31), (0.09, 0.03, 0.16), m_, rot=t).box((x, -0.01, 0.4), (0.16, 0.04, 0.05), "Soot", rot=t)
model("Guitars", n)

n = Node("Bus")                                 # the tour bus. Nose towards -Y like the cars
n.box((0, 0, 1.72), (2.5, 9.0, 2.6), "Pearl", top=(0.95, 0.985), bevel=0.14).box((0, 0, 0.52), (2.46, 8.8, 0.36), "Soot")
n.box((0, -4.46, 2.0), (2.1, 0.08, 1.4), "Soot", top=(0.94, 1)).box((0, -4.5, 2.95), (1.5, 0.04, 0.2), "NPink").box((0, -4.52, 0.75), (2.2, 0.1, 0.2), "Steel")
for s in (-1, 1):
    n.box((s * 0.85, -4.54, 0.95), (0.42, 0.04, 0.14), "NWhite").box((s * 0.9, 4.5, 1.0), (0.3, 0.04, 0.3), "NRed")
    n.box((s * 1.235, 0.3, 2.22), (0.06, 7.6, 0.9), "Soot").box((s * 1.262, 0.0, 1.5), (0.02, 8.6, 0.08), "NPink").box((s * 1.262, 0.0, 1.22), (0.02, 8.6, 0.3), "Velvet")
    for k in range(4): n.box((s * 1.27, -2.6 + k * 1.9, 2.22), (0.02, 0.06, 0.9), "Pearl")
    for y in (-3.0, 2.4, 3.4): n.cyl((s * 1.1, y, 0.5), 0.5, 0.5, 0.34, "Soot", 14, rot=(0, 90, 0)).cyl((s * 1.28, y, 0.5), 0.26, 0.22, 0.04, "Steel", 8, rot=(0, 90, 0))
    n.box((s * 1.42, -4.35, 2.3), (0.14, 0.1, 0.5), "Soot")
n.box((0, 1.0, 3.08), (1.6, 2.6, 0.16), "Steel", bevel=0.04); model("TourBus", n)

n = Node("Lorry")                               # the open back of a trailer, parked against the loading door
n.box((0, 0.2, 1.78), (3.2, 0.3, 3.56), "Soot").box((0, 0.03, 1.75), (2.7, 0.06, 2.7), "Walnut").box((0, -0.04, 3.2), (2.9, 0.14, 0.3), "Hazard")
for s in (-1, 1): n.box((s * 1.45, -0.04, 1.65), (0.2, 0.16, 3.3), "Hazard").box((s * 1.2, -0.12, 3.2), (0.2, 0.03, 0.12), "NRed")
n.box((0, -0.06, 0.45), (2.7, 0.1, 0.12), "Steel"); case(n, -0.7, -0.06, 0.5, 1.0, 0.14, 0.9); case(n, 0.5, -0.06, 0.5, 1.3, 0.14, 1.3, "Plum"); case(n, -0.65, -0.06, 1.42, 0.8, 0.14, 0.6, "Oxblood"); model("Lorry", n)

n = Node("Truss")                               # a standing lattice mast, the arena's pillar
for sx in (-1, 1):
    for sy in (-1, 1): n.cyl((sx * 0.22, sy * 0.22, 2), 0.035, 0.035, 4, "Steel", 6)
for k in range(8):
    z = 0.25 + k * 0.5; t = 45 if k % 2 else -45
    for s in (-1, 1): n.cyl((0, s * 0.22, z), 0.018, 0.018, 0.62, "Steel", 4, rot=(0, t, 0)).cyl((s * 0.22, 0, z), 0.018, 0.018, 0.62, "Steel", 4, rot=(t, 0, 0))
n.box((0, 0, 0.05), (0.8, 0.8, 0.1), "Soot").box((0, 0, 3.95), (0.8, 0.8, 0.1), "Soot").cyl((0, 0, 2), 0.06, 0.06, 3.7, "NPink", 6); model("TrussMast", n)
n = Node("Truss")                               # the same lying down, 2 m long
for sy in (-1, 1):
    for sz in (-1, 1): n.cyl((0, sy * 0.18, sz * 0.18), 0.028, 0.028, 2, "Steel", 6, rot=(0, 90, 0))
for k in range(5):
    x = -0.8 + k * 0.4; t = 45 if k % 2 else -45
    for s in (-1, 1): n.cyl((x, s * 0.18, 0), 0.015, 0.015, 0.52, "Steel", 4, rot=(0, t, 0)).cyl((x, 0, s * 0.18), 0.015, 0.015, 0.5, "Steel", 4, rot=(90, 0, t))
model("TrussBeam", n)

def halo_face(n, x, y, z, s):
    """Mirelle's sign: a head of blue hair under a pink ring."""
    ring(n, (x, y, z + 0.16 * s), 0.3 * s, 0.035 * s, 0.012, "NPink", 20, False)
    n.box((x, y, z + 0.12 * s), (0.24 * s, 0.012, 0.3 * s), "HairTip", top=(0.6, 1)).box((x, y, z - 0.16 * s), (0.36 * s, 0.012, 0.34 * s), "HairTip", top=(0.7, 1))
    n.box((x, y - 0.006, z + 0.07 * s), (0.14 * s, 0.012, 0.2 * s), "SkinPale", top=(1.1, 1)).box((x, y - 0.008, z - 0.22 * s), (0.2 * s, 0.012, 0.2 * s), "Pearl", top=(0.7, 1))
    for q in (-1, 1): n.box((x + q * 0.035 * s, y - 0.016, z + 0.09 * s), (0.035 * s, 0.006, 0.012 * s), "NViolet")
for key, back, bar in (("A", "Plum", "Blossom"), ("B", "Pearl", "ShirtA"), ("C", "Velvet", "ShirtC")):
    n = Node("Poster"); n.box((0, 0, 0), (1.02, 0.02, 1.5), "Soot").box((0, -0.008, 0), (0.94, 0.012, 1.42), back); halo_face(n, 0, -0.018, 0.14, 1.15)
    n.box((0, -0.016, -0.46), (0.74, 0.012, 0.1), bar).box((0, -0.016, -0.6), (0.5, 0.012, 0.04), bar); model("Poster" + key, n)
n = Node("Banner"); n.box((0, 0, 0), (1.5, 0.03, 4.4), "Velvet").box((0, 0, 2.2), (1.7, 0.08, 0.08), "Rosegold").box((0, 0, -2.2), (1.5, 0.05, 0.06), "Rosegold"); halo_face(n, 0, -0.02, 0.6, 1.9); model("Banner", n)
n = Node("Cable")                               # cables taped across a floor
for k, m_ in enumerate(("Soot", "Oxblood", "Soot")): n.tube([(-1, -0.06 + k * 0.06, 0.015), (-0.3, -0.02 + k * 0.05, 0.015), (0.3, -0.1 + k * 0.06, 0.015), (1, -0.06 + k * 0.06, 0.015)], 0.016, m_, 5)
for x in (-0.6, 0.55): n.box((x, 0, 0.026), (0.1, 0.34, 0.012), "ShirtC")
model("Cable", n)
n = Node("Blooms"); r_ = random.Random(2); n.box((0, 0, 0.36), (1.8, 0.6, 0.72), "Pearl", bevel=0.03).box((0, 0, 0.7), (1.84, 0.64, 0.05), "Rosegold").box((0, 0, 0.06), (1.84, 0.64, 0.03), "NPink")
for k in range(16): n.ball((-0.8 + k * 0.107, r_.uniform(-0.18, 0.18), 0.86 + r_.uniform(0, 0.24)), r_.uniform(0.08, 0.14), ("Blossom", "Pearl", "Plant", "ShirtA")[k % 4])
model("Blooms", n)
n = Node("Bouquet"); n.cyl((0, 0, 0.35), 0.2, 0.26, 0.7, "Rosegold", 8)
for k in range(11):
    a = k * 2.4; r = 0.05 + 0.026 * k; n.ball((math.cos(a) * r, math.sin(a) * r, 1.02 - r * 0.6), 0.11, ("Blossom", "Pearl", "ShirtA", "Plant")[k % 4])
model("Bouquet", n)

# --------------------------------------------------------------- the show
n = Node("Desk")                                # the mixing desk in the control booth, 5 m wide. The crew sits on its -Y side
n.box((0, 0, 0.42), (4.9, 0.6, 0.84), "Walnut", bevel=0.02).box((0, 0, 0.88), (5.0, 0.74, 0.1), "Soot", rot=(5, 0, 0))
for i in range(38):
    x = -2.35 + i * 0.127
    if i in (12, 13, 25, 26): continue
    for k in range(3): n.cyl((x, 0.05 + k * 0.1, 0.945 + k * 0.009), 0.016, 0.014, 0.03, ("ShirtA", "Teal", "Cream")[(i // 6 + k) % 3], 5)
    n.box((x, -0.18, 0.92), (0.012, 0.22, 0.01), "Steel").box((x, -0.24 + 0.12 * ((i * 7) % 5) / 5, 0.93), (0.05, 0.03, 0.02), "Pearl")
for x in (-0.72, 0.95): n.box((x, 0.3, 1.22), (0.95, 0.05, 0.5), "Soot", bevel=0.01).box((x, 0.27, 1.22), (0.87, 0.02, 0.42), "NScreen")
n.box((0, 0.375, 0.9), (5.0, 0.02, 0.03), "NPink"); model("MixDesk", n)

n = Node("Lip"); n.box((0, 0, 0.3), (2.1, 0.04, 0.6), "Soot").box((0, -0.03, 0.585), (2.1, 0.06, 0.035), "NPink")      # the front of the stage
for i in range(12):
    x = -0.9625 + i * 0.175; n.box((x, -0.025, 0.14), (0.1, 0.02, 0.1), "NViolet").box((x, -0.025, 0.3), (0.1, 0.02, 0.1), "Plum").box((x, -0.025, 0.45), (0.1, 0.02, 0.1), "NPink" if i % 3 == 0 else "Plum")
model("StageLip", n)

n = Node("Halo"); ring(n, (0, 0, 0), 2.9, 0.34, 0.22, "Rosegold", 40, False); ring(n, (0, -0.12, 0), 2.9, 0.16, 0.06, "NPink", 40, False); ring(n, (0, -0.05, 0), 2.52, 0.05, 0.05, "NWarm", 40, False)
for k in range(24):                             # rays, long and short
    a = math.tau * (k + 0.5) / 24; L = 0.85 if k % 2 else 0.45; c, s = math.cos(a), math.sin(a); r = 3.15 + L / 2
    n.box((c * r, 0, s * r), (L, 0.08, 0.09), "Rosegold", rot=(0, -math.degrees(a), 0)).box((c * r, -0.05, s * r), (L * 0.8, 0.02, 0.035), "NWarm", rot=(0, -math.degrees(a), 0))
model("StageHalo", n)

n = Node("Ring"); ring(n, (0, 0, 0), 8, 0.5, 0.4, "Soot", 56); ring(n, (0, 0, -0.22), 8, 0.3, 0.05, "NPink", 56); ring(n, (0, 0, 0), 7.5, 0.06, 0.2, "NViolet", 56); ring(n, (0, 0, 0.2), 8, 0.6, 0.06, "Rosegold", 56); model("SkyHalo", n)

n = Node("Array"); z = y = 0.0                  # a hanging column of speakers that curves towards the crowd
for k in range(9):
    t = k * k * 0.42; a = math.radians(t)
    n.box((0, y, z), (1.1, 0.6, 0.27), "Soot", rot=(t, 0, 0), bevel=0.015).box((0, y - math.cos(a) * 0.31, z - math.sin(a) * 0.31), (0.98, 0.02, 0.19), "Foam", rot=(t, 0, 0))
    z -= 0.29 * math.cos(a); y += 0.29 * math.sin(a)
n.box((0, 0, 0.2), (1.2, 0.5, 0.08), "Steel"); model("LineArray", n)

n = Node("Head"); n.box((0, 0, 0.14), (0.34, 0.3, 0.12), "Soot", bevel=0.02)                   # a lamp that turns: points straight down until LightShow aims it
for s in (-1, 1): n.box((s * 0.17, 0, -0.02), (0.05, 0.14, 0.34), "Soot")
n.cyl((0, 0, -0.12), 0.13, 0.15, 0.34, "Soot", 10).cyl((0, 0, -0.30), 0.13, 0.13, 0.02, "NWhite", 10); model("MovingHead", n)

n = Node("Beam"); seg = 14; n._slot("NWhite")   # a cone of light, straight down, 1 m long, open at both ends. The shader fades it
up = [n.bm.verts.new((0.06 * math.cos(math.tau * i / seg), 0.06 * math.sin(math.tau * i / seg), 0)) for i in range(seg)]
dn = [n.bm.verts.new((0.5 * math.cos(math.tau * i / seg), 0.5 * math.sin(math.tau * i / seg), -1)) for i in range(seg)]
for i in range(seg): n.bm.faces.new((up[i], up[(i + 1) % seg], dn[(i + 1) % seg], dn[i]))
model("LightBeam", n)

n = Node("Tier"); n.box((0, 0, 0.35), (2, 1.9, 0.7), "Plum").box((0, -0.93, 0.66), (2, 0.06, 0.05), "NViolet")          # one step of the stands
for x in (-0.5, 0.5): n.box((x, 0.35, 0.92), (0.7, 0.5, 0.08), "Velvet").box((x, 0.62, 1.2), (0.7, 0.08, 0.55), "Velvet")
model("Stand", n)

# --------------------------------------------------------------- the audience
def person(name, skin, top, legs, hair, cut, pose, glow):
    """Seen by the hundred, so one mesh and as few faces as a person can do with."""
    n = Node("Person")
    for s in (-1, 1): n.tube([(s * 0.078, 0.004, 0.93), (s * 0.100, -0.02, 0.52), (s * 0.108, 0.02, 0.08)], 0.066, legs, 6).box((s * 0.11, -0.04, 0.05), (0.1, 0.27, 0.1), "Pearl" if top != "ShirtC" else "Soot", top=(0.9, 0.7), shift=(0, 0.03))
    n.loft(Prof([(0.86, 0, 0, 0.178, 0.130), (1.02, 0, 0, 0.150, 0.105), (1.26, 0, -0.005, 0.185, 0.12), (1.42, 0, 0.005, 0.165, 0.095), (1.48, 0, 0.005, 0.06, 0.055)], 2.4, 8), top)
    n.box((0, -0.122, 1.27), (0.2, 0.012, 0.035), glow if cut == "bald" else "Cream").tube([(0, 0.005, 1.46), (0, -0.005, 1.56)], 0.048, skin, 6)
    n.loft(Prof([(1.515, 0, -0.030, 0.038, 0.050), (1.57, 0, -0.018, 0.066, 0.078), (1.67, 0, -0.008, 0.076, 0.092), (1.745, 0, 0, 0.068, 0.082), (1.785, 0, 0.004, 0.03, 0.04)], 2.2, 8), skin)
    for s in (-1, 1): n.box((s * 0.03, -0.098, 1.655), (0.026, 0.012, 0.014), "Soot").box((s * 0.078, -0.02, 1.665), (0.012, 0.045, 0.016), glow)     # everybody here has an implant
    if cut != "bald": n.loft(Prof([(1.665, 0, 0.030, 0.084, 0.084), (1.725, 0, 0.012, 0.084, 0.098), (1.785, 0, 0.008, 0.06, 0.07), (1.81, 0, 0.01, 0.02, 0.025)], 2.2, 8), hair)
    if cut == "bob": n.box((0, 0.045, 1.60), (0.18, 0.10, 0.2), hair, top=(0.9, 1))
    if cut == "long": n.box((0, 0.062, 1.46), (0.21, 0.07, 0.48), hair, top=(0.75, 1.1))
    if cut == "bun":
        for s in (-1, 1): n.ball((s * 0.07, 0.02, 1.82), 0.045, hair)
    if cut == "hawk": n.box((0, 0.02, 1.84), (0.03, 0.2, 0.13), glow, top=(1, 0.8))
    if cut == "cap": n.box((0, -0.11, 1.735), (0.13, 0.1, 0.015), hair)
    def arm(s, *pts): n.tube([(s * 0.185, 0.005, 1.40), *pts], 0.046, top if cut in ("cap", "bob", "bald") else skin, 6); n.ball(pts[-1], 0.05, skin)
    if pose == "up":
        for s in (-1, 1): arm(s, (s * 0.33, -0.05, 1.60), (s * 0.27, -0.10, 1.95))
    if pose == "phone":
        arm(1, (0.27, -0.16, 1.45), (0.13, -0.28, 1.76)); n.box((0.12, -0.30, 1.86), (0.09, 0.014, 0.17), "Soot").box((0.12, -0.290, 1.86), (0.08, 0.008, 0.155), "NScreen"); arm(-1, (-0.26, 0.02, 1.16), (-0.22, -0.10, 0.94))
    if pose == "stick":
        arm(1, (0.31, -0.06, 1.62), (0.30, -0.12, 1.95)); n.cyl((0.30, -0.12, 2.12), 0.018, 0.018, 0.34, glow, 5, rot=(0, 10, 0)); arm(-1, (-0.27, -0.02, 1.17), (-0.18, -0.2, 1.12))
    if pose == "clap":
        for s in (-1, 1): arm(s, (s * 0.25, -0.12, 1.22), (s * 0.03, -0.30, 1.36))
    if pose == "fist":
        arm(1, (0.30, -0.04, 1.63), (0.22, -0.06, 1.97)); arm(-1, (-0.27, 0.03, 1.17), (-0.25, -0.06, 0.95))
    model("Fan_" + name, n)
person("1", "SkinPale", "ShirtA", "Soot", "HairTip", "long", "up", "NPink")
person("2", "SkinDark", "ShirtB", "Cloth", "Hair", "cap", "phone", "NCyan")
person("3", "Skin", "ShirtC", "Plum", "Hair", "bob", "stick", "NPink")
person("4", "SkinDark", "Rosegold", "ShirtD", "HairPink", "bun", "up", "NViolet")
person("5", "SkinPale", "ShirtD", "Soot", "Hair", "hawk", "fist", "NCyan")
person("6", "Skin", "Pearl", "Velvet", "HairPink", "long", "phone", "NPink")
person("7", "SkinDark", "Velvet", "Soot", "Hair", "bald", "clap", "NWarm")
person("8", "Skin", "Teal", "Soot", "HairWhite", "bob", "stick", "NViolet")

# --------------------------------------------------------------- signs
for key, text, size, m_ in (
    ("Encore", "THE LAST ENCORE", 0.5, "NWarm"), ("Halo", "HALO ARENA", 0.6, "NPink"), ("CrewPass", "CREW PASSES", 0.26, "NRed"), ("StageLift", "STAGE LIFT", 0.26, "NWarm"),
    ("Catering", "CATERING", 0.28, "NPink"), ("Stars", "DRESSING ROOMS", 0.24, "NWarm"), ("Rehearsal", "REHEARSAL", 0.26, "NPink"), ("Loading", "LOADING BAY", 0.26, "NWarm"),
    ("Storage", "STORAGE", 0.26, "NWarm"), ("Booth", "SHOW CONTROL", 0.26, "NGreen"), ("HoloRoom", "HOLOGRAM", 0.26, "NCyan"), ("HaloBar", "THE HALO BAR", 0.4, "NWarm"), ("Suite", "MIRELLE", 0.3, "NPink")):
    sign(key, text, size, m_)
sign("Mirelle", "MIRELLE", 1.5, "NPink", False)
