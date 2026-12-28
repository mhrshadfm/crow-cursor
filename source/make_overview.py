"""Previews from CrowTest: "pointers rows.txt out.png" (every pointer) or "acts rows.txt out.gif [sheet.png]" (everything he does while the mouse rests)
or "rest rows.txt out.gif seconds" (one stretch of him alone, from CrowTest showrest)."""
import sys, os
from PIL import Image, ImageDraw, ImageFont
H = os.path.dirname(os.path.abspath(__file__)); S = Image.open(H + '/sprites/64.png').convert('RGBA'); A = {}
for l in open(H + '/sprites/64.txt'):
    n, *v = l.split(); v = list(map(int, v)); A[n] = (S.crop((v[0], v[1], v[0]+v[2], v[1]+v[3])), v[4], v[5])
font = lambda size, bold=False: ImageFont.truetype('segoeuib.ttf' if bold else 'segoeui.ttf', size); BG, CELL, INK = (38, 58, 84), (52, 78, 112), (255, 255, 255)
def put(f, r, x, y):
    right = r[3] == '1'
    for n, dx, dy in ((r[6], r[7], r[8]), (r[2], r[4], r[5]), (r[9], r[10], r[11])):
        if n == '-': continue
        im, ox, oy = A[n]
        if right: im = im.transpose(0); ox = 1 - ox - im.width
        f.paste(im, (x + int(dx) + ox, y + int(dy) + oy), im)
rows = [l.rstrip('\n').split('|') for l in open(sys.argv[2], encoding='utf-8')]; names = list(dict.fromkeys(r[0] for r in rows))
if sys.argv[1] == 'pointers':
    W, HH, cols = 226, 138, 5; lines = -(-len(names) // cols); f = Image.new('RGB', (cols * (W + 6) + 6, lines * (HH + 6) + 6), BG); d = ImageDraw.Draw(f)
    for i, n in enumerate(names):
        x, y = 6 + i % cols * (W + 6), 6 + i // cols * (HH + 6); d.rounded_rectangle([x, y, x + W, y + HH], 8, fill=CELL); d.text((x + W / 2, y + HH - 14), n, font=font(14, True), fill=INK, anchor='mm'); a, b = [r for r in rows if r[0] == n]
        for r, px, py in ((a, 32, 62), (b, 190, 58)): put(f, r, x + px, y + py); d.ellipse([x + px - 2, y + py - 2, x + px + 2, y + py + 2], fill=(255, 92, 92))
    f.save(sys.argv[3]); print(len(names), 'pointers', f.size)
elif sys.argv[1] == 'rest':
    W, HH, end = 640, 160, int(float(sys.argv[4]) * 1000); F, D = [], []; rows = [r for r in rows if int(r[1]) < end]
    for r, after in zip(rows, rows[1:] + [['', end]]):
        f = Image.new('RGB', (W, HH), CELL); d = ImageDraw.Draw(f); d.rectangle([0, 113, W, HH], fill=BG); d.text((W / 2, 141), 'The mouse is not moving', font=font(14), fill=INK, anchor='mm')
        put(f, r, W // 2, 72); F.append(f); D.append(int(after[1]) - int(r[1]))
    pal = Image.new('RGB', (W * 6, HH * 10)); [pal.paste(F[len(F) * k // 60], (k % 6 * W, k // 6 * HH)) for k in range(60)]; pal = pal.quantize(128, method=Image.Quantize.MAXCOVERAGE, dither=0); G = [f.quantize(palette=pal, dither=0) for f in F]
    G[0].save(sys.argv[3], save_all=True, append_images=G[1:], duration=[max(20, round(t / 10) * 10) for t in D], loop=0, disposal=1); print(len(F), 'frames', sum(D) / 1000, 's', os.path.getsize(sys.argv[3]) // 1024, 'KB')
else:
    W, HH, cols, MS = 172, 150, 6, 60; by = {n: [r for r in rows if r[0] == n] for n in names}; far = max(int(r[1]) for r in rows) + 500; N = far // MS; lines = -(-(len(names) + 1) // cols); F = []
    def reach(r):                                                       # how far a frame goes left and right of the click point
        e = []
        for n, dx in ((r[6], r[7]), (r[2], r[4]), (r[9], r[10])):
            if n != '-': im, ox, _ = A[n]; b = im.getbbox() or (0, 0, 1, 1); l, h = (1 - ox - b[2], 1 - ox - b[0]) if r[3] == '1' else (ox + b[0], ox + b[2]); e += [int(dx) + l, int(dx) + h]
        return min(e), max(e)
    mid = {n: (W - min(e[0] for e in q) - max(e[1] for e in q)) // 2 for n in names for q in [[reach(r) for r in by[n]]]}
    base = Image.new('RGB', (cols * (W + 4) + 4, lines * (HH + 4) + 4), BG); d = ImageDraw.Draw(base); spot = []
    for i, n in enumerate(names + ['']):
        x, y = 4 + i % cols * (W + 4), 4 + i // cols * (HH + 4); spot.append((x, y)); d.rounded_rectangle([x, y, x + W, y + HH], 8, fill=CELL if n else (30, 46, 68)); words, two = n.split(), ['']
        for w in words:
            if d.textlength(two[-1] + ' ' + w, font=font(12, True)) > W - 12: two.append('')
            two[-1] = (two[-1] + ' ' + w).strip()
        for k, t in enumerate(two if n else ['23 things he does', 'while the mouse rests', '', 'Tray menu:', '"When the mouse rests"']): d.text((x + W / 2, y + (HH - 8 - 15 * (len(two) - k - .5) if n else 36 + 19 * k)), t, font=font(12, True), fill=INK, anchor='mm')
    for t in range(0, N * MS, MS):
        f = base.copy()
        for n, (x, y) in zip(names, spot):
            q = by[n]; end = int(q[-1][1]) + 700; u = t % end if t // end < N * MS // end or end > N * MS else 10 ** 9; cell = f.crop((x, y, x + W, y + HH)); put(cell, [r for r in q if int(r[1]) <= u][-1], mid[n], 66); f.paste(cell, (x, y))
        F.append(f)
    mix = Image.new('RGB', (F[0].width, F[0].height * 12)); [mix.paste(F[k * (len(F) - 1) // 24], (0, k * F[0].height)) for k in range(12)]; pal = mix.quantize(256, method=Image.Quantize.MAXCOVERAGE, dither=0); G = [f.quantize(palette=pal, dither=0) for f in F]; G[0].save(sys.argv[3], save_all=True, append_images=G[1:], duration=MS, loop=0, optimize=True, disposal=1); print(len(names), 'acts', len(F), 'frames', N * MS / 1000, 's', F[0].size, os.path.getsize(sys.argv[3]) // 1024, 'KB')
    if len(sys.argv) > 4:
        w, h = F[0].size; T = Image.new('RGB', (w * 2, h * 2)); [T.paste(F[j], (k % 2 * w, k // 2 * h)) for k, j in enumerate((14, 34, 58, 90))]; T.save(sys.argv[4])
