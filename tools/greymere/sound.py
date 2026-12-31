"""GREYMERE sound set: every sound and music loop in the vertical slice, rendered offline.
python3 tools/greymere/sound.py  ->  greymere/Assets/Greymere/Resources/Audio/*.ogg"""
import os, subprocess, numpy as np
from scipy import signal

SR = 32000
OUT = os.path.join(os.path.dirname(__file__), "../../greymere/Assets/Greymere/Resources/Audio")
rng = np.random.default_rng(13)

def N(sec): return int(sec * SR)
def noise(n): return rng.uniform(-1, 1, n)
def lp(x, f, o=2): b, a = signal.butter(o, min(f / (SR / 2), 0.99), "low"); return signal.lfilter(b, a, x)
def hp(x, f, o=2): b, a = signal.butter(o, max(f / (SR / 2), 0.001), "high"); return signal.lfilter(b, a, x)
def bp(x, f0, f1, o=2): b, a = signal.butter(o, [f0 / (SR / 2), min(f1 / (SR / 2), 0.99)], "band"); return signal.lfilter(b, a, x)
def t(n): return np.arange(n) / SR
def norm(x, g=0.9): m = np.abs(x).max(); return x / m * g if m > 0 else x
def fade(x, a=0.01, r=0.05):
    x = x.copy(); na, nr = N(a), N(r)
    if na: x[:na] *= np.linspace(0, 1, na)
    if nr: x[-nr:] *= np.linspace(1, 0, nr)
    return x
def loopseam(x, sec=0.4):
    n = N(sec); y = x[:-n].copy(); k = np.linspace(0, 1, n); y[:n] = y[:n] * k + x[-n:] * (1 - k); return y
def reverb(x, size=1.6, mix=0.35, damp=3000):
    n = N(size); ir = noise(n) * np.exp(-t(n) * 6.5 / size); ir = lp(ir, damp); ir[0] = 0
    wet = signal.fftconvolve(x, ir)[: len(x)]; wet = norm(wet, np.abs(x).max() or 1)
    return x * (1 - mix) + wet * mix
def save(name, x, stereo=False, g=0.9):
    x = norm(np.asarray(x, float), g)
    ch = 2 if stereo else 1
    if stereo and x.ndim == 1: x = np.stack([x, x], 1)
    pcm = (np.clip(x, -1, 1) * 32767).astype("<i2").tobytes()
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-f", "s16le", "-ar", str(SR), "-ac", str(ch), "-i", "-",
                    "-c:a", "libvorbis", "-q:a", "5", os.path.join(OUT, name + ".ogg")], input=pcm, check=True)
    print("wrote", name, f"{len(x) / SR:.1f}s")

def tone(f, n, kind="sine"):
    ph = 2 * np.pi * np.cumsum(np.broadcast_to(f, n)) / SR
    return np.sin(ph) if kind == "sine" else signal.sawtooth(ph)

def bell(f0=110, sec=7):
    n = N(sec); x = np.zeros(n); tt = t(n)
    for r, a, d in [(0.5, 0.6, 0.6), (1, 1, 0.9), (1.19, 0.5, 1.3), (1.5, 0.4, 1.6), (2, 0.35, 2.2), (2.74, 0.25, 3), (3.76, 0.15, 4), (5.4, 0.08, 5)]:
        x += a * np.sin(2 * np.pi * f0 * r * tt + rng.uniform(0, 6)) * np.exp(-tt * d)
    x[:N(0.01)] *= np.linspace(0, 1, N(0.01))
    return reverb(x, 3, 0.4)

def karplus(f, sec, bright=0.4):
    n = N(sec); p = int(SR / f); buf = noise(p) * 0.8; out = np.zeros(n)
    for i in range(n):
        v = buf[i % p]; out[i] = v
        buf[i % p] = (v + buf[(i + 1) % p]) * 0.5 * (0.996 - (1 - bright) * 0.004)
    return out

def mtof(m): return 440 * 2 ** ((m - 69) / 12)

