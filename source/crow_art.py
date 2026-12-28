"""Draws the white crow in any pose, as smooth curves, for any pointer size.
Ground poses use the 38 x 40 grid of the reference picture (ground at y = 40.2, resting beak tip at (0, 4.3));
flying poses use their own units with the beak tip at the origin."""
import numpy as np
from PIL import Image, ImageDraw
from scipy.ndimage import distance_transform_edt, gaussian_filter

INK, WHITE, SHADE = np.array([22, 22, 28.]), np.array([255, 255, 255.]), np.array([206, 210, 220.])
LINE, WORM, SEED = np.array([120, 124, 136.]), np.array([242, 128, 142.]), np.array([226, 160, 74.])
G = 0.635 * 0.87          # one grid unit of the reference, in pixels of a 32-px pointer
F = 1.03 * 0.87           # one flight unit, same
INK_W = 1.0               # outline width in the same pixels

def bez(p0, *segs, n=20):
    """Cubic path: each seg is (c1, c2, end) or (end,) for a straight line."""
    pts = [np.array(p0, float)]
    for s in segs:
        a = pts[-1]
        if len(s) == 1:
            pts.append(np.array(s[0], float)); continue
        c1, c2, b = (np.array(v, float) for v in s)
        for t in np.linspace(0, 1, n + 1)[1:]:
            pts.append((1-t)**3*a + 3*(1-t)**2*t*c1 + 3*(1-t)*t*t*c2 + t**3*b)
    return np.array(pts)

def rot(p, deg, about):
    """Positive = turn the beak downwards (the crow faces left)."""
    a = np.radians(-deg); c, s = np.cos(a), np.sin(a); about = np.array(about, float)
    return (np.asarray(p, float) - about) @ np.array([[c, s], [-s, c]]) + about

# ---------------------------------------------------------------- standing crow, cut at the neck
TORSO = bez((10.3, 11.4), ((10.6, 8.0), (13.0, 5.4), (16.2, 5.2)), ((18.6, 5.2), (20.4, 7.0), (22.0, 8.9)),
    ((24.0, 11.0), (26.2, 12.0), (27.8, 14.6)), ((30.2, 18.4), (31.0, 22.4), (33.2, 25.6)),
    ((34.8, 28.0), (36.6, 29.8), (38.2, 31.6)), ((36.4, 32.0), (34.6, 31.6), (33.4, 31.0)),
    ((34.0, 33.4), (36.2, 35.4), (37.2, 38.2)), ((33.6, 38.6), (30.6, 37.0), (28.6, 34.6)),
    ((26.8, 32.4), (25.6, 31.4), (24.6, 31.0)), ((21.6, 31.0), (18.6, 30.6), (15.6, 30.2)),
    ((13.4, 27.6), (12.6, 23.0), (11.8, 19.4)), ((11.0, 16.4), (10.5, 13.6), (10.3, 11.4)))
HEAD = bez((0, 4.3), ((2.8, 2.6), (5.2, 1.9), (7.4, 1.2)), ((10.0, -0.3), (14.6, -0.5), (16.9, 1.6)),
    ((18.8, 3.3), (19.6, 5.8), (20.6, 7.4)), ((19.0, 10.4), (13.4, 12.6), (10.3, 11.4)),
    ((10.1, 10.4), (9.9, 9.4), (9.7, 8.6)), ((9.2, 6.6), (7.8, 5.5), (5.6, 5.2)), ((3.6, 5.3), (1.6, 5.2), (0, 4.3)))
LEG1 = bez((13.0, 27.0), ((13.2, 31.0), (13.6, 33.4), (12.4, 35.4)), ((11.0, 37.0), (9.0, 37.8), (6.8, 38.4)),
    ((7.2, 39.6), (8.4, 40.2), (9.6, 40.2)), ((13.2, 40.2),), ((13.4, 37.4), (14.8, 35.6), (15.6, 33.4)),
    ((16.2, 31.6), (16.4, 30.0), (16.6, 28.0)))
LEG2 = bez((21.6, 29.0), ((22.6, 31.6), (23.2, 34.0), (23.0, 36.4)), ((22.6, 37.8), (21.8, 38.4), (21.2, 39.0)),
    ((21.4, 40.2),), ((29.2, 40.2),), ((28.8, 38.8), (27.0, 38.4), (25.8, 37.6)), ((25.4, 35.0), (25.6, 32.0), (25.8, 29.0)))
JAW = bez((1.2, 4.8), ((3.2, 4.7), (5.6, 4.6), (8.2, 4.4)), ((10.4, 4.6), (10.6, 7.4), (9.4, 8.2)), ((8.0, 7.4), (4.6, 6.6), (1.2, 4.8)))
WINGLINE = bez((16.2, 12.6), ((18.0, 19.0), (23.0, 26.6), (33.4, 31.0)))
TIP, EYE, HIP, NECK, CENTER = (0, 4.3), (10.9, 3.7), (19, 27), (15.0, 8.6), 18.0

