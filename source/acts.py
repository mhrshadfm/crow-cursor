"""What the crow gets up to when nobody touches the mouse: 22 little scenes besides worm hunting.
Each scene is a list of frames (pose or finished pose name, milliseconds, steps forward, height, turned round) on the reference grid:
ground at y = 40.2, resting beak tip at (0, 4.3), one unit = 0.55 px of a 32-px pointer. It starts and ends with him sitting at the same spot."""
import numpy as np
import crow_art as c
from crow_art import oval, bez, ink, tube, fill, INK, WHITE, GREEN, RED, BLUE, WOOD, STEEL, PANE, ROAD, SAND, GOLD, VIOLET

FLOOR = 40.2
BROWN, DARK, STONE, PINK, ORANGE = (np.array(v, float) for v in ((150, 96, 52), (86, 54, 34), (128, 134, 148), (244, 130, 164), (246, 146, 40)))
WATER, MIST, LEAF, TEA = (np.array(v, float) for v in ((92, 172, 236), (170, 182, 200), (70, 168, 84), (164, 88, 38)))
EMBER, FLAME = np.array([232, 84, 32.]), np.array([255, 140, 30.])
BOW = dict(lean=62, head=8, hip=(0, 2.4), reach=(-1, -2)); LIFT = dict(lean=44, head=10, hip=(0, 1.5))
def tip(**p): return c.ground(**{k: v for k, v in p.items() if k not in ('front', 'behind')})['tip']
def at(L, x, y): 
    d = np.array([x, y], float)
    return [dict(q, polys=[p + d for p in q['polys']]) if 'polys' in q else dict(q, strokes=[(p + d, w) for p, w in q['strokes']]) for q in L]
def turned(L, deg): return [dict(q, polys=[c.rot(p, deg, (0, 0)) for p in q['polys']]) if 'polys' in q else dict(q, strokes=[(c.rot(p, deg, (0, 0)), w) for p, w in q['strokes']]) for q in L]
def held(draw, **p):
    """Something in his beak: drawn behind it, so the beak closes over it."""
    t = tip(**p); return dict(p, behind=list(p.get('behind', ())) + at(draw, *t))

# ---------------------------------------------------------------- things
def letter_z(x, y, s): return tube([([(x - s, y - s), (x + s, y - s), (x - s, y + s), (x + s, y + s)], 1.7)], np.array([150, 190, 255.]))
def note(x, y, two=False):
    L = [fill(oval(x, y, 2.7, 2.2), VIOLET), tube([([(x + 2.2, y - .4), (x + 2.2, y - 9.0)] + ([(x + 8.4, y - 10.4), (x + 8.4, y - 1.6)] if two else [(x + 5.4, y - 6.4)]), 1.3)], VIOLET)]
    return L + ([fill(oval(x + 6.2, y - 1.0, 2.7, 2.2), VIOLET)] if two else [])
def sparkle(x, y, s): 
    p = [(np.cos(a) * (s if i % 2 == 0 else s * .32) + x, np.sin(a) * (s if i % 2 == 0 else s * .32) + y) for i, a in enumerate(np.arange(8) * np.pi / 4)]; return fill(p, np.array([255, 232, 130.]))
def nut(): return [fill(oval(0, 0, 4.9, 4.2), BROWN), ink([(bez((-4.6, 0), ((-2, 1.6), (2, 1.6), (4.6, 0))), .9), ([(-1.6, -2.6), (-1.0, -1.4)], .8), ([(1.6, -2.8), (1.6, -1.4)], .8)], DARK)]
def shell(m): return [fill(np.array([(-4.4, 0), (-3.8, 2.6), (-1.6, 4.0), (1.6, 4.0), (3.8, 2.6), (4.4, 0)]) * [m, 1] - [0, 2], BROWN), fill(oval(0, -1.6, 3.2, 1.1), SAND, flat=True)]
def kernel(): return [fill(oval(0, 0, 2.6, 2.1), SAND)]
def pebble(): return [fill(oval(0, 0, 2.7, 2.2), STONE)]
def jug(k, x=-12.5):
    """A tall glass jar, water rising with every pebble. k = pebbles inside."""
    body = bez((-4.6, -25), ((-4.6, -21), (-8.2, -19), (-8.2, -13)), ((-8.2, -2),), ((-8.2, 0), (-7, 0), (-6, 0)), ((6, 0),), ((7, 0), (8.2, 0), (8.2, -2)), ((8.2, -13),), ((8.2, -19), (4.6, -21), (4.6, -25)))
    top = -7.0 - 4.4 * k; w = 6.6 if top > -16 else 6.6 - (-16 - top) * .5; L = [fill(body, PANE, fade=.62), fill([(-6.8, -1.6), (6.8, -1.6), (6.8, max(top, -14)), (w, top), (-w, top), (-6.8, max(top, -14))], WATER, flat=True, fade=.86)]
    for i in range(k): L += at(pebble(), (-4.0, 1.0, 4.2, -1.4)[i], (-3.2, -2.9, -5.0, -6.6)[i])
    return at(L + [tube([([(-5.4, -25.4), (5.4, -25.4)], 1.5)], PANE)], x, FLOOR)
