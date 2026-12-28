"""NABZ: SKY RUNNER original soundtrack and sound effects, synthesised from scratch (no samples, no external music).
Run: python3 tools/audio/synth.py   -> client/Assets/Nabz/Resources/Music/*.ogg and Resources/Audio/*.ogg
Every track is an original composition generated from the rules below (tempo, scale, chord plan, patterns).
"""
import os
import subprocess

import numpy as np
from scipy.signal import butter, lfilter

SR = 32000
ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
MUS = os.path.join(ROOT, "client/Assets/Nabz/Resources/Music")
SFX = os.path.join(ROOT, "client/Assets/Nabz/Resources/Audio")
os.makedirs(MUS, exist_ok=True)
os.makedirs(SFX, exist_ok=True)
rng = np.random.default_rng(7)


def lp(x, f, o=2):
    b, a = butter(o, min(f / (SR / 2), 0.99), "low")
    return lfilter(b, a, x)


def hp(x, f, o=2):
    b, a = butter(o, min(f / (SR / 2), 0.99), "high")
    return lfilter(b, a, x)


def bp(x, f0, f1, o=2):
    b, a = butter(o, [f0 / (SR / 2), min(f1 / (SR / 2), 0.99)], "band")
    return lfilter(b, a, x)


def env(n, a=0.005, d=0.1, s=0.0, r=0.05, hold=None):
    t = np.arange(n) / SR
    e = np.minimum(1.0, t / max(a, 1e-4))
    if hold is None:
        e *= np.exp(-np.maximum(0, t - a) / max(d, 1e-4)) * (1 - s) + s
    else:
        e *= np.where(t < hold, 1.0, np.exp(-(t - hold) / max(r, 1e-4)))
    return e


def hz(midi):
    return 440.0 * 2 ** ((midi - 69) / 12)


def osc(f, n, kind="saw", det=0.0):
    t = np.arange(n) / SR
    ph = (f * (1 + det)) * t
    if kind == "sine":
        return np.sin(2 * np.pi * ph)
    if kind == "square":
        return np.sign(np.sin(2 * np.pi * ph)) * 0.6
    if kind == "tri":
        return 2 * np.abs(2 * (ph % 1) - 1) - 1
    return 2 * (ph % 1) - 1


def pluck(f, n, bright=0.5):
    """Karplus-Strong plucked string (oud / harp colour)."""
    N = max(2, int(SR / f))
    buf = rng.uniform(-1, 1, N)
    out = np.zeros(n)
    k = bright * 0.5 + 0.495
    for i in range(n):
        out[i] = buf[i % N]
        buf[i % N] = k * (buf[i % N] + buf[(i + 1) % N]) * 0.5 + (1 - k) * buf[i % N] * 0
    return out


def put(buf, x, start, gain=1.0, pan=0.0):
    s = int(start)
    if s >= buf.shape[0]:
        return
    e = min(buf.shape[0], s + len(x))
    l = np.cos((pan + 1) * np.pi / 4)
    r = np.sin((pan + 1) * np.pi / 4)
    buf[s:e, 0] += x[: e - s] * gain * l
    buf[s:e, 1] += x[: e - s] * gain * r


# ---------------------------------------------------------------- drum kit
def kick(n=int(0.35 * SR), hard=1.0):
    t = np.arange(n) / SR
    f = 50 + 120 * np.exp(-t * 35)
    x = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t * 7)
    x += np.exp(-t * 90) * rng.uniform(-1, 1, n) * 0.25 * hard
    return x


def snare(n=int(0.25 * SR)):
    t = np.arange(n) / SR
    tone = np.sin(2 * np.pi * 190 * t) * np.exp(-t * 25) * 0.5
    nz = bp(rng.uniform(-1, 1, n), 1500, 9000) * np.exp(-t * 16)
    return tone + nz * 1.3


