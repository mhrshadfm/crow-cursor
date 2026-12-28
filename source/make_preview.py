"""Turns two simulated sessions (CrowTest demo <file> [beak]) into preview.gif: carrying with the feet and with the beak."""
import sys, os
from PIL import Image, ImageDraw, ImageFont
H = os.path.dirname(os.path.abspath(__file__)); S = Image.open(H + '/sprites/64.png'); A = {}
for l in open(H + '/sprites/64.txt'):
    n, *v = l.split(); v = list(map(int, v)); A[n] = (S.crop((v[0], v[1], v[0]+v[2], v[1]+v[3])), *v[4:8])
font = ImageFont.truetype('segoeui.ttf', 14); W, HH = 460, 300
def aa(w, h, draw):
    im = Image.new('RGBA', (w * 4, h * 4)); draw(ImageDraw.Draw(im)); return im.resize((w, h), Image.LANCZOS)
def page(d):
    d.polygon([(8, 8), (92, 8), (128, 44), (128, 168), (8, 168)], fill=(250, 250, 252), outline=(120, 135, 160), width=5); d.polygon([(92, 8), (92, 44), (128, 44)], fill=(200, 212, 232))
    for y in (72, 96, 120): d.line([(30, y), (106, y)], fill=(150, 165, 190), width=7)
def folder(d):
    d.rounded_rectangle([8, 20, 120, 90], 12, fill=(214, 160, 48)); d.rounded_rectangle([8, 44, 248, 196], 14, fill=(250, 200, 88))
FILE, FOLDER = aa(34, 44, page), aa(64, 52, folder)
def film(path, title):
    bg = Image.new('RGB', (W, HH), (52, 78, 112)); d = ImageDraw.Draw(bg); d.text((W // 2, 18), title, font=font, fill='white', anchor='mm')
    bg.paste(FOLDER, (368, 168), FOLDER); d.text((400, 232), 'Photos', font=font, fill='white', anchor='mm'); out, at, gone, had = [], (90, 215), False, False
    for l in open(path):
        t, x, y, text, down, n, r, X, Y, held = l.split(); x, y, r, X, Y = int(x), int(y), int(r), int(X), int(Y); f = bg.copy()
        if held == '1' and down == '1': at = (x, y); had = True
        elif had and down == '0': gone = True
        if not gone: f.paste(FILE, (at[0] - 17, at[1] - 8), FILE)
        im, ox, oy, bx, by = A[n]
        if r: im = im.transpose(0); ox = 1 - ox - im.width
        f.paste(im, (x + X + ox, y + Y + oy), im); out.append(f)
    return out
a, b = film(sys.argv[1], 'With his feet'), film(sys.argv[2], 'With his beak'); n = max(len(a), len(b)); F, D = [], []
for i in range(n):
    f = Image.new('RGB', (W * 2 + 6, HH), (30, 44, 64)); f.paste(a[min(i, len(a) - 1)], (0, 0)); f.paste(b[min(i, len(b) - 1)], (W + 6, 0))
    if F and F[-1].tobytes() == f.tobytes(): D[-1] += 30
    else: F.append(f); D.append(30)
F[0].save(sys.argv[3], save_all=True, append_images=F[1:], duration=D, loop=0); print(len(F), 'frames', sum(D) / 1000, 's', os.path.getsize(sys.argv[3]) // 1024, 'KB')
if len(sys.argv) > 4:
    T = Image.new('RGB', (4 * 620, 4 * 202))
    for j in range(16): T.paste(F[min(len(F) - 1, 20 + j * (len(F) - 40) // 15)].resize((616, 200)), ((j % 4) * 620, (j // 4) * 202))
    T.save(sys.argv[4])