def ground(lean=0, head=0, reach=(0, 0), hip=(0, 0), feet=((0, 0), (0, 0)), wings=0, wingturn=0, worm=None, seeds=(), blink=False, puff=None, dirt=(), hand=None, palm=1,
           jaw=0, back=False, legs=(1, 1), spin=0, at=(0, 0), behind=(), front=(), bare=False):
    """lean: whole body tips forward. head: extra head turn. reach: neck stretch along the body's own axes.
    feet: (forward, lift) of each foot. puff: feathers fluffed up (0 or 1: two versions to shake between). worm: (points relative to the beak tip, how many are visible).
    wings: 0 folded, up to 1 = raised and spread; wingturn swings them. hand: the point his wing reaches out to, used as a hand (palm: how big it is drawn).
    jaw: degrees the beak opens. back: he looks over his shoulder. legs: which legs to draw. spin, at: the whole crow turned and moved. behind, front: layers of a scene around him."""
    hip = np.array(hip, float); at = np.array(at, float)
    whole = lambda p: (rot(p, spin, (20, 24)) if spin else np.asarray(p, float)) + at
    trunk = lambda p: rot(p, lean, HIP) + hip
    body = lambda p: whole(trunk(p))
    neck_rest = np.array(NECK) + np.array(reach)
    def hd(p):
        p = np.asarray(p, float)
        if back: p = np.stack([2 * NECK[0] + 1.5 - p[:, 0], p[:, 1]], 1)
        return whole(trunk(rot(p + reach, -head if back else head, neck_rest)))
    def leg(p, foot):
        w = np.clip((p[:, 1:] - 28.5) / 9.5, 0, 1); knee = np.sin(np.pi * w) * [[-.10 * foot[1], 0]]
        return whole(p + (1 - w) * hip + w * np.array([-foot[0], -foot[1]]) + knee)
    torso = TORSO
    if puff is not None:
        i = np.arange(len(TORSO)); m = TORSO.mean(0); saw = (i * 15 / len(TORSO) + .5 * puff) % 1
        torso = m + (TORSO - m) * (1.09 + .24 * saw * np.clip((TORSO[:, 1:2] - 6) / 6, 0, 1)[:, 0])[:, None]
    # shoulder-to-head bridge, so a stretched or bent neck stays one smooth shape
    h2, b2 = hd([(12.4, 5.6)])[0], body([(17.0, 14.0)])[0]
    layers = [dict(polys=[leg(L, feet[i])]) for i, L in enumerate((LEG1, LEG2)) if legs[i]]
    if wings:
        w = bez((16.4, 11.6), ((18.0, 7.6), (19.6, 4.8), (22.4, 3.0)), ((26.0, .6), (30.0, -1.0), (34.6, -1.6)),
            ((34.4, .0), (33.4, 1.4), (32.4, 2.2)), ((34.6, 2.0), (36.6, 2.2), (38.6, 2.8)),
            ((37.4, 4.4), (36.0, 5.4), (34.4, 6.0)), ((36.2, 6.6), (37.6, 7.4), (38.8, 8.6)),
            ((36.0, 10.2), (33.2, 11.8), (31.2, 14.0)), ((29.4, 16.0), (28.0, 17.8), (26.8, 19.4)))
        w = rot((w - w[0]) * wings + w[0], wingturn, (20, 14))
        layers.insert(0, dict(polys=[body((w - w[0]) * [.8, .98] + w[0] + [-1.8, -1.0])], col=SHADE, open=True))
    tip = hd([TIP])[0]
    if worm is not None: layers.append(dict(worm=np.array(worm, float) + tip))
    if jaw: layers.append(dict(polys=[hd(rot(JAW, jaw, (8.6, 5.6)))]))
    layers.append(dict(polys=[body(torso), hd(HEAD)], neck=[(b2, 6.4), (h2, 5.2)] if (lean or head or back or any(reach)) else None))
    if wings: layers.append(dict(polys=[body(w)], open=True))
    if hand is not None:
        h, s = np.array(hand, float), body([(17.4, 12.4)])[0]; d = (h - s) / np.hypot(*(h - s)); e = np.array([-d[1], d[0]]); q = lambda a, b: h + (d * a + e * b) * palm
        layers.append(dict(open=True, polys=[bez(s - e * 5.2 - d * 1.5, (s - e * 6.4 + d * 6, q(-7, -5.2), q(-1.5, -3.6)), (q(.4, -3.2), q(2.2, -2.6), q(3.2, -1.6)), (q(1.8, -.9),), (q(4.4, .2),), (q(2.2, 1.2),), (q(3.6, 2.8),), (q(1.0, 3.6), q(-1.6, 4.2), q(-3.4, 4.4)), (q(-8, 6.0), s + e * 7.0 + d * 5, s + e * 5.4 - d * .5))]))
    return dict(layers=list(behind) + layers + list(front), unit=G, tip=tip, aim=tip - hd([(9, 4.3)])[0], origin=np.array([CENTER, 4.3]),
                line=None if wings or puff is not None or hand is not None or bare else body(WINGLINE), over=len(front), eye=(hd([EYE])[0], .62 / G * .87 ** .5, blink), seeds=[np.array(s) + tip for s in seeds] + [np.array(s, float) for s in dirt],
                hold=np.array(hand, float) if hand is not None else body([(19, 9)])[0], brow=hd([(9, -7)])[0])

