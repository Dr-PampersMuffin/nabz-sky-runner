"""GREYMERE tiling textures (Fog and Below versions), painted procedurally.  -> greymere/Assets/Greymere/Resources/Tex"""
import os, numpy as np
from PIL import Image, ImageFilter
OUT = os.path.join(os.path.dirname(__file__), "../../greymere/Assets/Greymere/Resources/Tex")
os.makedirs(OUT, exist_ok=True)
R = np.random.default_rng(4)
S = 512

def fbm(n=S, oct=6, base=4, seed=None):
    r = np.random.default_rng(seed) if seed is not None else R
    acc = np.zeros((n, n)); amp = 1.0
    for o in range(oct):
        s = base * 2 ** o
        g = r.random((s, s))
        g = np.tile(g, (2, 2))     # tile so the upscale wraps
        im = Image.fromarray((g * 255).astype(np.uint8)).resize((n * 2, n * 2), Image.BICUBIC)
        a = np.asarray(im).astype(float)[n // 2: n // 2 + n, n // 2: n // 2 + n] / 255
        acc += a * amp; amp *= 0.5
    acc -= acc.min(); return acc / acc.max()

def save(name, rgb):
    Image.fromarray((np.clip(rgb, 0, 1) * 255).astype(np.uint8)).save(os.path.join(OUT, name + ".png"))
    print("tex", name)

def col(c): return np.array(c, float)[None, None, :]
yy, xx = np.mgrid[0:S, 0:S] / S

# wet asphalt
n = fbm(); n2 = fbm(base=16)
a = col([0.16, 0.16, 0.17]) * (0.7 + 0.5 * n[..., None]) + (n2[..., None] > 0.82) * 0.06
puddle = fbm(base=2, oct=3) > 0.62
a = np.where(puddle[..., None], a * 0.55 + col([0.05, 0.06, 0.07]), a)
save("asphalt", a)
# siding (wood boards, peeling paint)
board = (np.sin(yy * np.pi * 16) > 0.92)[..., None]
paint = col([0.62, 0.64, 0.6]) * (0.75 + 0.3 * fbm()[..., None])
peel = (fbm(base=8) > 0.66)[..., None]
s = np.where(peel, col([0.32, 0.26, 0.2]) * (0.7 + 0.4 * fbm(base=32)[..., None]), paint)
s = np.where(board, s * 0.45, s); s *= (1 - 0.35 * (yy[..., None] ** 3) * fbm(base=4)[..., None])   # damp stains rising
save("siding", s)
# brick
by = (yy * 16) % 1; bx = (xx * 8 + 0.5 * (np.floor(yy * 16) % 2)) % 1
mortar = ((by < 0.08) | (bx < 0.04))[..., None]
b = col([0.42, 0.2, 0.16]) * (0.7 + 0.45 * fbm(base=16)[..., None]); b = np.where(mortar, col([0.35, 0.33, 0.3]), b)
save("brick", b * (0.85 + 0.2 * fbm()[..., None]))
# hospital tile (walls and floors)
ty = (yy * 10) % 1; tx = (xx * 10) % 1; grout = ((ty < 0.05) | (tx < 0.05))[..., None]
tl = col([0.78, 0.82, 0.78]) * (0.85 + 0.15 * fbm(base=32)[..., None]); tl = np.where(grout, col([0.38, 0.4, 0.37]), tl)
dirt = fbm(base=4)[..., None]; tl *= 1 - 0.45 * np.clip(dirt - 0.45, 0, 1) * 2
save("tile", tl)
# wallpaper (faded vertical pattern, water damage)
patt = 0.5 + 0.5 * np.sin(xx * np.pi * 24) * np.sin(yy * np.pi * 12 + np.sin(xx * np.pi * 12) * 2)
wp = col([0.55, 0.5, 0.38]) * (0.8 + 0.2 * patt[..., None])
stain = np.clip((fbm(base=4) - 0.5) * 3, 0, 1)[..., None]
wp = wp * (1 - stain * 0.5) + col([0.3, 0.25, 0.12]) * stain * 0.4
save("wallpaper", wp)
# concrete
save("concrete", col([0.45, 0.45, 0.44]) * (0.65 + 0.45 * fbm()[..., None]) * (0.9 + 0.1 * fbm(base=64)[..., None]))
# wood floor / counter
plank = (np.sin(xx * np.pi * 10) > 0.95)[..., None]
grain = 0.5 + 0.5 * np.sin(yy * 80 + fbm(base=8) * 12)
w = col([0.32, 0.2, 0.12]) * (0.7 + 0.3 * grain[..., None]); w = np.where(plank, w * 0.4, w)
save("wood", w)

# ---------------- the Below
# rust: corroded steel with weeping streaks
rn = fbm(); st = fbm(base=32)
rust = col([0.36, 0.13, 0.06]) * (0.5 + 0.8 * rn[..., None])
streak = np.clip(np.sin(xx * 150 + fbm(base=8) * 20) * 0.5 + 0.5, 0, 1) ** 8 * (yy * 1.2)
rust = rust * (1 - 0.6 * streak[..., None]) + col([0.12, 0.02, 0.01]) * streak[..., None] * 0.6
rust += (st[..., None] > 0.8) * col([0.25, 0.12, 0.03])
save("rust", rust)
# flesh wall: veined meat grown through the walls
f = fbm(base=6); v = fbm(base=12, seed=9)
veins = np.clip(1 - np.abs(v - 0.5) * 14, 0, 1)
flesh = col([0.42, 0.1, 0.1]) * (0.55 + 0.6 * f[..., None]) + col([0.25, 0.02, 0.06]) * veins[..., None]
flesh = flesh * (1 - 0.5 * veins[..., None]) + col([0.6, 0.5, 0.35]) * (f[..., None] > 0.82) * 0.3   # fat
save("flesh", flesh)
# grate floor: diamond grate over black water
gx = np.abs(((xx + yy) * 24) % 1 - 0.5); gy = np.abs(((xx - yy) * 24) % 1 - 0.5)
bar = ((gx < 0.12) | (gy < 0.12))[..., None]
grate = np.where(bar, rust * 1.2, col([0.01, 0.01, 0.015]) + col([0.04, 0.05, 0.06]) * fbm(base=8)[..., None])
save("grate", grate)
# wet rotten wallpaper (Below version of the wallpaper)
save("wallpaper_rot", wp * 0.35 + rust * 0.4 + flesh * 0.25 * (fbm(base=3)[..., None] > 0.55))
# blood-stained tile
blood = np.clip((fbm(base=3, seed=2) - 0.55) * 4, 0, 1)[..., None]
save("tile_rot", tl * 0.35 * (1 - blood) + col([0.25, 0.01, 0.01]) * blood + rust * 0.3)

# ---------------- creature skins
skin = col([0.52, 0.58, 0.52]) * (0.6 + 0.45 * fbm(base=8)[..., None])
mott = fbm(base=24)[..., None]
skin = skin * (1 - 0.25 * (mott > 0.7)) + col([0.25, 0.32, 0.3]) * (mott > 0.78) * 0.5
sv = np.clip(1 - np.abs(fbm(base=10, seed=5) - 0.5) * 18, 0, 1)[..., None]
save("skin_drowned", skin * (1 - 0.4 * sv) + col([0.2, 0.15, 0.3]) * sv * 0.4)
gown = col([0.7, 0.72, 0.66]) * (0.75 + 0.3 * fbm(base=8)[..., None]); gb = np.clip((fbm(base=4, seed=7) - 0.6) * 4, 0, 1)[..., None]
save("gown", gown * (1 - gb) + col([0.3, 0.05, 0.03]) * gb)
oil = col([0.22, 0.2, 0.1]) * (0.6 + 0.6 * fbm(base=16)[..., None]); save("oilskin", oil)

# ---------------- the sewers
by = (yy * 20) % 1; bx = (xx * 10 + 0.5 * (np.floor(yy * 20) % 2)) % 1
mortar = ((by < 0.1) | (bx < 0.05))[..., None]
sb = col([0.3, 0.22, 0.16]) * (0.6 + 0.5 * fbm(base=16, seed=21)[..., None]); sb = np.where(mortar, col([0.12, 0.12, 0.1]), sb)
slime = np.clip((fbm(base=6, seed=22) - 0.45) * 2.5, 0, 1)[..., None] * np.clip(1.3 - yy[..., None] * 1.4, 0, 1)
sb = sb * (1 - slime) + col([0.12, 0.2, 0.08]) * slime * (0.7 + 0.5 * fbm(base=32, seed=23)[..., None])
save("sewer_brick", sb)
sl = col([0.09, 0.1, 0.05]) * (0.6 + 0.6 * fbm(base=8, seed=24)[..., None]) + (fbm(base=32, seed=25)[..., None] > 0.85) * col([0.1, 0.09, 0.04])
save("sludge", sl)
bl = col([0.32, 0.01, 0.01]) * (0.55 + 0.6 * fbm(base=8, seed=26)[..., None]) + col([0.15, 0.0, 0.0]) * (fbm(base=24, seed=27)[..., None] > 0.7)
save("blood", bl)
cw = col([0.35, 0.34, 0.3]) * (0.6 + 0.45 * fbm(base=8, seed=28)[..., None]) * (1 - 0.4 * slime)
save("sewer_floor", cw)
bone = col([0.85, 0.8, 0.68]) * (0.75 + 0.3 * fbm(base=16, seed=29)[..., None]); save("bone", bone)
chit = col([0.12, 0.08, 0.05]) * (0.6 + 0.6 * fbm(base=12, seed=30)[..., None]) + (fbm(base=40, seed=31)[..., None] > 0.82) * col([0.2, 0.15, 0.08]); save("chitin", chit)