def stump(x=-11): return at([fill(bez((-7.6, 0), ((-6.6, -4), (-7, -10), (-6.4, -15)), ((6.4, -15),), ((7, -10), (6.6, -4), (7.6, 0))), BROWN), fill(oval(0, -15, 6.4, 2.0), SAND), fill(oval(1.6, -7.4, 2.9, 3.1), DARK, flat=True), ink([([(-4.0, -11), (-4.2, -4)], .9)], DARK)], x, FLOOR)
def stick(): return [tube([([(3.5, -2.5), (-9.5, 6.6)], 1.6)], WOOD)]
def grub(): return [tube([(bez((-1.6, -3.0), ((-4.4, -1.6), (-3.8, 2.6), (-.8, 3.0))), 3.0)], np.array([250, 236, 190.]))]
def coin(k=0): return [fill(oval(0, 0, (4.6, 2.6)[k], 4.6), GOLD), ink([(np.vstack([oval(0, 0, (2.7, 1.2)[k], 2.7)] * 1), .8)], np.array([206, 140, 20.]))]
def ball(turn): return turned([fill(oval(0, 0, 5.6, 5.6), RED), fill(bez((-5.4, -1.4), ((-2, .6), (2, .6), (5.4, -1.4)), ((5.4, 1.6),), ((2, 3.4), (-2, 3.4), (-5.4, 1.6))), WHITE, flat=True)], turn)
def paper(k):
    """An open newspaper; k = 1, 2: turning the page."""
    grey = np.array([150, 156, 170.]); L = [fill([(-9.5, -9.5), (0, -8), (9.5, -9.5), (9.5, 8), (0, 9.5), (-9.5, 8)], WHITE), ink([([(-7.4, -6.4), (-2.0, -5.6)], 2.0)], INK), ink([([(x0, y + s * 0), (x1, y + s)], 1.1) for y in (-2.4, .8, 4.0) for x0, x1, s in ((-7.4, -2.0, .7), (2.0, 7.4, -.7))], grey), fill([(2.0, -5.4), (7.4, -6.3), (7.4, -4.0), (2.0, -3.6)], ROAD, flat=True), ink([([(0, -8), (0, 9.5)], .8)], grey)]
    if k: x = (6.0, -5.0)[k - 1]; L.append(fill([(0, -8), (x, -12.5), (x, 5.0), (0, 9.5)], WHITE))
    return L
def mug(): return [tube([(bez((-3.6, -2.4), ((-8.0, -3.4), (-8.0, 3.4), (-3.6, 2.2))), 1.5)], ROAD), fill([(-4.2, -4.8), (4.2, -4.8), (3.7, 4.6), (-3.7, 4.6)], ROAD), fill(oval(0, -4.8, 4.2, 1.3), TEA)]
def steam(k): return [ink([(bez((x, 0), ((x + s, -3), (x - s, -6), (x, -9))), 2.0) for x, s in ((-2.4, 2.6 - 5.2 * k), (2.4, -2.6 + 5.2 * k))], np.array([236, 240, 248.]), soft=True, fade=.85)]
def flower(): return [fill(oval(3.9 * np.cos(a), 3.9 * np.sin(a), 2.9, 2.9), PINK) for a in np.arange(5) * 2 * np.pi / 5 - np.pi / 2] + [fill(oval(0, 0, 2.5, 2.5), GOLD, flat=True)]
def stalk(x, top, sway=0): return [tube([(bez((x, FLOOR), ((x + 1, FLOOR - 8), (x + sway - 1, top + 8), (x + sway, top))), 1.5)], LEAF), fill(bez((x + .4, 32), ((x + 3, 27), (x + 7, 27), (x + 8, 28)), ((x + 6, 32), (x + 3, 34), (x + .4, 32))), LEAF)]
def cloud(x=8, y=-13): return dict(polys=[oval(x + a, y + b, r, r * .9) for a, b, r in ((-9, 2, 5.4), (-2.4, -2.2, 7.0), (6, -1.0, 6.2), (11, 2.6, 4.8), (0, 3.2, 6.0))] + [np.array([(x - 10, y + 1), (x + 12, y + 1), (x + 12, y + 7.2), (x - 10, y + 7.2)], float)], col=np.array([196, 204, 218.]))
def rain(k, xs, lo): return ink([([(x, y), (x - 1, y + 3.6)], 2.2) for i, x in enumerate(xs) for y in [-4 + (k * 6 + i * 11) % 34] if y < lo(x)], WATER)
def umbrella(open_, x=12, y=-3):
    if open_ < 1: return [tube([([(x, y + 22), (x, y + 2)], 1.4)], WOOD), fill(np.array([(-1.6, 12), (-2.6, 4), (0, -3), (2.6, 4), (1.6, 12)]) * [1 + open_ * 2.2, 1] + [x, y], RED)]
    top = bez((-19, 6.5), ((-18, -5), (-8, -10.5), (0, -10.5)), ((8, -10.5), (18, -5), (19, 6.5)), ((16, 3.4), (12, 3.4), (9.6, 6.5)), ((7, 3.4), (3, 3.4), (0, 6.5)), ((-3, 3.4), (-7, 3.4), (-9.6, 6.5)), ((-12, 3.4), (-16, 3.4), (-19, 6.5)))
    return [tube([([(0 + x, 24 + y), (x, y - 11.6)], 1.4)], WOOD), fill(top + [x, y], RED), ink([(bez((s * 9.6 + x, 6.0 + y), ((s * 9 + x, -2 + y), (s * 5 + x, -8 + y), (x, -10 + y))), .8) for s in (-1, 1)], np.array([150, 26, 34.]))]