# ---------------------------------------------------------------- flying
FLY_BODY = bez((0, .8),
    ((1.4, -.9), (3.2, -1.8), (4.9, -2.0)), ((6.0, -3.2), (8.4, -3.4), (10.0, -2.5)),
    ((13.0, -2.1), (16.0, -1.6), (18.8, -1.0)), ((21.4, -1.3), (24.0, -2.0), (26.4, -2.7)),
    ((27.4, -.8), (27.4, 1.2), (26.4, 3.1)), ((24.0, 2.4), (21.4, 1.9), (19.2, 1.9)),
    ((16.0, 3.7), (11.6, 3.9), (8.8, 2.3)), ((7.6, 1.6), (6.6, 1.3), (5.2, 1.4)), ((3.4, 1.6), (1.6, 1.5), (0, .8)))
# The same body cut at the neck, for pecking in mid-air
FLY_TORSO = bez((8.6, 1.9), ((7.4, .6), (7.8, -2.0), (10.0, -2.5)), ((13.0, -2.1), (16.0, -1.6), (18.8, -1.0)),
    ((21.4, -1.3), (24.0, -2.0), (26.4, -2.7)), ((27.4, -.8), (27.4, 1.2), (26.4, 3.1)), ((24.0, 2.4), (21.4, 1.9), (19.2, 1.9)),
    ((16.0, 3.7), (11.6, 3.9), (8.6, 1.9)))
FLY_HEAD = bez((0, .8), ((1.4, -.9), (3.2, -1.8), (4.9, -2.0)), ((6.0, -3.2), (8.4, -3.4), (10.0, -2.5)),
    ((11.8, -1.2), (11.4, 1.8), (8.8, 2.3)), ((7.6, 1.6), (6.6, 1.3), (5.2, 1.4)), ((3.4, 1.6), (1.6, 1.5), (0, .8)))
# Wing seen flat from above, as (x along the body, r outwards along the wing).
WING = bez((9.0, 0), ((8.0, 2.4), (6.8, 4.4), (7.2, 6.2)), ((7.8, 9.8), (9.8, 12.8), (12.4, 15.4)),
    ((13.0, 14.6), (12.9, 13.2), (12.9, 12.2)), ((13.7, 13.2), (14.6, 13.9), (15.9, 14.2)),
    ((16.0, 13.0), (15.6, 11.6), (15.2, 10.6)), ((16.2, 11.3), (17.1, 11.6), (18.3, 11.4)),
    ((17.9, 8.8), (17.0, 6.2), (16.3, 4.6)), ((15.8, 3.0), (15.4, 1.4), (15.2, 0)), n=14)
WRIST, PITCH, YAW = 6.0, np.radians(30), np.radians(10)

def wing_3d(phase, side, raised=0):
    """Hinge the wing on the body, let the outer half lag behind, then look at it from slightly above."""
    c = np.cos(2*np.pi*phase); lag = np.cos(2*np.pi*(phase - .11))
    inner, outer = np.radians(16 + raised + 50*c), np.radians(12 + raised + 62*lag)
    fold = 1 - .22*max(0, np.sin(2*np.pi*(phase - .5)))          # tucks in a little on the way up
    x, r = WING[:, 0], WING[:, 1]
    ri, ro = np.minimum(r, WRIST), np.maximum(r - WRIST, 0) * fold
    up = ri*np.sin(inner) + ro*np.sin(outer)
    out = (ri*np.cos(inner) + ro*np.cos(outer)) * side
    x = x + (1 - fold) * ro * .9
    return np.stack([x + out*np.sin(YAW), -.7 - up*np.cos(PITCH) + out*np.sin(PITCH)], 1)

JAB, COIL = (30, (-2.8, .8)), (-24, (1.7, -.7))                    # head turn and neck reach: strike, and drawn back for the next one