# ------------------------------------------------------------ ambience loops (stereo)
def amb_fog():
    n = N(32); w = lp(noise(n), 400) * (0.6 + 0.4 * np.sin(2 * np.pi * t(n) / 11))
    w += hp(lp(noise(n), 2500), 900) * 0.05
    horn = np.zeros(n)
    for st in (3.0, 19.0):
        k = N(4.5); tt = t(k); e = np.minimum(1, tt / 0.8) * np.exp(-np.maximum(0, tt - 3) * 2)
        h = (tone(73, k, "saw") + tone(73.6, k, "saw")) * e; h = lp(h, 500) * 0.35
        horn[N(st):N(st) + k] += h
    horn = reverb(horn, 4, 0.7, 1500)
    drips = np.zeros(n)
    for _ in range(40):
        p = rng.integers(0, n - N(0.2)); k = N(0.08); f = rng.uniform(900, 2200)
        drips[p:p + k] += np.sin(2 * np.pi * (f + 900 * np.exp(-t(k) * 50)) * t(k)) * np.exp(-t(k) * 60) * rng.uniform(0.05, 0.2)
    drips = reverb(drips, 1.5, 0.5)
    L = w + horn + drips; R = np.roll(w, N(0.3)) + horn * 0.9 + np.roll(drips, N(0.02))
    return np.stack([loopseam(L), loopseam(R)], 1)

def amb_hospital():
    n = N(30); tt = t(n)
    hum = (np.sin(2 * np.pi * 120 * tt) * 0.3 + np.sin(2 * np.pi * 240 * tt) * 0.12) * (0.8 + 0.2 * np.sin(2 * np.pi * 0.3 * tt))
    hum += hp(noise(n), 6000) * 0.01
    knocks = np.zeros(n)
    for st in (6.2, 6.9, 7.3, 21.0, 21.4):
        k = N(0.25); knocks[N(st):N(st) + k] += lp(noise(k), 300) * np.exp(-t(k) * 25) * 0.9
    knocks = reverb(knocks, 2.5, 0.6, 1200)
    room = lp(noise(n), 200) * 0.15
    x = hum * 0.4 + knocks + room
    return np.stack([loopseam(x), loopseam(np.roll(x, N(0.01)))], 1)

def amb_below():
    n = N(32); tt = t(n)
    drone = sum(np.sin(2 * np.pi * f * tt + rng.uniform(0, 6)) * a for f, a in [(41, 0.6), (41.7, 0.5), (55, 0.3), (61.5, 0.25), (82.3, 0.15)])
    drone *= 0.7 + 0.3 * np.sin(2 * np.pi * tt / 7)
    groan = np.zeros(n)
    for st in (4, 17, 25):
        k = N(3.5); tk = t(k); f = 60 + 25 * np.sin(2 * np.pi * tk * 0.4) + rng.uniform(-5, 5)
        g = bp(tone(f, k, "saw") + noise(k) * 0.3, 80, 900) * np.sin(np.pi * tk / tk[-1]) ** 2
        groan[N(st):N(st) + k] += g * 0.8
    groan = reverb(groan, 4, 0.6, 1500)
    water = lp(noise(n), 700) * (0.5 + 0.5 * np.sin(2 * np.pi * tt * 0.23) ** 2) * 0.4
    hymn = np.zeros(n)   # a distorted hymn line, far away, slowed
    for i, m in enumerate([52, 55, 57, 55, 52, 50, 52, 0, 57, 59, 60, 59, 57, 55, 57, 0]):
        if not m: continue
        k = N(1.8); st = N(1 + i * 1.9)
        if st + k > n: break
        tk = t(k); v = sum(np.sin(2 * np.pi * mtof(m - 12) * h * tk) / h for h in (1, 2, 3, 4)) * np.sin(np.pi * tk / tk[-1])
        hymn[st:st + k] += v
    hymn = reverb(lp(hymn, 900), 5, 0.8, 900) * 0.25
    x = drone * 0.5 + groan + water + hymn
    return np.stack([loopseam(x), loopseam(np.roll(x, N(0.25)))], 1)

# ------------------------------------------------------------ loops (mono, spatial)
def radio_static():
    n = N(4); x = bp(noise(n), 300, 5000) * 0.6
    for _ in range(60):
        p = rng.integers(0, n - 400); x[p:p + rng.integers(20, 300)] += noise(1)[0] * 2
    x *= 0.7 + 0.3 * np.abs(lp(noise(n), 6)) * 4
    return loopseam(x, 0.2)
