"""Renders every pose of the crow at five pointer sizes into source/sprites (one PNG sheet + one index per size).
Give pose name beginnings (e.g. "carry tug") to redraw only those and keep the rest."""
import sys, os, struct, io
from multiprocessing import Pool
import numpy as np
from PIL import Image
import crow_art as c
import acts

HERE = os.path.dirname(os.path.abspath(__file__)); OUT = os.path.join(HERE, 'sprites')
SCALES = [1, 1.5, 2, 3, 4]                 # pointer sizes 32, 48, 64, 96, 128
HEADINGS, FLAPS, STEPS = 13, 12, 8
CLIMBS, SWINGS = (-40, -20, 0, 20, 40), (-36, -18, 0, 18, 36)      # carrying: body tilt, and how far the load swings behind
BOW = dict(lean=62, head=8, hip=(0, 2.4), reach=(-1, -2))
HAND = dict(hand=c.HOLD)                   # his wing used as a hand, holding something up
SKY = dict(lean=-14, head=-68, reach=(1.0, -3.4))
LIFT = dict(lean=44, head=10, hip=(0, 1.5))

def worm(bend, top=(0, 0), **pose):
    """A worm stretched from the beak down into the ground."""
    tip = c.ground(**pose)['tip']; h = 40.6 - tip[1]
    t = np.linspace(0, 1, 9)[:, None]
    return dict(pose, worm=np.hstack([bend * np.sin(np.pi * 2 * t) * (1 - t * .3) - 1.2 * t, h * t]))
def dangle(bend, length, **pose):
    t = np.linspace(0, 1, 9)[:, None]
    return dict(pose, worm=np.hstack([bend * np.sin(np.pi * 1.6 * t), length * t]))