def fly(phase, climb, peck=None, seeds=()):
    """climb: degrees above the horizon the beak points (-90 straight down, 90 straight up), facing left."""
    turn, reach = peck or (0, (0, 0)); reach = np.array(reach, float)
    place = lambda p: rot(np.asarray(p, float) - [0, .7], -climb, (0, 0))
    head = lambda p: place(rot(np.asarray(p, float), turn, (9.4, 0)) + reach)
    near, far = place(wing_3d(phase, 1)), place(wing_3d(phase, -1))
    x, y = near.T; area = abs(np.dot(x, np.roll(y, 1)) - np.dot(y, np.roll(x, 1))) / 2
    body = dict(polys=[place(FLY_TORSO), head(FLY_HEAD)], neck=[(place([(11.4, .3)])[0], 2.7), (head([(8.6, -.5)])[0], 2.3)]) if peck else dict(polys=[place(FLY_BODY)])
    layers = [dict(polys=[far], col=SHADE, open=True), body]
    if area > 36: layers.append(dict(polys=[near], open=True))    # edge-on: too thin to see, leave it out
    tip = head([(0, .7)])[0]; q = lambda v: tip + (place([v])[0] - place([(0, 0)])[0])
    return dict(layers=layers, unit=F, tip=tip, aim=tip - head([(9, .7)])[0], origin=np.zeros(2),
                line=None, eye=(head([[6.6, -1.1]])[0], .6, False), seeds=[q(v) for v in seeds], hold=place([(15, 2.3)])[0], brow=q((7, -7)))

# ---------------------------------------------------------------- carrying with the feet: claws on the click point, body swinging above it
def carry(phase, climb, swing, closed=True, weary=False, legs=None):
    """swing: degrees the load trails behind the body (negative = it swings ahead)."""
    place = lambda p: rot(np.asarray(p, float), -climb, (14, 1))
    near, far = place(wing_3d(phase, 1, 24)), place(wing_3d(phase, -1, 12))      # beats higher, clear of the legs
    x, y = near.T; area = abs(np.dot(x, np.roll(y, 1)) - np.dot(y, np.roll(x, 1))) / 2
    a = np.radians(swing); down = np.array([np.sin(a), np.cos(a)]); side = np.array([np.cos(a), -np.sin(a)])
    hips = [place([(14.0, 2.2)])[0], place([(17.4, 2.0)])[0]]; mid = (hips[0] + hips[1]) / 2; reach = legs or (8.0 if weary else 11.4); grip = mid + down * reach      # tired: hangs low over the load, knees bent
    def leg(hip, off):
        foot = grip - down * 3.4 + side * off; knee = (hip + foot) / 2 + side * (2.6 if weary else .5)
        t = np.linspace(0, 1, 10)[:, None]; shank = (1-t)**2 * (hip + down * .4) + 2*t*(1-t) * knee + t**2 * foot
        o = 1.0 if closed else 2.3                                   # toes: hooked round the load, or spread open
        toe = lambda d: np.array([foot + side * d * v + down * u for v, u in ((0, 0), (o * 1.05, .7), (o * 1.45, 2.0), (o * (.7 if closed else 1.6), 3.3))])
        return shank, toe(-1), toe(1), np.array([hip - down * .6, hip + down * 1.7])
    parts = lambda L: [(L[0], 2.0), (L[1], 1.35), (L[2], 1.35), (L[3], 3.6)]
    layers = [dict(polys=[far], col=SHADE, open=True), dict(strokes=parts(leg(hips[1], 2.3)), col=SHADE), dict(strokes=parts(leg(hips[0], -.9))), dict(polys=[place(FLY_BODY)])]
    if area > 36: layers.append(dict(polys=[near], open=True))
    return dict(layers=layers, unit=F, tip=grip, aim=down, origin=grip, line=None, eye=(place([[6.6, -1.1]])[0], .6, False), seeds=[], hold=place([(0, .7)])[0], brow=place([(7, -7)])[0])

# ---------------------------------------------------------------- things he holds
def oval(x, y, rx, ry, n=40):
    t = np.linspace(0, 2 * np.pi, n, endpoint=False); return np.stack([x + rx * np.cos(t), y + ry * np.sin(t)], 1)
GREEN, RED, BLUE = np.array([44, 160, 76.]), np.array([222, 52, 56.]), np.array([128, 200, 246.])
WOOD, STEEL, PANE = np.array([214, 140, 62.]), np.array([176, 188, 206.]), np.array([222, 240, 252.])
ROAD, SAND, GOLD, VIOLET, TEAL = np.array([38, 104, 214.]), np.array([240, 190, 84.]), np.array([250, 196, 52.]), np.array([126, 82, 206.]), np.array([20, 148, 150.])
def thing(layers, unit=F, **k):
    return dict(dict(layers=layers, unit=unit, tip=np.zeros(2), aim=np.array([0, 1.]), origin=np.zeros(2), line=None, seeds=[], eyes=[]), **k)
def ink(parts, col=INK, **k): return dict(strokes=[(np.array(q, float), w) for q, w in parts], col=col, flat=True, **k)       # lines without an outline
def tube(parts, col=WHITE, **k): return dict(strokes=[(np.array(q, float), w) for q, w in parts], col=col, **k)                 # lines with one
def fill(p, col, **k): return dict(polys=[np.asarray(p, float)], col=col, **k)