def wick_loop():
    n = N(3); x = np.zeros(n)
    for _ in range(260):
        p = rng.integers(0, n - 300); k = rng.integers(30, 250); x[p:p + k] += hp(noise(k), 2000) * np.exp(-np.arange(k) / 40) * rng.uniform(0.2, 1)
    x += lp(noise(n), 250) * 0.3
    return loopseam(x, 0.2)
def scrape_loop():
    n = N(3); tt = t(n)
    x = bp(noise(n), 1200, 6000) * (0.5 + 0.5 * np.abs(np.sin(2 * np.pi * 0.7 * tt)))
    x += np.sin(2 * np.pi * (2400 + 200 * np.sin(2 * np.pi * 3 * tt)) * tt) * 0.08 * (np.sin(2 * np.pi * 0.7 * tt) > 0.3)
    return loopseam(reverb(x, 1.2, 0.3))
def breath_loop():
    n = N(2.4); tt = t(n)
    env = np.concatenate([np.sin(np.linspace(0, np.pi, N(1.0))) ** 1.5, np.zeros(N(0.2)), np.sin(np.linspace(0, np.pi, N(1.0))) ** 2, np.zeros(N(0.2))])[:n]
    x = bp(noise(n), 500, 3500) * env
    x[:N(1.0)] = bp(x[:N(1.0)], 900, 4000)
    return x
def gurgle():
    n = N(2.2); tt = t(n); f = 90 + 40 * np.sin(2 * np.pi * 7 * tt) + 30 * lp(noise(n), 20) * 10
    x = bp(tone(f, n, "saw"), 150, 1600) + bp(noise(n), 200, 1200) * 0.5
    bub = np.zeros(n)
    for _ in range(25):
        p = rng.integers(0, n - 2000); k = N(0.04); bub[p:p + k] += np.sin(2 * np.pi * rng.uniform(200, 600) * t(k) * (1 + 3 * t(k))) * np.exp(-t(k) * 80)
    return fade(reverb(x * np.sin(np.pi * tt / tt[-1]) + bub, 0.8, 0.3), 0.05, 0.3)
def heartbeat():
    n = N(0.9); x = np.zeros(n)
    for st, g in ((0, 1), (0.24, 0.7)):
        k = N(0.3); tk = t(k); x[N(st):N(st) + k] += np.sin(2 * np.pi * (40 + 50 * np.exp(-tk * 25)) * tk) * np.exp(-tk * 12) * g
    return x

# ------------------------------------------------------------ one shots
def step(i):
    n = N(0.32); x = lp(noise(n), 900 + i * 200) * np.exp(-t(n) * 22)
    sp = bp(noise(n), 1500, 6000) * np.exp(-np.maximum(0, t(n) - 0.03) * 30) * 0.4 * (t(n) > 0.02)
    return fade(x + sp, 0.002, 0.05)
def stinger():
    n = N(4); tt = t(n)
    hit = sum(tone(f * (1 + 0.04 * np.sin(2 * np.pi * 6 * tt)), n, "saw") for f in (233, 247, 262, 466, 494, 523, 988, 1047)) / 8
    hit = bp(hit, 200, 7000) * np.exp(-tt * 1.2)
    sub = np.sin(2 * np.pi * (35 + 60 * np.exp(-tt * 6)) * tt) * np.exp(-tt * 1.5) * 1.5
    scr = bp(noise(n), 2000, 9000) * np.exp(-tt * 3) * 0.6
    return fade(reverb(hit + sub + scr, 3, 0.4), 0.001, 0.4)
def scream():
    n = N(2.4); tt = t(n); f = 520 + 380 * np.sin(np.pi * tt / tt[-1]) + 40 * np.sin(2 * np.pi * 11 * tt)
    v = sum(np.sin(2 * np.pi * np.cumsum(f * h) / SR) / h for h in (1, 2, 3, 5)) + noise(n) * 0.4
    v = bp(v, 400, 6000) * np.sin(np.pi * tt / tt[-1]) ** 0.5
    v = np.tanh(v * 3)
    return fade(reverb(v, 2, 0.35), 0.01, 0.3)
def whisper(seed):
    r = np.random.default_rng(seed); n = N(3); x = np.zeros(n)
    for i in range(14):
        k = N(r.uniform(0.08, 0.25)); st = N(0.1 + i * 0.2)
        if st + k > n: break
        f0 = r.uniform(700, 2600); x[st:st + k] += bp(noise(k), f0, f0 * 1.8) * np.sin(np.linspace(0, np.pi, k))
    return fade(reverb(x, 1, 0.25), 0.05, 0.2)