def clap(n=int(0.2 * SR)):
    t = np.arange(n) / SR
    e = np.exp(-t * 30) + 0.6 * np.exp(-np.maximum(0, t - 0.012) * 40) * (t > 0.012) + 0.5 * np.exp(-np.maximum(0, t - 0.024) * 30) * (t > 0.024)
    return bp(rng.uniform(-1, 1, n), 900, 5000) * e * 1.2


def hat(n=int(0.06 * SR), open_=False):
    n = int((0.25 if open_ else 0.05) * SR)
    t = np.arange(n) / SR
    return hp(rng.uniform(-1, 1, n), 7000) * np.exp(-t * (9 if open_ else 60)) * 0.6


def doum(n=int(0.4 * SR)):          # deep frame-drum hit
    t = np.arange(n) / SR
    f = 85 + 40 * np.exp(-t * 20)
    return np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t * 6) + lp(rng.uniform(-1, 1, n), 400) * np.exp(-t * 20) * 0.4


def tek(n=int(0.12 * SR)):          # bright hand-drum rim
    t = np.arange(n) / SR
    return (np.sin(2 * np.pi * 620 * t) * 0.6 + bp(rng.uniform(-1, 1, n), 2000, 8000)) * np.exp(-t * 45)


def boom(n=int(1.4 * SR)):          # cinematic impact
    t = np.arange(n) / SR
    f = 35 + 60 * np.exp(-t * 6)
    return np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t * 2.2) + lp(rng.uniform(-1, 1, n), 1200) * np.exp(-t * 5) * 0.5


# ---------------------------------------------------------------- composer
SCALES = {"major": [0, 2, 4, 5, 7, 9, 11], "lydian": [0, 2, 4, 6, 7, 9, 11], "minor": [0, 2, 3, 5, 7, 8, 10],
          "hijaz": [0, 1, 4, 5, 7, 8, 10], "dorian": [0, 2, 3, 5, 7, 9, 10]}