def nest(k, x=18):
    L = []; rnd = np.random.RandomState(4)
    if k: L.append(fill(bez((-6 - 3.2 * k, -2 - 2.2 * k), ((-5 - 3 * k, 1), (-6, 1.0), (0, 1.0)), ((6, 1.0), (5 + 3 * k, 1), (6 + 3.2 * k, -2 - 2.2 * k))), BROWN))
    for i in range(3 + 4 * k):
        w = 6 + 3.0 * k; a = rnd.uniform(-w, w * .4); y = rnd.uniform(-1.6 - 2.0 * k, .2); L.append(tube([([(a, y), (a + rnd.uniform(5, 9), y + rnd.uniform(-1.6, 1.6))], .9)], (WOOD, SAND)[i % 2]))
    return at(L, x, FLOOR - .4)
def butterfly(k, x, y):
    w = (1.0, .45)[k]; L = [fill(bez((0, 0), ((-1.5 * w, -6), (-7.5 * w, -7.5), (-7.6 * w, -2.8)), ((-7.4 * w, .4), (-3 * w, .8), (0, 0))), ORANGE), fill(bez((0, 0), ((1.5 * w, -6), (7.5 * w, -7.5), (7.6 * w, -2.8)), ((7.4 * w, .4), (3 * w, .8), (0, 0))), ORANGE), fill(oval(-2.9 * w, 2.0, 2.7 * w, 2.4), GOLD), fill(oval(2.9 * w, 2.0, 2.7 * w, 2.4), GOLD), ink([([(0, -2.4), (0, 3.6)], 1.5)], INK)]
    return at(L, x, y)
def cigarette(glow=0, length=1.0):
    """Held at the filter, pointing forward. glow: 0 not lit, 1 smouldering, 2 while he draws on it."""
    e = -3.0 - 5.4 * length; w = 2.2; L = [tube([([(1.0, 0), (e, 0)], w)], WHITE, thin=True), ink([([(1.0, 0), (-2.0, 0)], w)], ORANGE, thin=True)]
    return L + ([ink([([(e + .4, 0), (e - .2, 0)], (0, w, 2.8)[glow])], (EMBER, FLAME)[glow - 1], thin=True)] + ([ink([([(e, 0), (e - .2, 0)], 1.2)], np.array([255, 236, 150.]), thin=True)] if glow == 2 else []) if glow else [])
def smoke(*puffs):
    """Soft grey puffs (x, y, size), each with a darker rim so they show on white as well."""
    return [fill(oval(x, y, r + .9, r + .7), np.array([124, 133, 154.]), soft=True, flat=True, fade=.9) for x, y, r in puffs] + [fill(oval(x, y, r, r - .2), np.array([222, 226, 234.]), soft=True, flat=True, fade=.92) for x, y, r in puffs]
def wisp(k, x, y):
    s = 2.6 - 5.2 * k; p = bez((x, y), ((x + s, y - 3.4), (x - s, y - 7), (x, y - 10.4)), ((x + s * .8, y - 12.5), (x + s * .4, y - 14), (x + s * .2, y - 15)))
    return [ink([(p, 2.5)], np.array([124, 133, 154.]), soft=True, fade=.75), ink([(p, 1.2)], np.array([226, 230, 238.]), soft=True)]
def ring(x, y, r): return [ink([(np.vstack([oval(x, y, r, r * .62)] * 2), 2.7)], np.array([124, 133, 154.]), soft=True, fade=.9), ink([(np.vstack([oval(x, y, r, r * .62)] * 2), 1.4)], np.array([226, 230, 238.]), soft=True)]
def lighter(x, y, k):
    """k: 0 closed, 1 and 2 two flickers of the flame."""
    L = [fill([(x - 1.5, y - 1.6), (x + 1.5, y - 1.6), (x + 1.5, y + 3), (x - 1.5, y + 3)], RED, thin=True), fill([(x - 1.5, y - 3.0), (x + 1.5, y - 3.0), (x + 1.5, y - 1.6), (x - 1.5, y - 1.6)], STEEL, thin=True)]
    if not k: return L
    q = (0, .6, -.5)[k]; h = (0, 5.4, 4.5)[k]; flame = lambda m: bez((0, 0), ((-1.9 * m, -.8 * m), (-1.5 * m, -h * .55 * m), (q * m, -h * m)), ((1.6 * m, -h * .5 * m), (1.9 * m, -.8 * m), (0, 0)))
    return L + [fill(flame(1) + [x, y - 3.2], FLAME, flat=True, thin=True), fill(flame(.55) + [x, y - 3.3], np.array([255, 236, 150.]), flat=True, thin=True)]
def barbell(x, y): return [tube([([(x - 15, y), (x + 15, y)], 1.5)], STEEL)] + [fill([(x + s * a - b, y - h), (x + s * a + b, y - h), (x + s * a + b, y + h), (x + s * a - b, y + h)], col) for s in (-1, 1) for a, b, h, col in ((11, 1.5, 6.4, RED), (14.2, 1.2, 4.4, ROAD))]
def puddle(front, k=0): 
    p = oval(17, FLOOR - .6, 19 + k, 3.6); return [fill(p, WATER, fade=.9)] if not front else [fill(np.vstack([oval(17, FLOOR - .6, 19 + k, 3.6)[:21], [(17 - 19 - k, FLOOR - .6)]]), WATER, flat=True, fade=.88), ink([([(6, 41.4), (13, 41.9)], .9), ([(22, 40.6), (28, 40.4)], .9)], WHITE)]
def splash(k): return [fill(c.oval(x, y, 2.3, 2.7), WATER) for x, y in (((-6, 24), (-1, 15), (36, 12), (42, 24), (8, -4)), ((-10, 30), (-5, 20), (30, 3), (45, 17), (17, -6)))[k]]