def poses():
    P = {}
    for h in range(HEADINGS):
        for f in range(FLAPS): P[f'fly{h}_{f}'] = ('fly', f / FLAPS, -90 + h * 180 / (HEADINGS - 1))
        for f in range(0, FLAPS, 2):               # pecking in mid-air, wings still beating
            P[f'hit{h}_{f}'] = ('fly', f / FLAPS, -90 + h * 180 / (HEADINGS - 1), c.JAB, [(-2.4, -1.6), (-.8, 3.0)])
            P[f'jab{h}_{f}'] = ('fly', f / FLAPS, -90 + h * 180 / (HEADINGS - 1), c.JAB)
            P[f'coil{h}_{f}'] = ('fly', f / FLAPS, -90 + h * 180 / (HEADINGS - 1), c.COIL)
    for f in range(8):
        for i, cl in enumerate(CLIMBS):
            for j, sw in enumerate(SWINGS): P[f'carry{i}{j}_{f}'] = ('carry', f / 8, cl, sw)
            for j in (1, 2, 3): P[f'weary{i}{j}_{f}'] = ('carry', f / 8, cl, SWINGS[j], True, True)
        P[f'open_{f}'] = ('carry', f / 8, 0, 0, False)
        # hauling up a top edge: claws hooked round it, rising with every downstroke. 0 = holding, 1 = pulling up, 2 = pushing down
        for t, (cl, legs) in enumerate(((10, 10.8), (26, 11.6), (-12, 9.2))): P[f'hoist{t}_{f}'] = ('carry', f / 8, cl, 0, True, False, legs + 1.2 * np.cos(2 * np.pi * (f / 8 - .62)))
        P[f'feather{f}'] = ('badge', 'feather', f)
    # everything he holds up: road signs, magnifying glasses, clocks. In a claw in the air (one for each heading), in his wing on foot, under a wing while he pecks
    plain = ['plus', 'in', 'out', 'none', *c.TURNS, 'move', 'help', 'helpr', 'alias', 'aliasr', 'person', 'menu', 'pin', *c.WINDS]
    for kind, k, wag in [('no', i, w) for i, w in enumerate((-15, 0, 15))] + [(q, 0, 0) for q in plain] + [('clock', i, 0) for i in range(8)] + [('sand', i, 0) for i in range(7)]:
        for h in range(HEADINGS): P[f'sign{kind}{k}_{h}'] = ('prop', kind, k, 'feet', -90 + h * 180 / (HEADINGS - 1), wag)
        for where in ('hand', 'back') + (('beak',) if kind in ('no', 'plus') else ()): P[f'sign{kind}{k}_{where}'] = ('prop', kind, k, where, 0, wag)
    P['cross'] = ('reticle',)
    for k in range(2):
        P[f'quill{k}'] = ('quill', k)
        for h in range(HEADINGS): P[f'talons{k}_{h}'] = ('talons', -90 + h * 180 / (HEADINGS - 1), k)
    for k in range(3): P[f'sweat{k}'] = ('badge', 'sweat', k)
    g = lambda n, **k: P.__setitem__(n, ('ground', k))
    g('hold', **HAND); g('holdblink', **HAND, blink=True); g('holdin', **HAND, lean=9, head=2, reach=(-1.6, .6)); g('holdout', **HAND, lean=-7, head=-4)
    g('sky', **SKY); g('skyblink', **SKY, blink=True); g('ready', lean=13, head=4, hip=(0, 1.6), reach=(-1.5, .5))
    for k in range(2): g(f'claw{k}', legs=(0, 1), lean=-4 - 2 * k, head=4 * k, behind=c.claw(k))
    g('sit'); g('blink', blink=True); g('land', wings=1); g('up', head=-15); g('down', head=15)
    g('bow1', lean=22, head=5, hip=(0, .6)); g('lift', **LIFT); g('bow', **BOW)
    g('strike', **BOW, seeds=[(-4.6, -1.2), (-2.6, -5.0)])
    for i in range(STEPS):
        def foot(p):
            p %= 1                                  # first half: planted and sliding back, second half: swinging forward
            return (4.5 - 9 * p * 2, 0) if p < .5 else (-4.5 + 9 * (p - .5) * 2, 3.2 * np.sin(np.pi * (p - .5) * 2))
        a = i / STEPS
        # tugging something along backwards, beak low, leaning away from the weight
        g(f'tug{i}', feet=(tuple(np.array(foot(1 - a)) * .8), tuple(np.array(foot(1.5 - a)) * .8)), lean=40 + 4 * np.cos(4 * np.pi * a), head=-14, hip=(2.0 + .5 * np.cos(4 * np.pi * a), 1.6), reach=(-1.6, -.4))
        g(f'walk{i}', feet=(foot(a), foot(a + .5)), reach=(-1.3 + 1.7 * abs(np.cos(2 * np.pi * a)) - .4, 0), lean=3 + 2 * np.cos(4 * np.pi * a))
        g(f'holdwalk{i}', **HAND, feet=(tuple(np.array(foot(a)) * .8), tuple(np.array(foot(a + .5)) * .8)), lean=2 + 1.5 * np.cos(4 * np.pi * a))
        g(f'skywalk{i}', **SKY, feet=(tuple(np.array(foot(a)) * .7), tuple(np.array(foot(a + .5)) * .7)))
    # pulling a window edge: feet dug in in front, hanging back with all his weight, dirt flying
    for i in range(4):
        b = i % 2; g(f'heave{i}', lean=-16 - 5 * b, head=26 + 4 * b, hip=(6.0 + 1.6 * b, 6.0 + .6 * b), reach=(-4.4 - 1.0 * b, 4.6 + .8 * b), feet=((8.0, 0), (7.0, 0)), wings=int(i > 1), dirt=[(1.6 - i * 1.3, 37.4 - (i % 3) * 2.2), (13.4 - i, 38.4 - (i + 1) % 3 * 2.0)])
        g(f'lift{i}up', lean=50 - 7 * (i % 2), head=8, hip=(0, 1.8 - .5 * (i % 2)), feet=((1.4, 0), (-1.4, 0)), dirt=[(5.2 - i, 38.4 - (i % 3) * 1.6), (31 + i, 38.6 - (i + 1) % 3 * 1.4)])
    # happy after a good drop
    g('crouch', hip=(0, 3.4), lean=8, head=-4); g('hop', wings=1, feet=((-1.5, 4.2), (-2.0, 4.2)), hip=(0, -1.0), head=-8)
    for i in range(2): g(f'puff{i}', puff=i, lean=(-5, 5)[i], head=(6, -6)[i], hip=(0, .6))
    g('pull0', **worm(.5, lean=54, head=8, hip=(0, 2.0))); g('pull1', **worm(1.3, lean=44, head=8, hip=(0, 1.5)))
    g('pull2', **worm(-1.3, lean=40, head=8, hip=(0, 1.3))); g('pull3', **worm(.3, lean=26, head=4, hip=(0, .8)))
    g('pop', **dangle(2.4, 10, lean=8)); g('worm0', **dangle(1.6, 10)); g('worm1', **dangle(-1.6, 10))
    g('gulp0', **dangle(1.2, 6.5, head=-22)); g('gulp1', **dangle(.4, 3.0, head=-34)); g('gulp2', head=-34); g('gulp3', head=-15)
    P.update(acts.export()[0])                  # the 22 scenes he plays when left alone
    return P