def door_creak():
    n = N(2.2); tt = t(n); f = 220 + 160 * np.sin(2 * np.pi * 0.35 * tt) + 30 * np.sin(2 * np.pi * 9 * tt)
    x = np.zeros(n); ph = np.cumsum(f) / SR
    pulses = (np.sin(2 * np.pi * ph) > 0.97).astype(float)
    x = bp(lp(pulses, 4000), 300, 3500) + bp(noise(n), 800, 2500) * 0.05
    return fade(reverb(x, 1, 0.3), 0.05, 0.3)
def slam():
    n = N(2); x = lp(noise(n), 500) * np.exp(-t(n) * 14) + np.sin(2 * np.pi * 60 * t(n)) * np.exp(-t(n) * 10)
    return reverb(x, 2.5, 0.5, 1500)
def bulb_pop():
    n = N(1.2); x = hp(noise(n), 2500) * np.exp(-t(n) * 40) + np.sin(2 * np.pi * 3000 * t(n)) * np.exp(-t(n) * 60) * 0.5
    tink = np.zeros(n)
    for _ in range(8):
        p = rng.integers(N(0.05), n - N(0.1)); k = N(0.05); tink[p:p + k] += np.sin(2 * np.pi * rng.uniform(4000, 7000) * t(k)) * np.exp(-t(k) * 70) * 0.3
    return reverb(x + tink, 1.2, 0.3)
def hit_flesh():
    n = N(0.6); x = lp(noise(n), 700) * np.exp(-t(n) * 18) + np.sin(2 * np.pi * 80 * t(n)) * np.exp(-t(n) * 20)
    sq = bp(noise(n), 300, 1500) * np.exp(-np.maximum(0, t(n) - 0.05) * 9) * 0.5 * (t(n) > 0.04)
    return fade(x + sq, 0.001, 0.1)
def hit_metal():
    n = N(1.5); tt = t(n); x = sum(np.sin(2 * np.pi * f * tt) * np.exp(-tt * d) for f, d in [(523, 4), (1340, 6), (2210, 8), (3720, 10)])
    return reverb(x + hp(noise(n), 3000) * np.exp(-tt * 50), 1.5, 0.3)
def defib():
    n = N(1.4); tt = t(n)
    whine = np.sin(2 * np.pi * np.cumsum(800 + 3000 * tt) / SR) * (tt < 0.8) * 0.3
    zap = (hp(noise(n), 1500) * 1.2 + np.sin(2 * np.pi * 50 * tt) * 0.8) * (tt > 0.8) * np.exp(-np.maximum(0, tt - 0.8) * 9)
    return fade(whine + zap, 0.01, 0.1)
def shift_rise():
    n = N(8); tt = t(n)
    x = sum(np.sin(2 * np.pi * np.cumsum(f * (1 + tt / 8 * 0.5)) / SR) for f in (55, 58.3, 82.4, 110)) * (tt / 8) ** 2
    x += bp(noise(n), 100, 2000) * (tt / 8) ** 3 * 0.6
    return fade(reverb(x, 3, 0.4), 0.5, 0.05)
def grab():
    n = N(0.8); x = lp(noise(n), 1200) * np.exp(-t(n) * 8) + bp(noise(n), 2000, 5000) * np.exp(-t(n) * 30)
    return fade(x, 0.001, 0.2)
def cassette_voice():
    # "come back for her": no voice actor yet, so a pitched, warped whisper with a tape wobble
    n = N(3.2); tt = t(n); x = np.zeros(n)
    for i, (st, ln, f) in enumerate([(0.2, .25, 1), (0.5, .3, 1.2), (0.95, .4, .9), (1.45, .25, 1.1), (1.85, .55, .8)]):
        k = N(ln); seg = bp(noise(k), 300 * f, 2400 * f) * np.sin(np.linspace(0, np.pi, k))
        voiced = bp(tone(140 * f * (1 + 0.1 * np.sin(2 * np.pi * 5 * t(k))), k, "saw"), 200, 2500) * np.sin(np.linspace(0, np.pi, k)) * 0.6
        x[N(st):N(st) + k] += seg + voiced
    x = bp(x, 300, 3000) * (1 + 0.15 * np.sin(2 * np.pi * 0.8 * tt)) + bp(noise(n), 2000, 6000) * 0.04
    return fade(reverb(x, 0.6, 0.2), 0.02, 0.2)