R = 6.2                                                            # radius of everything he holds up, in flight units: signs, magnifying glass, clocks
TURNS = dict(ns=90, we=0, nwse=45, nesw=-45); WINDS = dict(e=0, se=45, s=90, sw=135, w=180, nw=225, n=270, ne=315)
def face(kind, k=0):
    """What is on the prop, centred on (0, 0)."""
    disc = lambda col, rim=1.0: [fill(oval(0, 0, R, R), WHITE), fill(oval(0, 0, R - rim, R - rim), col, flat=True)]
    turn = lambda p, a: (lambda c, s: np.asarray(p, float) @ np.array([[c, s], [-s, c]]))(np.cos(np.radians(a)), np.sin(np.radians(a)))
    bars = lambda both, col=WHITE: ink([([(-3.0, 0), (3.0, 0)], 2.0)] + ([([(0, -3.0), (0, 3.0)], 2.0)] if both else []), col, square=True)
    if kind in ('no', 'plus'): return disc(GREEN if kind == 'plus' else RED) + [bars(kind == 'plus')]
    if kind in ('in', 'out', 'none'):                              # the magnifying glass: exactly as big as the signs
        L = [fill(oval(0, 0, R, R), STEEL), fill(oval(0, 0, R - 1.15, R - 1.15), PANE, flat=True, fade=.78)]
        t = np.radians(np.linspace(196, 246, 9)); L.append(ink([(np.stack([np.cos(t), np.sin(t)], 1) * (R - 2.1), .8)], WHITE))
        return L + ([bars(kind == 'in', INK)] if kind != 'none' else [])
    if kind in TURNS:
        a, hl, hw, sw = 4.7, 2.9, 2.75, .85
        return disc(ROAD, .8) + [fill(turn([(-a, 0), (-a+hl, hw), (-a+hl, sw), (a-hl, sw), (a-hl, hw), (a, 0), (a-hl, -hw), (a-hl, -sw), (-a+hl, -sw), (-a+hl, -hw)], TURNS[kind]), WHITE, flat=True)]
    if kind == 'move':
        a, hl, hw, sw = 4.9, 2.2, 1.95, .7; arm = [(0, sw), (a-hl, sw), (a-hl, hw), (a, 0), (a-hl, -hw), (a-hl, -sw), (0, -sw)]
        return disc(ROAD, .8) + [fill(turn(arm, q), WHITE, flat=True) for q in (0, 90, 180, 270)]
    if kind in WINDS:
        a, hl, hw, sw = 4.2, 3.6, 3.3, 1.05
        return disc(ROAD, .8) + [fill(turn([(-a, sw), (a-hl, sw), (a-hl, hw), (a, 0), (a-hl, -hw), (a-hl, -sw), (-a, -sw)], WINDS[kind]), WHITE, flat=True)]
    if kind in ('help', 'helpr'):
        t = np.radians(np.linspace(195, 395, 14)); q = np.vstack([np.stack([np.cos(t) * 2.1, np.sin(t) * 2.0 - 1.5], 1), [(.5, .7), (0, 1.7)]]); m = -1 if kind == 'helpr' else 1
        return disc(VIOLET, .8) + [ink([(q * [m, 1], 1.5), ([(0, 3.5), (0, 3.7)], 1.7)], WHITE)]
    if kind in ('alias', 'aliasr'):
        m = np.array([-1 if kind == 'aliasr' else 1, 1]); q = bez((-2.9, 3.3), ((-2.9, -.2), (-1.6, -1.2), (1.2, -1.2)))
        return disc(GREEN, .8) + [ink([(q * m, 1.8)], WHITE), fill(np.array([(.8, -4.2), (4.5, -1.2), (.8, 1.8)]) * m, WHITE, flat=True)]
    if kind == 'person': return disc(TEAL, .8) + [fill(oval(0, -1.6, 1.9, 1.9), WHITE, flat=True), fill(bez((-3.5, 3.6), ((-3.3, .2), (3.3, .2), (3.5, 3.6))), WHITE, flat=True)]
    if kind == 'menu': return [fill([(-4.7, -5.6), (4.7, -5.6), (4.7, 5.6), (-4.7, 5.6)], WHITE), fill([(-4.7, -5.6), (4.7, -5.6), (4.7, -2.7), (-4.7, -2.7)], ROAD, flat=True), ink([([(-2.9, y), (2.9, y)], 1.1) for y in (-.4, 1.8, 4.0)], np.array([120, 126, 140.]))]
    if kind == 'pin': return [fill(bez((0, 6.6), ((-1.2, 3.4), (-4.7, 1.2), (-4.7, -2.0)), ((-4.7, -4.8), (-2.6, -6.6), (0, -6.6)), ((2.6, -6.6), (4.7, -4.8), (4.7, -2.0)), ((4.7, 1.2), (1.2, 3.4), (0, 6.6))), RED), fill(oval(0, -2.0, 1.9, 1.9), WHITE, flat=True)]
    if kind == 'clock':                                            # 8 steps for one turn of the long hand
        a = k * 45 - 90; p = lambda r, d: (r * np.cos(np.radians(d)), r * np.sin(np.radians(d)))
        return [fill(oval(0, 0, R, R), GOLD), fill(oval(0, 0, R - 1.3, R - 1.3), WHITE, flat=True), ink([([p(4.0, q), p(4.1, q)], .9) for q in (0, 90, 180, 270)], np.array([150, 154, 166.])), ink([([(0, 0), p(2.1, -150)], 1.5), ([(0, 0), p(3.9, a)], 1.2)])]
    if kind == 'sand':                                             # 0-3: running through, 4-6: being turned over
        a = max(0, k - 3) * 45; full = 1 - min(k, 3) / 3; v = 4.4; G2 = lambda p: turn(p, a); L = []
        L.append(fill(G2(bez((-3.4, -v), ((-3.4, -1.6), (-.8, -1.0), (-.6, 0)), ((-.8, 1.0), (-3.4, 1.6), (-3.4, v)), ((3.4, v),), ((3.4, 1.6), (.8, 1.0), (.6, 0)), ((.8, -1.0), (3.4, -1.6), (3.4, -v)))), PANE))
        w = lambda y: .5 + 2.3 * min(1, abs(y) / 3.2); top = -.5 - 3.4 * full; low = v - 3.2 * (1 - full)
        if full > 0: L.append(fill(G2([(-w(top), top), (w(top), top), (.5, 0), (-.5, 0)]), SAND, flat=True))
        if full < 1: L.append(fill(G2([(-2.8, v), (2.8, v), (w(low) * .7, low), (0, low - .8), (-w(low) * .7, low)]), SAND, flat=True))
        if 0 < k < 3: L.append(ink([(G2([(0, 0), (0, v)]), .8)], SAND))
        return L + [tube([(G2([(-4.0, y), (4.0, y)]), 2.0)], WOOD) for y in (-v - .9, v + .9)]