def deg(root, scale, d):
    s = SCALES[scale]
    return root + s[d % 7] + 12 * (d // 7)


def song(name, bpm, root, scale, chords, bars, style, seed, gain=0.8):
    """chords: list of scale degrees (one per 2 bars). style: 'sky', 'desert', 'boss', 'bossdesert', 'menu'."""
    r = np.random.default_rng(seed)
    beat = 60.0 / bpm
    bar = beat * 4
    n = int(bars * bar * SR)
    out = np.zeros((n, 2))
    six = beat / 4
    # motif: 8 sixteenth-step contour, reused and varied so the hook is memorable
    motif = r.choice([0, 2, 4, 2, 7, 4, 5, 3], 8, replace=True)
    rhythm = [1, 0, 1, 1, 0, 1, 0, 1, 1, 0, 1, 0, 1, 1, 0, 1]
    kick_ = kick(); snare_ = snare(); clap_ = clap(); hatc = hat(); hato = hat(open_=True); doum_ = doum(); tek_ = tek()
    for b in range(bars):
        t0 = b * bar * SR
        ch = chords[(b // 2) % len(chords)]
        section = (b // 8) % 6            # 0 intro, 1 groove, 2 hook, 3 break, 4 full, 5 hook up
        intro = b < 4
        brk = section == 3
        full = section in (2, 4, 5)
        # ---- pad: chord tones, slow swell
        if not (style.startswith("boss") and section == 1):
            for k, dd in enumerate([0, 2, 4]):
                f = hz(deg(root, scale, ch + dd) + 48 - 12)
                ln = int(bar * SR * 1.02)
                x = sum(osc(f, ln, "saw", det) for det in (-0.004, 0.0, 0.005)) / 3
                x = lp(x, 1400 if not full else 2600) * env(ln, a=0.25 * bar, hold=bar * 0.85, r=0.2)
                put(out, x, t0, 0.09 if not brk else 0.3, pan=(k - 1) * 0.5)
        if intro and style != "menu":
            # riser into the groove
            if b == 3:
                ln = int(bar * SR)
                x = hp(r.uniform(-1, 1, ln), 2000) * np.linspace(0, 1, ln) ** 2
                put(out, x, t0, 0.25)
            continue
        # ---- drums
        if brk:   # breakdown keeps a half-time pulse and builds back up
            put(out, kick_, t0, 0.7); put(out, kick_, t0 + 8 * six * SR, 0.6)
            if b % 8 == 7:
                ln = int(bar * SR); put(out, hp(r.uniform(-1, 1, ln), 1500) * np.linspace(0, 1, ln) ** 2, t0, 0.3)
                for st in range(0, 16, 2): put(out, snare_, t0 + st * six * SR, 0.15 + st * 0.02)
        for st in range(16):
            ts = t0 + st * six * SR
            if style in ("sky", "boss", "menu"):
                if st % 4 == 0 and not brk:
                    put(out, kick_, ts, 0.9 if style != "menu" else 0.5)
                if st in (4, 12) and not brk:
                    put(out, snare_ if style != "menu" else clap_, ts, 0.45)
                    if full:
                        put(out, clap_, ts, 0.3, 0.2)
                if st % 2 == 1 and not brk:
                    put(out, hatc, ts, 0.25, 0.3)
                if st == 14 and full:
                    put(out, hato, ts, 0.18, -0.3)
                if style == "boss" and st in (2, 7, 10, 15) and section != 1:
                    put(out, kick_, ts, 0.55)
            else:   # desert: doum-tek patterns + kick on 1
                pat = {0: "D", 3: "t", 4: "t", 6: "D", 8: "t", 10: "D", 11: "t", 12: "t", 14: "t"} if style == "desert" else \
                      {0: "D", 2: "t", 3: "D", 4: "t", 6: "D", 7: "t", 8: "D", 10: "t", 11: "D", 12: "t", 14: "D", 15: "t"}
                c = pat.get(st)
                if c == "D" and not brk:
                    put(out, doum_, ts, 0.75)
                if c == "t":
                    put(out, tek_, ts, 0.3 if not brk else 0.15, 0.25 if st % 4 else -0.25)
                if st % 8 == 0 and not brk:
                    put(out, kick_, ts, 0.6)
                if st in (4, 12) and full:
                    put(out, clap_, ts, 0.25)
                if st % 2 == 1 and full:
                    put(out, hatc, ts, 0.15, 0.4)
        # ---- bass: driving 8ths on the chord root (octave jumps)
        if not brk:
            for e in range(8):
                ts = t0 + e * 2 * six * SR
                m = deg(root, scale, ch) + 24 + (12 if e % 4 == 3 else 0)
                ln = int(2 * six * SR * 0.95)
                x = osc(hz(m), ln, "saw") * 0.6 + osc(hz(m), ln, "square") * 0.4
                x = lp(x, 500 if style != "boss" else 700) * env(ln, a=0.004, d=0.18)
                put(out, x, ts, 0.38)
        # ---- arpeggio (sky/menu: bell plucks, desert: oud-like plucks)
        for st in range(16):
            if (style == "menu" and st % 2) or (brk and st % 2):
                continue
            ts = t0 + st * six * SR
            dd = [0, 2, 4, 7][st % 4] + (7 if (b % 4 == 3 and st > 8) else 0)
            m = deg(root, scale, ch + dd) + 60 + (12 if style in ("sky", "menu") else 0)
            ln = int(six * SR * 2.2)
            if style.endswith("desert") or style == "desert":
                x = pluck(hz(m - 12), ln, 0.7) * 0.9
            else:
                x = (osc(hz(m), ln, "tri") * 0.7 + osc(hz(m * 1.0) * 2, ln, "sine") * 0.2) * env(ln, a=0.002, d=0.12)
            put(out, x, ts, 0.12 if not full else 0.1 if not brk else 0.2, pan=0.4 if st % 2 else -0.4)
        # ---- lead hook (sections 2, 4, 5)
        if full:
            up = 7 if section == 5 else 0
            for st in range(16):
                if not rhythm[st]:
                    continue
                ts = t0 + st * six * SR
                d = int(motif[(st + (b % 2) * 3) % 8]) + ch + up
                m = deg(root, scale, d) + 72 - (12 if style.startswith("boss") else 0)
                ln = int(six * SR * (2 if rhythm[(st + 1) % 16] == 0 else 1.1))
                if style in ("desert", "bossdesert"):
                    x = pluck(hz(m), ln + int(0.15 * SR), 0.85) * 1.2
                else:
                    vib = 1 + 0.004 * np.sin(2 * np.pi * 5.5 * np.arange(ln + int(0.1 * SR)) / SR)
                    x = osc(hz(m), ln + int(0.1 * SR), "square") * vib * 0.5 + osc(hz(m), ln + int(0.1 * SR), "saw", 0.003) * 0.5
                    x = lp(x, 3500) * env(len(x), a=0.006, hold=ln / SR, r=0.08)
                put(out, x, ts, 0.16, pan=0.1)
                put(out, x, ts + int(beat * 0.75 * SR), 0.05, pan=-0.5)   # echo
        if b % 8 == 0 and b > 0 and style != "menu":
            put(out, boom(), t0, 0.35)
    # master: gentle compression via tanh, normalise, seamless loop crossfade
    out = np.tanh(out * 1.6) / np.tanh(1.6)
    fade = int(0.05 * SR)
    out[:fade] *= np.linspace(0, 1, fade)[:, None]
    out[-fade:] *= np.linspace(1, 0, fade)[:, None]
    out *= gain / max(1e-6, np.abs(out).max())
    save(os.path.join(MUS, name), out)


def save(path, x):
    x = np.asarray(x)
    if x.ndim == 1:
        x = np.stack([x, x], 1)
    pcm = (np.clip(x, -1, 1) * 32767).astype("<i2").tobytes()
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-f", "s16le", "-ar", str(SR), "-ac", "2", "-i", "-",
                    "-c:a", "libvorbis", "-q:a", "4", path + ".ogg"], input=pcm, check=True)
    print("wrote", os.path.basename(path) + ".ogg", f"{len(x) / SR:.1f}s")


# ---------------------------------------------------------------- sound effects
def sfx():
    def S(name, x, g=0.9):
        x = np.asarray(x, float)
        x = x / max(1e-6, np.abs(x).max()) * g
        save(os.path.join(SFX, name), x)

    def T(d):
        return np.arange(int(d * SR)) / SR

    t = T(0.35); S("sfx_lock", np.concatenate([np.sin(2 * np.pi * 1200 * T(0.08)) * env(len(T(0.08)), d=0.05), np.zeros(int(0.03 * SR)), np.sin(2 * np.pi * 1800 * T(0.12)) * env(len(T(0.12)), d=0.08)]), 0.7)
    t = T(0.06); S("sfx_acquire", np.sin(2 * np.pi * 2200 * t) * np.exp(-t * 60), 0.5)
    t = T(1.5); lz = osc(220 + 15 * np.sin(2 * np.pi * 7 * t), len(t), "saw") * 0.5 + hp(rng.uniform(-1, 1, len(t)), 3000) * 0.25 + osc(880, len(t), "square") * 0.15
    lz = lp(lz, 4000); S("sfx_laser", lz, 0.55)
    t = T(0.35); f = 2400 * np.exp(-t * 14) + 200; S("sfx_zap", np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t * 10), 0.8)
    t = T(0.6); S("sfx_shield_hit", sum(np.sin(2 * np.pi * f * t) * np.exp(-t * k) for f, k in ((523, 6), (1390, 9), (2711, 12), (3920, 18))) + hp(rng.uniform(-1, 1, len(t)), 4000) * np.exp(-t * 40), 0.7)
    # roar: growling low noise through moving formants with a pitched rasp
    t = T(2.6); src = rng.uniform(-1, 1, len(t)) * (1 + 0.6 * np.sin(2 * np.pi * (28 + 10 * np.sin(2 * np.pi * 0.7 * t)) * t))
    roar = bp(src, 80, 420) * 1.5 + bp(src, 500, 1400) * 0.6 * (0.5 + 0.5 * np.sin(np.pi * t / 2.6))
    roar += osc(55 + 20 * np.sin(np.pi * t / 2.6), len(t), "saw") * 0.4
    S("sfx_roar", lp(roar, 2500) * np.sin(np.pi * np.minimum(1, t / 2.6)) ** 0.7, 1.0)
    t = T(1.4); S("sfx_hiss", hp(rng.uniform(-1, 1, len(t)), 2500) * np.sin(np.pi * t / 1.4) * (1 + 0.5 * np.sin(2 * np.pi * 9 * t)), 0.6)
    t = T(1.4); f = 1600 + 900 * np.sin(np.pi * t / 1.4) + 120 * np.sin(2 * np.pi * 30 * t); S("sfx_screech", np.sin(2 * np.pi * np.cumsum(f) / SR) * np.sin(np.pi * t / 1.4) + hp(rng.uniform(-1, 1, len(t)), 3000) * 0.3 * np.sin(np.pi * t / 1.4), 0.7)
    t = T(1.4); S("sfx_burst", boom(len(t)) + lp(rng.uniform(-1, 1, len(t)), 3000) * np.exp(-t * 3) * 0.8, 1.0)
    t = T(1.1); S("sfx_stomp", boom(len(t)) * 1.0, 1.0)
    t = T(1.4); f = 200 + 1800 * (t / 1.4) ** 2; S("sfx_charge", (osc(f, len(t), "saw") * 0.0 + np.sin(2 * np.pi * np.cumsum(f) / SR)) * (t / 1.4) * (1 + 0.3 * np.sin(2 * np.pi * 18 * t)), 0.6)
    t = T(1.1); S("sfx_blast", boom(len(t)) + hp(rng.uniform(-1, 1, len(t)), 1500) * np.exp(-t * 8), 1.0)
    t = T(1.0); pod = np.zeros(len(t))
    for i, m in enumerate([76, 79, 83, 88]):
        s = int(i * 0.07 * SR); seg = T(0.5)
        pod[s:s + len(seg)] += (np.sin(2 * np.pi * hz(m) * seg) * np.exp(-seg * 7))[: len(pod) - s]
    S("sfx_pod", pod + hp(rng.uniform(-1, 1, len(t)), 6000) * np.exp(-t * 6) * 0.2, 0.7)
    t = T(2.0); rare = sum(np.sin(2 * np.pi * hz(m) * t) * np.exp(-t * 1.5) * (1 + 0.2 * np.sin(2 * np.pi * 6 * t)) for m in (72, 76, 79, 84, 88))
    S("sfx_rare", rare, 0.7)
    t = T(2.0); cr = np.zeros(len(t))
    for _ in range(26):
        s = int(rng.uniform(0, 1.6) * SR); seg = T(rng.uniform(0.05, 0.25))
        cr[s:s + len(seg)] += (lp(rng.uniform(-1, 1, len(seg)), rng.uniform(300, 1500)) * np.exp(-seg * 20))[: len(cr) - s]
    S("sfx_crumble", cr + boom(len(t)) * 0.4, 0.9)
    t = T(1.3); S("sfx_blade", bp(rng.uniform(-1, 1, len(t)), 200 + 900 * np.sin(np.pi * t[len(t) // 2] / 1.3), 2200) * np.sin(np.pi * t / 1.3) ** 2, 0.8)
    t = T(1.5); S("sfx_geyser", lp(rng.uniform(-1, 1, len(t)), 2500) * np.minimum(1, t * 6) * np.exp(-np.maximum(0, t - 0.6) * 2), 0.8)
    t = T(0.5); S("sfx_hurt", np.sin(2 * np.pi * (90 + 60 * np.exp(-t * 20)) * t) * np.exp(-t * 8) + np.sign(np.sin(2 * np.pi * 140 * t)) * 0.3 * np.exp(-t * 6), 0.9)



def sfx_w4():
    """World 4: sonic boom, gear pickup, sky whale song."""
    def S(name, x, g=0.9):
        x = np.asarray(x, float); x = x / max(1e-6, np.abs(x).max()) * g
        save(os.path.join(SFX, name), x)
    T = lambda d: np.arange(int(d * SR)) / SR
    t = T(2.6)
    crack = hp(rng.uniform(-1, 1, len(t)), 1500) * np.exp(-t * 40) * 1.2
    body = lp(rng.uniform(-1, 1, len(t)), 220, 3) * np.exp(-t * 1.6) * 2.5
    thump = np.sin(2 * np.pi * (38 + 50 * np.exp(-t * 8)) * t) * np.exp(-t * 2.2) * 1.6
    S("sfx_boom", crack + body + thump + boom(len(t)) * 0.8, 1.0)
    t = T(1.1)
    S("sfx_gear", sum(np.sin(2 * np.pi * hz(m) * t) * np.exp(-t * (3 + i)) * (1 + 0.3 * np.sin(2 * np.pi * 7 * t)) for i, m in enumerate((79, 83, 86, 91, 95))) + hp(rng.uniform(-1, 1, len(t)), 7000) * np.exp(-t * 9) * 0.2, 0.75)
    t = T(4.0)
    f = 180 + 120 * np.sin(np.pi * t / 4.0) + 30 * np.sin(2 * np.pi * 0.7 * t)
    ph = np.cumsum(2 * np.pi * f / SR)
    song_ = (np.sin(ph) + 0.4 * np.sin(2 * ph) + 0.2 * np.sin(3.01 * ph)) * np.sin(np.pi * t / 4.0) ** 2
    S("sfx_whale", lp(song_, 1800) + lp(rng.uniform(-1, 1, len(t)), 300) * 0.05, 0.7)

if __name__ == "__main__":
    # ---- music: world themes, boss themes, menu, victory (all original)
    song("music_menu", 108, 62, "lydian", [0, 3, 5, 4], 32, "menu", 11, 0.7)
    song("music_w1_ride", 150, 60, "major", [0, 4, 5, 3], 64, "sky", 21)
    song("music_w2_ride", 146, 57, "hijaz", [0, 6, 5, 0], 64, "desert", 31)
    song("music_boss_w1", 160, 57, "minor", [0, 5, 3, 4], 48, "boss", 41)
    song("music_boss_w2", 164, 52, "hijaz", [0, 1, 6, 0], 48, "bossdesert", 51)
    song("music_w3_ride", 154, 62, "lydian", [0, 5, 3, 4], 64, "sky", 71)
    song("music_boss_w3", 166, 54, "dorian", [0, 6, 3, 4], 48, "boss", 81)
    song("music_w4_ride", 172, 60, "major", [0, 5, 3, 4], 72, "sky", 91)
    song("music_boss_w4", 176, 53, "minor", [0, 5, 6, 4], 48, "boss", 101)
    song("music_w5_ride", 148, 57, "dorian", [0, 3, 5, 4], 72, "sky", 111)
    song("music_w5_astral", 132, 62, "lydian", [0, 4, 5, 3], 64, "sky", 121)
    song("music_boss_w5", 170, 50, "minor", [0, 6, 5, 4], 48, "boss", 131)
    song("music_victory", 120, 60, "major", [0, 3, 4, 0], 8, "menu", 61, 0.8)
    sfx()
    sfx_w4()