# ------------------------------------------------------------ music
def music_box(sec=24):
    n = N(sec); x = np.zeros(n)
    tune = [72, 76, 79, 76, 74, 72, 74, 76, 72, 0, 67, 71, 74, 71, 69, 67, 69, 71, 72, 0]
    beat = 0.55
    for i, m in enumerate(tune * 2):
        if not m: continue
        st = N(0.3 + i * beat * (1 + i * 0.012))    # the spring is running down
        if st >= n - N(2): break
        k = N(2); tk = t(k); f = mtof(m) * (1 + rng.uniform(-0.008, 0.008)) * (1 - i * 0.0015)
        x[st:st + k] += (np.sin(2 * np.pi * f * tk) + 0.3 * np.sin(2 * np.pi * f * 3.01 * tk)) * np.exp(-tk * 3)
    return fade(reverb(x, 2.5, 0.45), 0.01, 1.5)
def safe_room(sec=48):
    n = N(sec); x = np.zeros(n)
    prog = [(57, [57, 64, 69, 72]), (53, [53, 60, 65, 69]), (48, [55, 60, 64, 67]), (52, [52, 59, 64, 68])]
    bar = 3.0
    for b in range(int(sec / bar)):
        root, ch = prog[b % 4]
        for j, m in enumerate(ch + ch[::-1][1:3]):
            st = N(b * bar + j * bar / 6)
            if st + N(2.5) >= n: continue
            x[st:st + N(2.5)] += karplus(mtof(m), 2.5, 0.35) * 0.5
        pad = sum(np.sin(2 * np.pi * mtof(m - 12) * t(N(bar))) for m in ch[:3]) * np.sin(np.linspace(0, np.pi, N(bar))) * 0.12
        st = N(b * bar); x[st:st + N(bar)] += pad[: n - st]
    return np.stack([loopseam(reverb(x, 2.5, 0.35), 1.0)] * 2, 1)
def chase(sec=16):
    bpm = 140; beat = 60 / bpm; n = N(sec); x = np.zeros(n)
    def put(sig, st):
        st = N(st); e = min(n, st + len(sig)); x[st:e] += sig[: e - st]
    kick = lambda: np.sin(2 * np.pi * (45 + 120 * np.exp(-t(N(.3)) * 30)) * t(N(.3))) * np.exp(-t(N(.3)) * 9)
    clank = lambda: hp(noise(N(.25)), 1500) * np.exp(-t(N(.25)) * 18) + sum(np.sin(2 * np.pi * f * t(N(.25))) for f in (830, 1270, 2190)) * np.exp(-t(N(.25)) * 14) * 0.4
    pattern = "K.KCK.CKK.KCKCCK"
    for i in range(int(sec / (beat / 2))):
        c = pattern[i % 16]; st = i * beat / 2
        if c == "K": put(kick() * 1.2, st)
        if c == "C": put(clank() * 0.7, st)
    tt = t(n); bass = np.tanh(signal.sawtooth(2 * np.pi * 41.2 * tt) * 3) * 0.25 * (0.6 + 0.4 * np.sin(2 * np.pi * tt / (beat * 4)))
    scrape = bp(noise(n), 3000, 8000) * 0.08 * (np.sin(2 * np.pi * tt / (beat * 8)) > 0.6)
    x = np.tanh((x + lp(bass, 400) + scrape) * 1.5)
    return np.stack([loopseam(x, 0.3), loopseam(np.roll(x, 40), 0.3)], 1)

if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    save("amb_fog", amb_fog(), True, 0.7); save("amb_hospital", amb_hospital(), True, 0.6); save("amb_below", amb_below(), True, 0.85)
    save("radio_static", radio_static(), g=0.8); save("wick_loop", wick_loop()); save("scrape_loop", scrape_loop())
    save("breath_loop", breath_loop(), g=0.7); save("gurgle", gurgle()); save("heartbeat", heartbeat())
    for i in range(3): save(f"step_{i}", step(i), g=0.6)
    save("bell", bell()); save("stinger", stinger(), True); save("scream", scream()); save("whisper_0", whisper(1)); save("whisper_1", whisper(2))
    save("door_creak", door_creak()); save("slam", slam()); save("bulb_pop", bulb_pop()); save("hit_flesh", hit_flesh()); save("hit_metal", hit_metal())
    save("defib", defib()); save("shift_rise", shift_rise(), True); save("grab", grab()); save("cassette_voice", cassette_voice())
    save("music_box", music_box()); save("music_safe", safe_room(), True, 0.6); save("music_chase", chase(), True, 0.8)

