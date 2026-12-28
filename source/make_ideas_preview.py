"""Turns CrowTest show <file> into a preview: show.txt out.gif sheet.png|- panel numbers, e.g. 5 0 6 (more than four: two rows and a note about the menu)."""
import sys, os, math
from PIL import Image, ImageDraw, ImageFont
H = os.path.dirname(os.path.abspath(__file__)); S = Image.open(H + '/sprites/64.png'); A = {}
for l in open(H + '/sprites/64.txt'):
    n, *v = l.split(); v = list(map(int, v)); A[n] = (S.crop((v[0], v[1], v[0]+v[2], v[1]+v[3])), v[4], v[5])
font, bold = ImageFont.truetype('segoeui.ttf', 13), ImageFont.truetype('segoeuib.ttf', 14); W, HH = 300, 210; BG, INK = (52, 78, 112), (255, 255, 255)
def aa(w, h, draw):
    im = Image.new('RGBA', (w * 4, h * 4)); draw(ImageDraw.Draw(im)); return im.resize((w, h), Image.LANCZOS)
def page(d):
    d.polygon([(8, 8), (92, 8), (128, 44), (128, 168), (8, 168)], fill=(250, 250, 252), outline=(120, 135, 160), width=5); d.polygon([(92, 8), (92, 44), (128, 44)], fill=(200, 212, 232))
    for y in (72, 96, 120): d.line([(30, y), (106, y)], fill=(150, 165, 190), width=7)
def folder(d): d.rounded_rectangle([8, 20, 120, 90], 12, fill=(214, 160, 48)); d.rounded_rectangle([8, 44, 248, 196], 14, fill=(250, 200, 88))
FILE, FOLDER = aa(34, 44, page), aa(64, 52, folder); T = ['1  Says no, or carries a +', '2  Happy landing', '3  Pulls window edges', '4  Gets tired', '5  Loses a feather', 'Top edge: held in his feet', 'Magnifying glass']
PICK = [int(v) for v in sys.argv[4:]] or [0, 1, 2, 3, 4]
if len(PICK) < 5: T[0] = 'New signs: no, and copy'
def paste(f, n, x, y, right, alpha=1):
    im, ox, oy = A[n]
    if right: im = im.transpose(0); ox = 1 - ox - im.width
    if alpha < 1: im = im.copy(); im.putalpha(im.getchannel('A').point(lambda v: int(v * alpha)))
    f.paste(im, (x + ox, y + oy), im)
def photo():
    im = Image.new('RGB', (880, 560), (150, 205, 240)); d = ImageDraw.Draw(im); d.ellipse([640, 60, 760, 180], fill=(255, 224, 120)); d.polygon([(0, 420), (230, 190), (470, 420)], fill=(116, 150, 176)); d.polygon([(300, 430), (560, 240), (880, 430)], fill=(92, 128, 156)); d.rectangle([0, 400, 880, 560], fill=(120, 178, 104))
    d.rectangle([250, 330, 410, 460], fill=(236, 226, 206)); d.polygon([(230, 335), (330, 255), (430, 335)], fill=(190, 84, 70)); d.rectangle([312, 390, 350, 460], fill=(120, 80, 60)); d.rectangle([268, 350, 300, 382], fill=(120, 170, 205)); d.rectangle([362, 350, 394, 382], fill=(120, 170, 205))
    for x in (560, 640, 740): d.rectangle([x - 7, 400, x + 7, 450], fill=(110, 82, 60)); d.ellipse([x - 42, 320, x + 42, 414], fill=(74, 136, 80))
    return im