# ---------------------------------------------------------------- scenes
SIT, BLINK = 'sit', 'blink'
def scenes():
    S = {}
    def scene(key, label, *frames): S[key] = (label, list(frames))
    n = lambda **p: dict(p)

    a, b = n(back=True, head=38, reach=(2.4, 2.0)), n(back=True, head=50, reach=(2.6, 4.0))
    chest = [n(lean=8, head=56, reach=(-1.4, 1.0)), n(lean=9, head=68, reach=(-1.0, 2.2))]
    scene('preen', 'Cleans his feathers', (SIT, 250), (n(back=True, head=4), 260), *[(f, 120) for f in (a, b) * 4], (n(back=True, head=4), 200), (SIT, 160), *[(f, 120) for f in chest * 4], (SIT, 140), *[('puff%d' % (i % 2), 65) for i in range(8)], (SIT, 300))

    leg = lambda k: [tube([([(14.5, 28.5), (5.5, 25.0 - k), (8.2 + k, 13.6 - k * 1.2)], 2.8)] + [([(8.2 + k, 13.6 - k * 1.2), (8.2 + k + x, 13.6 - k * 1.2 + y)], 2.0) for x, y in ((-3.2, -2.6), (-.4, -4.0), (2.4, -3.2))])]
    itch = [n(legs=(0, 1), lean=6, head=26, reach=(-1, 1.6), hip=(.8, 1.2), blink=True, front=leg(k)) for k in (0, 1.7)]
    scene('scratch', 'Scratches his head', (SIT, 200), (n(legs=(0, 1), lean=3, head=10, behind=c.claw()), 160), *[(f, 75) for f in itch * 9], (n(legs=(0, 1), lean=3, head=10, behind=c.claw()), 140), (SIT, 160), (BLINK, 110), (SIT, 300))

    big = n(wings=1, wingturn=-14, lean=-10, head=-10, feet=((0, 0), (-8.5, 2.2)), hip=(0, -1.0))
    scene('stretch', 'Stretches his wings and yawns', (SIT, 200), (n(hip=(0, 2.6), lean=6), 260), (n(wings=.55, lean=-3), 110), (n(wings=.85, lean=-7, head=-6, feet=((0, 0), (-5, 1.4))), 110), (big, 620), (dict(big, jaw=34, head=-22, blink=True), 700), (dict(big, blink=True), 260), (n(wings=.55, lean=-3), 110), (SIT, 300), (BLINK, 110), (SIT, 250))

    doze = lambda y, z: n(back=True, head=46, reach=(3.4, 4.4), hip=(0, 7.4 + y), blink=True, bare=False, front=z)
    zs = [[], [letter_z(17, 1, 2.0)], [letter_z(20, -4, 2.5), letter_z(15, 3, 1.8)], [letter_z(24, -10, 3.0), letter_z(18, -2, 2.2)], [letter_z(21, -7, 2.7)]]
    scene('nap', 'Takes a nap', (SIT, 260), (n(blink=True, head=8), 420), (n(blink=True, head=18, hip=(0, 3)), 420), (SIT, 160), (n(blink=True, head=18, hip=(0, 4)), 420), *[(doze(.7 * (i % 2), zs[1 + i % 4]), 430) for i in range(14)], (n(head=-14, lean=-4), 160), (n(head=-14, lean=-4, blink=True), 110), (n(head=-14, lean=-4), 300), (SIT, 260))

    loud = lambda r: [tube([(np.array([(-4.5 + q * np.cos(t), .2 + q * np.sin(t)) for t in np.radians(np.linspace(160, 226, 8))]), 1.5) for q in rs], GOLD) for rs in ([(4.5,), (4.5, 9.5)][r],)]
    caw = [(n(lean=2, head=6, hip=(0, 1.4)), 110), (n(lean=14, head=-20, reach=(-2.4, -1.2), jaw=20, front=loud(0)), 90), (n(lean=17, head=-23, reach=(-3.2, -1.6), jaw=34, front=loud(1)), 210), (n(lean=10, head=-14, reach=(-1.4, -.6), jaw=10), 90)]
    scene('caw', 'Caws', (SIT, 200), *caw * 3, (SIT, 260), ('up', 380), (SIT, 200))

    def hops(way, count, start):
        out = []; x = start
        for _ in range(count):
            out.append(('crouch', 70, x, 0, way < 0))
            for u in (3, 6, 7, 6, 3): x += way * 1.3; out.append(('hop', 42, x, u, way < 0))
        return out + [('crouch', 80, x, 0, way < 0), (SIT, 260, x, 0, way < 0)]
    scene('hop', 'Hops about', (SIT, 200), *hops(1, 3, 0), ('blink', 110, 19.5, 0, True), *hops(-1, 5, 19.5), *hops(1, 2, -13), (SIT, 200))

    wet = lambda w, k, **p: n(hip=(0, 6.2), wings=w, front=puddle(True) + splash(k), behind=puddle(False), **p)
    pool = n(front=puddle(True), behind=puddle(False)); dip = n(lean=50, head=20, hip=(0, 6.0), front=puddle(True, 1), behind=puddle(False, 1))
    scene('bath', 'Takes a bath', (SIT, 200), (pool, 420), (dict(pool, hip=(0, 6.2)), 220), *[(dip, 170), (dict(dip, lean=36), 110)] * 2, *[(wet(1, 0, lean=8), 85), (wet(.6, 1, lean=14, head=10), 85)] * 7, (dict(pool, hip=(0, 6.2), blink=True), 260), *[(n(puff=i % 2, lean=(-5, 5)[i % 2], head=(6, -6)[i % 2], front=puddle(True) + splash(i % 2), behind=puddle(False)), 70) for i in range(8)], (pool, 260), *[('puff%d' % (i % 2), 65) for i in range(4)], (SIT, 300))

    t = tip(**BOW); spot = (t[0] - 4.6, FLOOR - 4.0); N = at(nut(), *spot)
    halves = at(shell(1), spot[0] - 6.5, FLOOR - 1.6) + at(shell(-1), spot[0] + 5.5, FLOOR - 1.6); core = at(kernel(), spot[0] + .5, FLOOR - 1.8)
    scene('nut', 'Cracks a walnut', (SIT, 200), (n(behind=N), 260), (n(head=15, behind=N), 340), *[(dict(LIFT, behind=N), 130), (dict(LIFT, lean=36, head=2, behind=N), 110), (dict(BOW, behind=N), 110)] * 4, (dict(LIFT, behind=halves + core, front=[sparkle(spot[0] - 2, 27, 4.4)]), 220), (dict(BOW, behind=halves + core), 200), (held(kernel(), **dict(LIFT, behind=halves)), 150), (held(kernel(), behind=halves), 260), (held(kernel(), head=-20, behind=halves), 150), (n(head=-34, behind=halves), 260), (n(head=-15, behind=halves), 130), (SIT, 200), (BLINK, 110), (SIT, 300))

    over = dict(lean=16, head=26, reach=(-7.0, .4)); drink = dict(lean=26, head=46, reach=(-7.4, 5.0)); fr = [(SIT, 200), (n(behind=jug(0)), 320), (n(head=16, behind=jug(0)), 300)]
    for k in range(4):
        stones = at(pebble(), 4.0, FLOOR - 2.0) if k < 4 else []
        fr += [(dict(BOW, lean=54, reach=(3.5, -1), front=jug(k)), 170), (held(pebble(), front=jug(k)), 150), (held(pebble(), **dict(over, front=jug(k))), 190), (dict(over, front=jug(k), behind=at(pebble(), -12.5, 24)), 80), (dict(over, front=jug(k + 1)), 170)]
    fr += [(dict(drink, behind=jug(4)), 260), (dict(drink, reach=(-7.4, 6.2), behind=jug(4)), 200), (dict(drink, behind=jug(4)), 200), (n(head=-32, behind=jug(4)), 320), (dict(drink, behind=jug(4)), 260), (n(head=-32, behind=jug(4)), 380), (n(blink=True, behind=jug(4)), 160), (SIT, 300)]
    scene('jug', 'Drops pebbles in a jar to reach the water', *fr)

    poke = lambda d, **p: held(stick(), lean=26, head=12, reach=(-1.0 - d, 6.0), hip=(0, 1.0), front=stump(), **p)
    out = lambda y: n(lean=8, head=4, front=stump(), behind=at(stick() + at(grub(), -9.5, 7.4), *tip(lean=8, head=4)))
    scene('stick', 'Fishes out a grub with a stick', (SIT, 200), (n(front=stump()), 300), (n(head=14, front=stump()), 300), (held(stick(), front=stump()), 320), *[(poke(0), 130), (poke(1.8), 130)] * 5, (out(0), 520), (dict(LIFT, front=stump(), behind=at(grub(), *tip(**LIFT))), 200), (held(grub(), front=stump()), 200), (held(grub(), head=-24, front=stump()), 160), (n(head=-34, front=stump()), 260), (n(head=-15, front=stump()), 130), (n(blink=True, front=stump()), 140), (SIT, 300))

    lay = at([dict(q, polys=[p * [1, .5] for p in q['polys']]) if 'polys' in q else dict(q, strokes=[(p * [1, .5], w) for p, w in q['strokes']]) for q in coin()], t[0] - 2, FLOOR - 1.6); glint = lambda x, y, s: [sparkle(x, y, s)]
    up = tip(head=-10) + [-3.4, 1.0]; C2 = lambda k, s, **p: dict(p, head=-10, behind=at(coin(k), *up), front=glint(up[0] - 5, up[1] - 6, s) if s else [])
    scene('coin', 'Finds something shiny', (SIT, 200), (n(behind=lay, front=glint(t[0] - 5, 34, 3.4)), 220), (n(behind=lay, front=glint(t[0] - 1, 32, 5.0)), 220), (n(head=17, behind=lay), 420), (n(head=17, lean=6, behind=lay, front=glint(t[0] - 5, 33, 4.4)), 260), (dict(BOW, behind=lay), 200), (C2(0, 0), 200), (C2(0, 5.4), 200), (C2(1, 0), 160), (C2(0, 4.0), 200), (C2(1, 0), 160), (C2(0, 6.0), 420), (n(back=True, head=34, reach=(2, 2), behind=[], front=at(coin(1), *(tip(back=True, head=34, reach=(2, 2)) + [1, 1.6]))), 300), (n(back=True, head=50, reach=(2.6, 4.0)), 220), (n(back=True, head=4), 160), (SIT, 200), (BLINK, 110), (SIT, 260))

    B = lambda x, y, r: at(ball(r), x, y); g = FLOOR - 5.6; high = [9, 2, -4, -8, -10, -10, -8, -4, 2]; fr = [(SIT, 180), (n(behind=B(-24, g, 0)), 90), (n(behind=B(-17, g, -60)), 90), (n(head=14, behind=B(-10, g, -130)), 200)]
    fr += [(n(lean=30, head=10, hip=(0, 1), behind=B(-11, g, -130)), 120), (n(lean=36, head=-10, hip=(0, 1), behind=B(-15, g - 9, -90)), 80), (n(lean=16, head=-20, behind=B(-10, g - 24, -40)), 80), (n(head=-16, behind=B(-2, g - 36, 0)), 80)]
    nod = dict(head=-30, reach=(1, .4)); top = tip(**nod)
    for r in range(3): fr += [(dict(nod, hip=(0, 2.4), front=B(top[0] + 2, top[1] - 3.4, r * 200)), 80)] + [(dict(nod, hip=(0, .8 if i in (0, 5) else 0), front=B(top[0] + 2, top[1] - h, r * 200 + i * 30)), 62) for i, h in enumerate((9, 14.5, 18, 19.5, 18, 14.5, 9))]
    fr += [(dict(nod, hip=(0, 2.4), front=B(top[0] + 2, top[1] - 3.4, 0)), 80), (n(head=-8, behind=B(-8, 8, 40)), 80), (n(head=4, behind=B(-14, 22, 90)), 80), (n(head=14, behind=B(-19, g, 140)), 90), (n(head=8, behind=B(-24, g - 4, 200)), 90), (n(behind=B(-29, g, 260)), 90), (SIT, 260), (BLINK, 110), (SIT, 260)]
    scene('ball', 'Plays with a ball', *fr)

    read = lambda k, h, **p: n(hand=(-1.0, 25.0), head=h, front=at(paper(k), -9, 19), **p)
    scene('paper', 'Reads the newspaper', (SIT, 200), (read(0, 8), 600), (read(0, 14), 480), (read(0, 8), 380), (read(0, 14, blink=True), 120), (read(0, 14), 520), (read(1, 10), 130), (read(2, 10), 130), (read(0, 8), 560), (read(0, 14), 520), (read(0, 14, blink=True), 120), (read(0, 4, lean=-3), 480), (read(1, 10), 130), (read(2, 10), 130), (read(0, 12), 700), (SIT, 300))

    cup = lambda x, y, k, turn=0, **p: n(hand=(x + 5.5, y + 2.5), palm=.85, front=at(turned(mug(), turn), x, y) + (at(steam(k), x, y - 6.4) if k is not None else []), **p)
    sip = cup(-3.2, 9.6, None, 22, head=-12, lean=-3, blink=True); rest = [cup(-7, 22, k) for k in (0, 1)]
    scene('tea', 'Has a cup of tea', (SIT, 200), *[(f, 260) for f in rest * 2], (sip, 620), *[(f, 260) for f in rest], (dict(rest[0], blink=True), 220), (sip, 620), *[(f, 260) for f in rest * 2], (dict(sip, head=-24, lean=-7), 620), (cup(-7, 22, None, blink=True), 380), (SIT, 300))

    grow = lambda y, s, **p: n(behind=stalk(-13, y, s) + at(flower(), -13 + s, y), **p); near = dict(lean=16, head=4, reach=(-2.6, 1.0)); nose = tip(**near)
    pick = lambda **p: dict(p, behind=turned_flower(tip(**p)))
    def turned_flower(q): return [tube([([q + [2.0, 1.4], q + [-7.5, -3.0]], 1.4)], LEAF)] + at(flower(), q[0] - 9.0, q[1] - 4.0)
    scene('flower', 'Smells a flower', (SIT, 200), (n(behind=stalk(-13, 33, 0)), 160), (n(behind=stalk(-13, 25, 0)), 160), (n(behind=stalk(-13, 18, 0)), 160), (grow(13, 0), 420), (grow(13, 1.4, head=8), 280), *[(grow(13, 0, **near), 260), (grow(13, 0, **dict(near, blink=True, reach=(-3.4, .6))), 420)] * 2, (grow(13, 0, **dict(near, lean=24, head=16)), 200), (pick(), 420), (pick(head=-12), 420), (pick(blink=True), 160), (pick(head=8), 420), (pick(head=-12), 420), (SIT, 280))

    beat = [n(lean=-7, head=10, hip=(-1.2, 0), feet=((2, 5.5), (0, 0)), front=note(-9, 12)), n(hip=(0, 2.6), front=note(-13, 6) + note(38, 2)), n(lean=9, head=-10, hip=(1.4, 0), feet=((0, 0), (-2, 5.5)), front=note(-15, 0, True) + note(41, -4)), n(hip=(0, 2.6), front=note(-17, -5, True))]
    spin = [n(wings=.7, hip=(0, -1), front=note(-14, 4, True)), n(wings=1, hip=(0, 2), front=note(-16, -2, True) + note(40, 0))]
    scene('dance', 'Dances', (SIT, 180), *[(f, 150) for f in beat * 2], *[(spin[0], 140, 0, 3), (spin[1], 140), (spin[0], 140, 0, 3, True), (spin[1], 140, 0, 0, True)] * 2, *[(f, 150) for f in beat * 2], (n(wings=1, lean=-8, head=-14), 420), (SIT, 300))

    roof = lambda x: -19 < x - 12 < 19; xs = (-9, -2, 5, 11, 18, 25, 31); dry = lambda x: 4 if roof(x) else 38
    storm = lambda k, op=None, **p: n(behind=[cloud()] + [rain(k, xs, (lambda x: 38) if op is None else (lambda x: -6 if roof(x) else 38))], **p); wall = dict(hand=(8.5, 16.0), palm=.85)
    under = lambda k, y=0, **p: n(behind=[cloud(8, -31)] + [rain(k, (-14, -10, 34, 38, -12, 36), lambda x: 38)] + umbrella(1, 12, -5 + y), **dict(wall, **p))
    scene('rain', 'Gets his umbrella out', (SIT, 200), (n(behind=[cloud(18, -16)]), 220), (n(behind=[cloud()]), 260), (storm(0, head=-16), 160), (storm(1, head=-16), 160), (storm(2, head=-16, blink=True), 160), (storm(3, head=6), 160), (n(behind=[cloud(8, -20), rain(4, xs, lambda x: 38)], front=umbrella(0, -1, 2), hand=(1, 19), palm=.85), 200), (n(behind=[cloud(8, -23), rain(5, xs, lambda x: 38)] + umbrella(.6, 12, -7), **wall), 110), *[(under(k, .5 * (k % 2)), 150) for k in range(12)], (n(behind=umbrella(1, 12, -5), head=-14, **wall), 460), (n(behind=umbrella(.6, 12, -7), **wall), 110), (n(front=umbrella(0, -1, 2), hand=(1, 19), palm=.85), 200), (SIT, 300))

    twig = [tube([([(-6.0, -1.6), (6.4, 1.8)], 1.6)], WOOD)]; carry = lambda k, **p: held(twig, **dict(p, front=nest(k)))
    brood = lambda **p: n(hip=(0, 5.6), front=nest(3), **p)
    scene('nest', 'Builds a nest', (SIT, 200), *[f for k in range(3) for f in ((carry(k), 260), (carry(k, lean=30, head=30, hip=(0, 1.5)), 170), (n(lean=44, head=30, hip=(0, 2), front=nest(k)), 110), (n(lean=36, head=30, hip=(0, 1.6), front=nest(k + 1)), 130), (n(lean=44, head=30, hip=(0, 2), front=nest(k + 1)), 130), (n(front=nest(k + 1)), 180))], (n(wings=.5, hip=(0, 2), front=nest(3)), 110), (brood(lean=-4), 160), (brood(lean=4), 160), (brood(lean=-4), 160), (brood(), 500), (brood(blink=True), 700), (brood(head=8, blink=True), 500), (brood(), 300), (SIT, 300))

    path = [(-26, -8), (-21, -13), (-16, -9), (-12, -14), (-7, -8), (-11, -3), (-6, -1)]; fly = [(n(head=h, front=butterfly(i % 2, *p)), 110) for i, (p, h) in enumerate(zip(path, (-10, -16, -14, -20, -14, -8, -6)))]
    perch = tip(); on = lambda k, **p: n(front=butterfly(k, perch[0] + 1.0, perch[1] - 3.0), **p)
    scene('butterfly', 'Watches a butterfly', (SIT, 200), *fly, (on(0), 420), (on(1), 160), (on(0), 420), (on(0, blink=True), 120), (on(0), 260), (on(1), 160), (on(0, head=-4), 420), (n(head=-10, front=butterfly(1, 2, -9)), 110), (n(head=-18, front=butterfly(0, 8, -15)), 110), (n(back=True, head=-14, front=butterfly(1, 17, -14)), 110), (n(back=True, head=-14, front=butterfly(0, 26, -16)), 110), (n(back=True, head=-14, front=butterfly(1, 35, -13)), 110), (n(back=True, head=-14), 420), (SIT, 300))

    lip = lambda glow, deg=6, front=(), **p: held(turned(cigarette(glow), deg), **dict(p, front=list(front)))                       # in his beak
    end = lambda deg=6, **p: tip(**p) + c.rot([(-8.4, 0)], deg, (0, 0))[0]                                                        # where it burns
    fire = lambda k, **p: lip(min(k, 1), front=lighter(*(end(**p) + [0, 6.4]), k), hand=tuple(end(**p) + [3.2, 8.6]), palm=.8, **p)
    down = lambda k, more=(), deg=20, glow=1, **p: n(hand=(-1.6, 21.6), palm=.85, front=at(turned(cigarette(glow), deg), -5.0, 20.0) + (wisp(k, -13.2, 15.4) if k is not None else []) + list(more), **p)       # in his hand
    draw = lambda **p: lip(2, deg=2, hand=tuple(tip(**p) + [1.4, 5.6]), palm=.8, **p)                                              # a pull
    puffs = [[(-8, 3, 2.4)], [(-11, 1.6, 3.4), (-7, 3.4, 2.2)], [(-15, -.6, 4.4), (-10, 2, 3.2), (-6.6, 3.6, 2.0)], [(-18, -4, 5.0), (-13, -.4, 4.0), (-9, 2, 2.6)], [(-19, -9, 4.6), (-14.6, -5, 3.8)], [(-19, -14, 3.4), (-15, -10.6, 2.4)]]
    up = dict(head=-30, lean=-6); mouth = tip(**up); hoop = lambda *r: [q for d, h, w in r for q in ring(mouth[0] + d, mouth[1] - h, w)]
    drop = lambda x, y, deg, **p: n(front=at(turned(cigarette(1), deg), x, y), **p)
    butt = lambda glow, flat=0, more=(), **p: n(behind=at(cigarette(glow, (1, .4)[flat]), 7.4, 39.2), front=list(more), **p)       # on the ground, under his foot
    scene('smoke', 'Smokes a cigarette', (SIT, 200), (lip(0, hand=(-1.6, 11.0), palm=.8), 260), (lip(0), 200), (fire(0), 200), (fire(1), 110), (fire(2), 110), (fire(1), 110), (fire(2), 110), (fire(0), 90), (draw(), 260), (draw(lean=-3, head=-4, blink=True), 420),
          (down(0), 200), *[(down(i % 2, smoke(*v), jaw=12 if i < 3 else 0, lean=5 if i < 3 else 0), 140) for i, v in enumerate(puffs)], *[(down(k), 230) for k in (0, 1, 0)], (down(1, blink=True), 120), (down(0), 230),
          (draw(), 240), (draw(lean=-3, head=-4, blink=True), 460), (down(1, **up), 160), *[(down(i % 2, hoop(*v), jaw=16 if i in (0, 2) else 0, **up), 170) for i, v in enumerate((((-2, 4, 2.6),), ((-4, 9, 3.8),), ((-6, 14, 5.0), (-2, 4, 2.6)), ((-8, 19, 6.0), (-4, 9, 3.8)), ((-6, 14, 5.0),), ((-8, 19, 6.0),)))],
          *[(down(k), 230) for k in (0, 1)], *[(down(None, [fill(oval(-12.6 + x, 26 + y, 1.1, 1.0), np.array([128, 136, 152.]), flat=True, thin=True) for x, y in ash], deg=30 - 14 * (i % 2)), 100) for i, ash in enumerate((((0, 0),), ((-1, 5), (1.6, 1)), ((-1.4, 10), (2, 6))))], (down(0), 240),
          (drop(-3, 24, 40), 80), (drop(3, 29.5, 80), 70), (butt(1), 280), *[(butt(1 - (i > 0), i > 1, feet=((2.0, 6.0 * u), (0, 0)), lean=7, head=20, hip=(-.6, .8)), 120) for i, u in enumerate((1, 0, 1, 0))], (butt(0, 1, smoke((-6, 34, 2.4)), lean=7, head=20, hip=(-.6, .8)), 170), (butt(0, 1, smoke((-7.4, 28, 1.9))), 170), (SIT, 300))

    def lift(y, sweat=0, **p): return n(hand=(9.0, y + 1.0), palm=.8, front=barbell(9.0, y) + ([fill(bez((-6, -2.6), ((-5, -1), (-4, .2), (-4, 1.2)), ((-4, 3.2), (-8, 3.2), (-8, 1.2)), ((-8, .2), (-7, -1), (-6, -2.6))) + [0, -6], WATER)] if sweat else []), **p)
    pump = [(lift(24, hip=(0, 3.0)), 200), (lift(16, hip=(0, 1.6)), 100), (lift(6, head=-6), 100), (lift(-5, hip=(0, -.8), head=-8), 380), (lift(6, head=-4), 110), (lift(16, hip=(0, 1.0)), 110)]
    scene('lift', 'Lifts weights', (SIT, 200), (n(lean=30, head=14, hip=(0, 3), hand=(8, 34), front=barbell(8, 34.4)), 260), *pump * 2, (lift(24, 1, hip=(0, 3.4), blink=True), 420), (lift(16, 1, hip=(1, 1.8)), 170), (lift(11, 1, hip=(-1, 1.4), head=-6), 220), (lift(6, 1, hip=(1, .8), head=-8), 220), (lift(-5, 1, hip=(0, -.8), head=-10), 520), (lift(16, hip=(0, 1.0)), 80), (n(lean=20, head=10, hip=(0, 3), hand=(8, 34), front=barbell(8, 34.4)), 220), (n(wings=.9, lean=-6, head=-12), 420), (SIT, 300))

    kick = lambda k: n(spin=-168, at=(0, -1.5 + k), feet=((5, 5), (-3, 0)) if k else ((-1, 0), (3, 6)), wings=.45, wingturn=(8, -8)[k], blink=False)
    scene('roll', 'Rolls about on his back', (SIT, 200), (n(hip=(0, 5)), 160), (n(spin=-40, at=(2, 1)), 90), (n(spin=-85, at=(2, 2)), 90), (n(spin=-130, at=(1, 0)), 90), *[(kick(i % 2), 150) for i in range(12)], (n(spin=-130, at=(1, 0)), 100), (n(spin=-85, at=(2, 2)), 90), (n(spin=-40, at=(2, 1)), 90), (n(hip=(0, 5)), 140), *[('puff%d' % (i % 2), 65) for i in range(6)], (SIT, 300))
    return S

ORDER = ['worm', 'preen', 'scratch', 'stretch', 'nap', 'caw', 'hop', 'bath', 'nut', 'jug', 'stick', 'coin', 'ball', 'paper', 'tea', 'flower', 'dance', 'rain', 'nest', 'butterfly', 'smoke', 'lift', 'roll']
def export():
    """Poses to draw, and the script the program plays: key|label|pose,ms,steps forward,height,turned ..."""
    P, lines, seen = {}, [], {}
    for key, (label, frames) in scenes().items():
        out = []; n = 0
        for f, ms, *move in frames:
            if not isinstance(f, str):
                sig = repr(sorted((k, repr(v)) for k, v in f.items()))
                if (key, sig) not in seen: seen[key, sig] = f'x{key}_{n}'; P[f'x{key}_{n}'] = ('ground', f); n += 1
                f = seen[key, sig]
            dx, up, back = (list(move) + [0, 0, False])[len(move) and 0:][:3] if len(move) == 3 else (list(move) + [0, 0, False][len(move):])
            out.append(f'{f},{ms},{dx:g},{up:g},{int(bool(back))}')
        lines.append(f'{key}|{label}|' + ' '.join(out))
    return P, lines