# ============================================================ v2: the pilot's new horrors and the sewers
def thunder(seed):
    r = np.random.default_rng(seed); n = N(7); tt = t(n)
    crack = hp(noise(n), 1500) * np.exp(-tt * 9) * 0.8
    rumble = lp(noise(n), 120) * (np.exp(-tt * 0.5) * (0.6 + 0.4 * np.abs(np.sin(2 * np.pi * tt * r.uniform(0.6, 1.2)))))
    rolls = sum(lp(noise(n), 300) * np.exp(-((tt - r.uniform(0.3, 3)) / 0.35) ** 2) * r.uniform(0.3, 0.8) for _ in range(5))
    return fade(reverb(crack + rumble * 1.8 + rolls, 4, 0.5, 1200), 0.002, 1.5)
def baby_cry(seed, sec=3.2):
    # an infant's wail: a strained voiced "waaah" with pitch breaks, far down a corridor
    r = np.random.default_rng(seed); n = N(sec); x = np.zeros(n); st = 0.1
    while st < sec - 0.8:
        ln = r.uniform(0.6, 1.3); k = N(ln); tk = t(k)
        f0 = r.uniform(380, 520) * (1 + 0.25 * np.sin(np.pi * tk / tk[-1])) * (1 + 0.03 * np.sin(2 * np.pi * 7 * tk))
        f0 = f0 * (1 + 0.5 * (r.random(k) < 0.002).cumsum() % 2 * 0.0)  # keep the line continuous
        ph = 2 * np.pi * np.cumsum(f0) / SR
        v = sum(np.sin(ph * h) / h ** 0.9 for h in range(1, 9))
        v = bp(v, 600, 4500) + bp(noise(k), 2000, 6000) * 0.15       # rough, breathy
        env = np.sin(np.pi * tk / tk[-1]) ** 0.6
        x[N(st):N(st) + k] += v * env
        st += ln + r.uniform(0.25, 0.6)                               # the gasp between wails
        g = N(0.18)
        if N(st) + g < n: x[N(st) - g:N(st)] += bp(noise(g), 1500, 5000) * np.linspace(0, 1, g) * 0.3
    return fade(reverb(x, 2.5, 0.55, 2500), 0.05, 0.4)
def child_scream():
    n = N(1.6); tt = t(n); f = 900 + 500 * np.sin(np.pi * tt / tt[-1]) + 60 * np.sin(2 * np.pi * 13 * tt)
    v = sum(np.sin(2 * np.pi * np.cumsum(f * h) / SR) / h for h in (1, 2, 3, 4)) + noise(n) * 0.3
    v = np.tanh(bp(v, 700, 7000) * 2.5) * np.sin(np.pi * tt / tt[-1]) ** 0.4
    return fade(reverb(v, 2.5, 0.5), 0.01, 0.3)
def nurse_breath():
    n = N(3); tt = t(n)
    x = bp(noise(n), 200, 1800) * (np.sin(np.pi * (tt % 1.5) / 1.5) ** 3)
    x += bp(tone(70 + 10 * np.sin(2 * np.pi * 0.7 * tt), n, "saw"), 100, 800) * 0.25 * (np.sin(np.pi * (tt % 1.5) / 1.5) ** 2)
    return loopseam(x, 0.2)
def syringe():
    n = N(0.7); x = hp(noise(n), 3000) * np.exp(-t(n) * 30) + bp(noise(n), 400, 1200) * np.exp(-np.maximum(0, t(n) - 0.08) * 8) * (t(n) > 0.06) * 0.7
    return fade(x, 0.001, 0.1)