PHOTO, zoomed = photo(), 1.0
rows = [[] for _ in T]
for l in open(sys.argv[1]): v = l.split(); rows[int(v[0])].append(v)
N = max(len(rows[p]) for p in PICK); film = []
for p in PICK:
    R = rows[p]
    out, at, held, plumes, shed = [], (50, 130), False, [], 0
    for v in R:
        t, x, y, down = map(int, v[1:5]); f = Image.new('RGB', (W, HH), BG); d = ImageDraw.Draw(f); d.text((12, 10), T[p], font=bold, fill=INK); mark = int(v[19])
        if p == 0:
            d.rounded_rectangle([105, 62, 192, 160], 8, outline=(170, 180, 196), width=2); d.text((148, 172), 'Not allowed', font=font, fill=(205, 213, 226), anchor='mm'); f.paste(FOLDER, (213, 118), FOLDER); d.text((245, 180), 'USB: copy', font=font, fill=INK, anchor='mm')
        if p == 1: f.paste(FOLDER, (208, 128), FOLDER); d.text((240, 190), 'Photos', font=font, fill=INK, anchor='mm')
        if p == 6:
            want = 1.9 if mark == 1 else 1.0; zoomed += (want - zoomed) * .16; w, h = 880 / zoomed, 560 / zoomed; cx, cy = (120 - 40) / 220 * 880, (118 - 42) / 140 * 560; l0, t0 = cx * (1 - 1 / zoomed), cy * (1 - 1 / zoomed)
            f.paste(PHOTO.resize((220, 140), Image.LANCZOS, (l0, t0, l0 + w, t0 + h)), (40, 42)); d.rectangle([39, 41, 260, 182], outline=(230, 236, 246), width=1)
        elif p == 5:
            if v[9] == '1' and down: held = y
            e = held or 140; d.rounded_rectangle([50, e, 250, 204], 6, fill=(246, 248, 252)); d.rounded_rectangle([50, e, 250, e + 18], 6, fill=(196, 208, 226)); d.rectangle([50, e + 12, 250, e + 18], fill=(196, 208, 226))
            for q in range(e + 30, 198, 14): d.line([(62, q), (236, q)], fill=(206, 214, 226), width=5)
        elif p == 2:
            if v[9] == '1' and down: held = x
            e = held or 150; d.rounded_rectangle([20, 60, e, 178], 6, fill=(246, 248, 252)); d.rectangle([20, 72, e, 80], fill=(196, 208, 226)); d.rounded_rectangle([20, 60, e, 78], 6, fill=(196, 208, 226))
            for q in (96, 112, 128, 144): d.line([(32, q), (e - 14, q)], fill=(206, 214, 226), width=5)
        else:
            if v[9] == '1' and down: at = (x, y)
            if mark != 3: f.paste(FILE, (at[0] - 17, at[1] - 8), FILE)
        s = int(v[16])
        if s != shed: shed = s; plumes.append((t, x + int(v[17]), y + int(v[18]), 1 if s % 2 == 0 else -1))
        for b, px, py, way in plumes:
            a = (t - b) / 1000
            if a < 2.8: sw = a * 3.4; paste(f, 'feather%d' % ((round(sw / (2 * math.pi) * 8) + 2) % 8), px + round(way * math.sin(sw) * 34), py + round(a * 80), way > 0, max(0, min(1, (2.8 - a) / .8)))
        r = v[6] == '1'
        if v[10] != '-': paste(f, v[10], x + int(v[11]), y + int(v[12]), r)
        paste(f, v[5], x + int(v[7]), y + int(v[8]), r)
        if v[13] != '-': paste(f, v[13], x + int(v[14]), y + int(v[15]), r)
        out.append(f)
    film.append(out + [out[-1]] * (N - len(out)))
menu = Image.new('RGB', (W, HH), (38, 58, 84)); d = ImageDraw.Draw(menu); d.text((12, 10), 'Choose what to keep', font=bold, fill=INK)
for i, l in enumerate(['Right-click the crow near the clock,', 'then "Little extras". Click one', 'to switch it off or on.', '', 'Your choice is remembered.']): d.text((12, 46 + i * 22), l, font=font, fill=(222, 229, 240))
F = []; tiles = film + ([[menu] * N] if len(PICK) > 4 else []); cols = len(tiles) if len(tiles) < 5 else (len(tiles) + 1) // 2; lines = (len(tiles) + cols - 1) // cols
for i in range(N):
    f = Image.new('RGB', (cols * (W + 4) - 4, lines * (HH + 4) - 4), (24, 36, 54))
    for p, t in enumerate(tiles): f.paste(t[i], ((p % cols) * (W + 4), (p // cols) * (HH + 4)))
    F.append(f)
F[0].save(sys.argv[2], save_all=True, append_images=F[1:], duration=30, loop=0); print(len(F), 'frames', len(F) * .03, 's', os.path.getsize(sys.argv[2]) // 1024, 'KB')
if len(sys.argv) > 3 and sys.argv[3] != '-':
    w, h = F[0].size; T2 = Image.new('RGB', (w * 2, h * 9)); [T2.paste(F[min(N - 1, 3 + j * N // 18)], ((j % 2) * w, (j // 2) * h)) for j in range(18)]; T2.save(sys.argv[3])