def prop(kind, k, where, climb=0, wag=0):
    """Something he holds up. where: 'hand' (origin at his wing tip, on the ground), 'feet' (origin at his hip in the air, held in one claw),
    'beak' (origin at the beak tip) or 'back' (origin on his back, stick under the wing). wag: degrees it is waved to the side."""
    swing = lambda p, about: rot(np.asarray(p, float), wag, about); L = []; lens = kind in ('in', 'out', 'none'); near = 12.4 if lens else dict(sand=7.6, pin=7.4).get(kind, 9.4); grip = STEEL if kind == 'clock' else WOOD; thick = 2.5 if lens else 1.5
    if where == 'feet':
        out = lambda v: rot(np.asarray(v, float), -climb, (0, 0)); foot = out((2.6, 7.6)); d = out((.25, 1)); d /= np.hypot(*d); side = np.array([d[1], -d[0]])
        disc = swing(foot + d * near, foot); toe = lambda e: np.array([foot - d * 1.6, foot + side * e * 1.5 - d * .2, foot + side * e * 1.3 + d * 1.4])
        L += [dict(strokes=[(np.array([(0, 0), foot * .55 + side * .7, foot - d * 1.6]), 2.0)], col=SHADE), tube([([foot - d * 1.8, disc], thick)], grip), tube([(toe(-1), 1.3), (toe(1), 1.3)])]
    elif where == 'hand': d = np.array(LENS_D if lens else HOLD_D); d = d / np.hypot(*d); disc = swing(d * near, (0, 0)); L.append(tube([([-d * 2.6, disc], thick)], grip))
    elif where == 'beak': disc = swing((-5.6, -10.6), (1.2, 0)); L.append(tube([([(2.4, 1.6), (1.2, -.2), disc], thick)], grip))
    else: disc = swing((4.2, -13.0), (0, 0)); L.append(tube([([(-1.0, 3.0), disc], thick)], grip))
    for q in face(kind, k):
        move = lambda p: np.asarray(p, float) + disc
        L.append(dict(q, polys=[move(p) for p in q['polys']]) if 'polys' in q else dict(q, strokes=[(move(p), w) for p, w in q['strokes']]))
    return thing(L)
HOLD, HOLD_D, LENS_D = (5.0, 25.0), (-.62, .30), (-.80, -.16)                            # where his wing holds a prop on the ground, and which way the prop points from there

def reticle():
    """Fine cross hairs round the click point, for the precision pointer: he holds one end in his beak."""
    L = [([(a * c, a * s), (b * c, b * s)], 1.2) for c, s in ((1, 0), (0, 1), (-1, 0), (0, -1)) for a, b in ((2.2, 8.2),)]
    return thing([dict(strokes=[(np.array(q, float), w) for q, w in L], col=RED, square=True)], 1.0)