def music_weary(sec=64):
    # slow, worn piano over a bowed drone: grief, not action
    n = N(sec); x = np.zeros(n)
    chords = [(45, [57, 60, 64]), (41, [57, 60, 65]), (48, [55, 60, 64]), (40, [56, 59, 64])]
    melody = [76, 74, 72, 71, 72, 69, 0, 0, 72, 71, 69, 67, 69, 64, 0, 0]
    bar = 4.0
    def piano(f, d):
        k = N(d); tk = t(k)
        return sum(np.sin(2 * np.pi * f * h * tk * (1 + 0.0004 * h * h)) * np.exp(-tk * (1.2 + h * 0.8)) / h for h in (1, 2, 3, 4, 5)) * np.minimum(1, tk * 200)
    for b in range(int(sec / bar)):
        root, ch = chords[b % 4]; st = N(b * bar)
        if st + N(4) < n: x[st:st + N(4)] += piano(mtof(root - 12), 4) * 0.5
        for j, m in enumerate(ch):
            s2 = N(b * bar + 0.5 + j * 0.35)
            if s2 + N(3.5) < n: x[s2:s2 + N(3.5)] += piano(mtof(m), 3.5) * 0.3
        for j in range(2):
            m = melody[(b * 2 + j) % len(melody)]
            s3 = N(b * bar + j * 2)
            if m and s3 + N(3) < n: x[s3:s3 + N(3)] += piano(mtof(m), 3) * 0.35
    tt = t(n); strings = sum(np.sin(2 * np.pi * f * tt + np.sin(2 * np.pi * 5 * tt) * 0.02) for f in (110, 164.8, 220)) * (0.5 + 0.5 * np.sin(2 * np.pi * tt / 16)) * 0.06
    x = reverb(x + lp(strings, 1500), 3.5, 0.45, 3000)
    return np.stack([loopseam(x, 1.5), loopseam(np.roll(x, 60), 1.5)], 1)
def rat_squeak(seed):
    r = np.random.default_rng(seed); n = N(0.5); x = np.zeros(n)
    for i in range(r.integers(2, 5)):
        k = N(r.uniform(0.03, 0.08)); st = N(i * 0.1)
        f = r.uniform(3500, 6000) * (1 + 0.3 * np.sin(np.linspace(0, np.pi, k)))
        x[st:st + k] += np.sin(2 * np.pi * np.cumsum(f) / SR) * np.sin(np.linspace(0, np.pi, k))
    return fade(reverb(x, 0.8, 0.3), 0.001, 0.05)
def skitter_loop():
    n = N(2); x = np.zeros(n)
    for _ in range(400):
        p = rng.integers(0, n - 200); k = rng.integers(20, 120); x[p:p + k] += hp(noise(k), 2500) * np.exp(-np.arange(k) / 25) * rng.uniform(0.2, 1)
    return loopseam(x, 0.1)
def hiss():
    n = N(1.8); tt = t(n); x = bp(noise(n), 2500, 9000) * np.sin(np.pi * tt / tt[-1]) ** 0.5
    x += bp(noise(n), 300, 900) * 0.3 * np.exp(-tt * 2)
    return fade(reverb(x, 1, 0.25), 0.02, 0.2)
def worm_roar():
    n = N(4); tt = t(n); f = 38 + 18 * np.sin(np.pi * tt / tt[-1]) + 6 * np.sin(2 * np.pi * 9 * tt)
    v = sum(np.sin(2 * np.pi * np.cumsum(f * h) / SR) / h for h in range(1, 12)) + bp(noise(n), 100, 1500) * 0.8
    gurg = bp(noise(n), 200, 900) * (np.sin(2 * np.pi * 17 * tt) > 0.3) * 0.5
    return fade(reverb(np.tanh((v + gurg) * 1.8) * np.sin(np.pi * tt / tt[-1]) ** 0.4, 3, 0.45, 1500), 0.05, 0.5)
def zombie_groan(seed):
    r = np.random.default_rng(seed); n = N(2.6); tt = t(n); f = r.uniform(85, 120) * (1 - 0.25 * tt / tt[-1]) + 8 * np.sin(2 * np.pi * 4 * tt)
    v = bp(tone(f, n, "saw"), 120, 1400) + bp(noise(n), 300, 2000) * 0.4
    v *= np.sin(np.pi * tt / tt[-1]) ** 0.7 * (0.7 + 0.3 * np.sin(2 * np.pi * 3 * tt))
    return fade(reverb(np.tanh(v * 2), 1.5, 0.3), 0.05, 0.3)