def job(a):
    name, spec, sc = a
    s = c.ground(**spec[1]) if spec[0] == 'ground' else getattr(c, spec[0])(*spec[1:])
    return (name, sc) + c.render(s, sc)

def sheet(items, sc):
    items = sorted(items, key=lambda r: -r[2].height); W = int(64 * sc * 9); x = y = row = 0; lines = []; spots = []
    for n, _, im, *at in items:
        if x + im.width > W: x, y, row = 0, y + row, 0
        spots.append((im, x, y)); lines.append(f'{n} {x} {y} {im.width} {im.height} ' + ' '.join(map(str, at))); x += im.width; row = max(row, im.height)
    S = Image.new('RGBA', (W, y + row)); [S.paste(im, (x, y)) for im, x, y in spots]
    n = str(int(32 * sc)); S.save(os.path.join(OUT, n + '.png'), optimize=True); open(os.path.join(OUT, n + '.txt'), 'w', newline='\n').write('\n'.join(lines))
    return S.size

def ico(R):
    """Tray and program icon: the resting crow, centred."""
    out = b''; blobs = []
    for px, sc in ((16, 1), (32, 1), (48, 1.5), (64, 2)):
        im = R['sit', sc if px > 16 else 4][2]; k = min(px / im.width, px / im.height, 99)
        if px == 16: im = im.resize((round(im.width * k), round(im.height * k)), Image.LANCZOS)
        C = Image.new('RGBA', (px, px)); C.paste(im, ((px - im.width) // 2, (px - im.height) // 2)); b = io.BytesIO(); C.save(b, 'PNG'); blobs.append((px, b.getvalue()))
    off = 6 + 16 * len(blobs); d = struct.pack('<HHH', 0, 1, len(blobs))
    for px, b in blobs: d += struct.pack('<BBBBHHII', px, px, 0, 0, 1, 32, len(b), off); off += len(b)
    open(os.path.join(OUT, 'crow.ico'), 'wb').write(d + b''.join(b for _, b in blobs))

if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True); P = poses()
    only = tuple(sys.argv[1:]); keep = {}
    if only:
        for sc in SCALES:
            f = os.path.join(OUT, str(int(32 * sc))); S = Image.open(f + '.png').convert('RGBA')
            for l in open(f + '.txt'):
                n, *v = l.split(); x, y, w, h, *at = map(int, v)
                if n in P and not n.startswith(only): keep[n, sc] = (n, sc, S.crop((x, y, x + w, y + h)), *at)
    todo = [(n, s, sc) for sc in SCALES for n, s in P.items() if (n, sc) not in keep]
    with Pool(min(8, max(2, os.cpu_count() // 2))) as p: res = p.map(job, todo, chunksize=6) + list(keep.values())
    R = {(r[0], r[1]): r for r in res}
    for sc in SCALES: print(int(32 * sc), 'px pointer:', len(P), 'poses, sheet', sheet([r for r in res if r[1] == sc], sc), 'resting beak', R['sit', sc][5:7], 'bowed beak', R['bow', sc][5:7])
    ico(R)
    open(os.path.join(OUT, 'acts.txt'), 'w', newline='\n').write('\n'.join(acts.export()[1]))