QUILL = (-6.0, 9.0)                                                # from his beak to the nib, pixels of a 32-px pointer
def quill(k=0):
    """One of his own feathers to write with, origin at the nib, held in his beak a little above it. k: it sways as he writes."""
    v = lambda q: rot(np.asarray(q, float), (0, 8)[k], (0, 0)); shaft = bez((0, 0), ((2.4, -4.2), (4.4, -8.6), (2.6, -22.0)))
    vane = bez((3.4, -10.2), ((-.8, -12.0), (-2.8, -18.4), (.4, -25.2)), ((5.4, -21.8), (7.4, -16.0), (6.2, -11.2)), ((5.2, -12.2),), ((4.6, -9.6),), ((4.0, -9.8), (3.6, -10.0), (3.4, -10.2)))
    return thing([fill(v(vane), WHITE), ink([(v(shaft[7:19]), .8)], np.array([120, 124, 136.])), tube([(v([(.5, -.9), (3.4, -8.4)]), 1.2)], GOLD), ink([(v([(0, 0), (.7, -1.2)]), 1.3)], INK)], 1.0)
def claw(k=0):
    """A raised foot with the toes spread, for standing (reference grid)."""
    f = np.array([1.5, 29.0 - k * 1.6]); return [tube([([(14.5, 29), (8.5, 32.4 - k), f], 3.0)] + [([f, f + v], 2.2) for v in ((-5.0, -4.4), (-6.4, .4), (-4.2, 5.0), (2.4, 3.6))])]
def talons(climb, k=0):
    """Both feet stretched out below him with the claws spread: ready to grab."""
    out = lambda v: rot(np.asarray(v, float), -climb, (0, 0)); L = []
    for x, far in ((1.6, True), (-.8, False)):
        a, d = out((x, 0)), out((.2, 1)); d /= np.hypot(*d); side = np.array([d[1], -d[0]]); foot = a + d * (7.0 + k * .8) + side * (1.4 if far else -.6)
        toe = lambda e: np.array([foot, foot + side * e * 2.2 + d * 1.0, foot + side * e * 2.6 + d * 3.2])
        L.append(dict(strokes=[(np.array([a, foot]), 1.9), (toe(-1), 1.3), (toe(1), 1.3), (np.array([foot, foot + d * 3.6]), 1.3)], col=SHADE if far else WHITE))
    return thing(L)

def badge(kind, k=0):
    if kind == 'sweat':
        d = np.array([0, k * 1.9 - 1.6]); drop = bez((0, -2.4), ((.5, -1.2), (1.5, -.3), (1.5, .7)), ((1.5, 1.7), (.8, 2.2), (0, 2.2)), ((-.8, 2.2), (-1.5, 1.7), (-1.5, .7)), ((-1.5, -.3), (-.5, -1.2), (0, -2.4)))
        return thing([dict(polys=[(drop * (1.15 - .1 * k) + d + [k * .9, 0]) * 1.5], col=BLUE)])
    ang = 40 * np.sin(2 * np.pi * k / 8); v = lambda q: rot(np.asarray(q, float), ang, (0, 0))                 # a feather, rocking as it falls
    vane = bez((-6.8, .4), ((-5.4, -2.6), (-1.0, -3.4), (4.2, -1.0)), ((4.9, -.6), (4.9, .3), (4.2, .7)), ((2.4, 1.7), (.9, 2.2), (-.5, 2.4)), ((-.6, 1.8),), ((-1.6, 2.6),), ((-3.6, 2.4), (-5.6, 1.7), (-6.8, .4)))
    return thing([dict(strokes=[(v([(3.6, -.1), (7.4, .5)]), .8)]), dict(polys=[v(vane)])], F * 1.25, line=v([(-5.2, .3), (0, -.5), (4.0, -.1)]))

# ---------------------------------------------------------------- render
def edge(m, width):
    """The band this wide around a filled area. Only looks near the area, which is what makes drawing hundreds of poses quick."""
    out = np.zeros_like(m); ys, xs = np.flatnonzero(m.any(1)), np.flatnonzero(m.any(0))
    if not len(ys): return out
    p = int(width) + 2; b = np.s_[max(0, ys[0] - p):ys[-1] + p + 1, max(0, xs[0] - p):xs[-1] + p + 1]; c = m[b]
    out[b] = (distance_transform_edt(~c) <= width) & ~c; return out