def amb_sewer():
    n = N(32); tt = t(n)
    flow = lp(noise(n), 500) * 0.6 + bp(noise(n), 800, 2500) * 0.08 * (0.6 + 0.4 * np.sin(2 * np.pi * tt / 5))
    drips = np.zeros(n)
    for _ in range(90):
        p = rng.integers(0, n - N(0.2)); k = N(0.06); f = rng.uniform(700, 1800)
        drips[p:p + k] += np.sin(2 * np.pi * (f + 600 * np.exp(-t(k) * 60)) * t(k)) * np.exp(-t(k) * 50) * rng.uniform(0.1, 0.35)
    drips = reverb(drips, 2.5, 0.6, 2500)
    pipes = np.zeros(n)
    for st in (5, 14, 23):
        k = N(4); tk = t(k); g = bp(tone(48 + 10 * np.sin(2 * np.pi * 0.3 * tk), k, "saw"), 60, 500) * np.sin(np.pi * tk / tk[-1]) ** 2
        pipes[N(st):N(st) + k] += g * 0.5
    pipes = reverb(pipes, 4, 0.7, 1000)
    hum = sum(np.sin(2 * np.pi * f * tt) for f in (36.7, 37.3)) * 0.15
    x = flow + drips + pipes + hum
    return np.stack([loopseam(x), loopseam(np.roll(x, N(0.4)))], 1)
def valve_creak():
    n = N(1.2); tt = t(n); f = 140 + 60 * np.sin(2 * np.pi * 1.5 * tt)
    pulses = (np.sin(2 * np.pi * np.cumsum(f) / SR) > 0.95).astype(float)
    return fade(reverb(bp(lp(pulses, 3000), 150, 2500) + hit_metal()[:n] * 0.15, 1.5, 0.4), 0.02, 0.2)
def gate_open():
    n = N(5); tt = t(n)
    x = bp(noise(n), 60, 700) * (0.5 + 0.5 * np.sin(2 * np.pi * 0.8 * tt) ** 2) + sum(np.sin(2 * np.pi * f * tt) for f in (55, 82)) * 0.3 * np.sin(np.pi * tt / tt[-1])
    x[-N(1):] += lp(noise(N(1)), 300) * np.exp(-t(N(1)) * 5) * 1.5
    return fade(reverb(x, 3, 0.5, 1500), 0.2, 0.3)
def splat():
    n = N(0.8); x = lp(noise(n), 1200) * np.exp(-t(n) * 12) + bp(noise(n), 300, 900) * np.exp(-np.maximum(0, t(n) - 0.05) * 6) * 0.6
    return fade(x, 0.001, 0.1)
def music_sewer(sec=48):
    n = N(sec); tt = t(n)
    drone = sum(np.sin(2 * np.pi * f * tt + rng.uniform(0, 6)) for f in (32.7, 33.1, 49, 65.4)) * (0.6 + 0.4 * np.sin(2 * np.pi * tt / 12))
    x = drone * 0.3
    for st in np.arange(2, sec - 3, 6.0):
        k = N(2.5); tk = t(k)
        clang = sum(np.sin(2 * np.pi * f * tk) * np.exp(-tk * d) for f, d in [(196, 2), (277, 3), (415, 4), (622, 6)])
        x[N(st):N(st) + k] += clang * 0.25
    x += bp(noise(n), 200, 900) * 0.05 * (np.sin(2 * np.pi * tt / 3) > 0.7)
    x = reverb(x, 5, 0.55, 1500)
    return np.stack([loopseam(x, 1), loopseam(np.roll(x, 90), 1)], 1)

def render_v2():
    for i in range(3): save(f"thunder_{i}", thunder(40 + i), True)
    for i in range(3): save(f"baby_cry_{i}", baby_cry(70 + i), g=0.8)
    save("child_scream", child_scream()); save("nurse_breath", nurse_breath(), g=0.7); save("syringe", syringe())
    save("music_weary", music_weary(), True, 0.55)
    for i in range(3): save(f"rat_{i}", rat_squeak(90 + i), g=0.7)
    save("skitter_loop", skitter_loop(), g=0.7); save("hiss", hiss()); save("worm_roar", worm_roar())
    for i in range(3): save(f"zombie_{i}", zombie_groan(110 + i))
    save("amb_sewer", amb_sewer(), True, 0.75); save("valve_creak", valve_creak()); save("gate_open", gate_open(), True)
    save("splat", splat()); save("music_sewer", music_sewer(), True, 0.6)

if __name__ == "__main__":
    render_v2()