def render(shape, scale):
    """Returns (cropped RGBA image, x, y of its corner, beak x, beak y) in pixels from the pose's origin pixel."""
    ss = max(3, round(8 / scale)); u = shape['unit'] * scale; k = u * ss; w = INK_W * scale * ss
    pts = np.vstack([p for L in shape['layers'] for p in ([L['worm']] if 'worm' in L else [q for q, _ in L['strokes']] if 'strokes' in L else L['polys'])] + [np.atleast_2d(v) for v in shape['seeds']])
    pad = 2.5 * u + 3 * scale + 2; lo = np.floor((pts.min(0) - shape['origin']) * u - pad).astype(int); hi = np.ceil((pts.max(0) - shape['origin']) * u + pad).astype(int)
    wide, high = hi - lo; NX, NY = wide * ss, high * ss
    mid = (.5 - lo) * ss                                           # origin sits on a pixel centre
    P = lambda p: (np.asarray(p, float) - shape['origin']) * k + mid
    rgb = np.zeros((NY, NX, 3)); alpha = np.zeros((NY, NX), bool); full = np.zeros((NY, NX), bool); solid = np.ones((NY, NX)); fine = np.zeros((NY, NX), bool)      # fine: tiny props with only a thin outline
    def poly(ps):
        im = Image.new('L', (NX, NY)); d = ImageDraw.Draw(im)
        for p in ps: d.polygon([tuple(q) for q in P(p)], fill=1)
        return im, d
    def stroke(p, width, dots=True):
        im = Image.new('L', (NX, NY)); d = ImageDraw.Draw(im); q = [tuple(v) for v in P(p)]
        d.line(q, fill=1, width=max(1, int(width)), joint='curve')
        if dots:
            for v in (q[0], q[-1]): d.ellipse([v[0]-width/2, v[1]-width/2, v[0]+width/2, v[1]+width/2], fill=1)
        return np.array(im, bool)
    def details():
        if shape['line'] is not None: rgb[stroke(shape['line'], .55 / .87 / G * G * scale * ss * .87) & full] = LINE
        for e, r, blink in shape['eyes'] if 'eyes' in shape else [shape['eye']]:
            ex, ey = P(e); r *= k
            rgb[(((xx - ex) ** 2 + ((yy - ey) * (3 if blink else 1)) ** 2) <= (r * (1.25 if blink else 1)) ** 2) & full] = INK
    yy, xx = np.mgrid[0:NY, 0:NX]; last = len(shape['layers']) - shape.get('over', 0)
    for n, L in enumerate(shape['layers']):
        if n == last and n: details()
        if 'worm' in L:
            m = stroke(L['worm'], 2.7 * k); ring = stroke(L['worm'], 2.7 * k + 1.3 * w) & ~m; col = WORM
        elif 'strokes' in L:
            m = np.any([stroke(q, wd * k, not L.get('square')) for q, wd in L['strokes']], 0); ring = edge(m, w * .6) if not L.get('flat') else np.zeros_like(m); col = L.get('col', WHITE)
        else:
            im, d = poly(L['polys']); col = L.get('col', WHITE)
            if L.get('neck'):
                (a, ra), (b, rb) = L['neck']; pa, pb = P(a), P(b)
                for t in np.linspace(0, 1, 24):
                    c = pa + (pb - pa) * t; r = (ra + (rb - ra) * t) * k; d.ellipse([c[0]-r, c[1]-r, c[0]+r, c[1]+r], fill=1)
                raw = np.array(im, bool); m = raw | (gaussian_filter(raw.astype('float32'), 1.5 * k) > .5)
            else: m = np.array(im, bool)
            if L.get('flat'): ring = np.zeros_like(m)
            elif L.get('open'): ring = stroke(L['polys'][0], 1.2 * w, False) & ~m     # no seam where a wing meets the body
            else: ring = edge(m, w * .6)
        rgb[ring] = INK; rgb[m] = col; alpha |= ring | m; full |= m & (not (L.get('soft') or L.get('thin'))); fine = fine | ring | m if L.get('thin') else fine & ~(ring | m); solid[ring] = 1; solid[m] = L.get('fade', 1)
    outer = edge(full, w) & ~fine
    rgb[outer] = INK; alpha |= outer; solid[outer] = 1
    if not shape.get('over'): details()
    for s in shape['seeds']:
        sx, sy = P(s); D = (xx - sx) ** 2 + (yy - sy) ** 2; sr = 1.5 * G * scale * ss; o = D <= (sr + .5 * w) ** 2
        rgb[o & ~full] = INK; alpha |= o; rgb[(D <= sr ** 2) & ~full] = SEED
    box = lambda v: v.reshape(high, ss, wide, ss, -1).mean((1, 3))
    solid = solid * alpha; A = box(solid)[..., 0]; C = box(rgb * solid[..., None])
    C = np.where(A[..., None] > 0, C / np.maximum(A[..., None], 1e-6), 0)
    im = Image.fromarray(np.dstack([C, A * 255]).round().clip(0, 255).astype('uint8'), 'RGBA')
    b = im.getchannel('A').getbbox()
    if b[0] == 0 or b[1] == 0 or b[2] == wide or b[3] == high: raise ValueError('pose does not fit its canvas')
    aim = shape['aim'] / max(1e-9, np.hypot(*shape['aim']))
    beak = (P(shape['tip']) + aim * w * .7) / ss + lo       # very tip of the outlined beak
    spot = lambda n: [int(np.floor(v)) for v in P(shape[n]) / ss + lo] if n in shape else [0, 0]       # where he holds a sign, and where sweat shows
    return (im.crop(b), b[0] + int(lo[0]), b[1] + int(lo[1]), int(np.floor(beak[0])), int(np.floor(beak[1])), *spot('hold'), *spot('brow'))
