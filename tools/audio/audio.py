"""NABZ: SKY RUNNER original music and sound effects (ElevenLabs).
Music: Eleven Music API (/v1/music). If the account plan has no music access, falls back to 22-second loops from the
sound-generation API. SFX: /v1/sound-generation. Output: out/audio/<name>.mp3 and audio-log.txt.
Needs ELEVENLABS_API_KEY in the environment (repository secret in CI). All prompts describe original music only.
"""
import concurrent.futures as cf
import os
import sys

import requests

K = os.environ["ELEVENLABS_API_KEY"]
OUT = os.path.join(os.getcwd(), "out/audio")
os.makedirs(OUT, exist_ok=True)
H = {"xi-api-key": K, "Content-Type": "application/json"}
NO = " Original composition, instrumental only, no vocals, no lyrics, loopable ending that flows back into the start."

MUSIC = {
 "music_menu": (60, "Bright heroic cinematic adventure theme for a kids VR sky-racing game title screen, soaring strings, gold brass, sparkling bells, gentle drums, 112 bpm, uplifting and magical."),
 "music_w1_ride": (120, "Fast energetic adventure ride music, 150 bpm, driving drums and claps, punchy synth bass, bright synth arpeggios and soaring orchestral strings, sky islands and roller coasters, joyful, adrenaline, keeps building."),
 "music_w2_ride": (120, "Fast desert adventure ride music, 148 bpm, big tribal-style percussion and darbuka-like hand drums, deep pulsing bass, plucked oud-like strings and hijaz-flavoured melodic hook, cinematic brass hits, sandstorm energy, adrenaline."),
 "music_boss_w1": (100, "Epic boss battle music for a kids VR game, 160 bpm, heavy drums, choir-like synth pads without words, urgent strings ostinato, big brass stabs, tense but fun, rising intensity."),
 "music_boss_w2": (100, "Epic desert boss battle music, 165 bpm, thunderous taiko and frame drums, distorted bass, middle-eastern scale string runs, dark brass, menacing giant creature, relentless and exciting."),
 "music_victory": (20, "Short triumphant victory fanfare, orchestral brass and bells, bright and celebratory, ends on a big major chord."),
}
SFX = {
 "sfx_lock": (0.6, "Short futuristic target lock-on beep, two quick rising electronic tones, clean UI sound."),
 "sfx_acquire": (0.4, "Single soft electronic targeting click, sci-fi UI."),
 "sfx_laser": (1.5, "Continuous bright sci-fi energy laser beam humming and crackling."),
 "sfx_zap": (0.6, "Quick energy blaster shot, pew, bright sci-fi."),
 "sfx_shield_hit": (0.6, "Metallic clank of an energy shot bouncing off armour, ricochet."),
 "sfx_roar": (2.5, "Huge deep roar of a giant desert reptile monster, rumbling, echoing, not human."),
 "sfx_hiss": (1.5, "Large reptile hiss and growl, menacing."),
 "sfx_screech": (1.5, "Flying reptile screech diving overhead, wind rush."),
 "sfx_burst": (1.5, "Explosion of sand bursting out of the ground, heavy thump and sand spray."),
 "sfx_stomp": (1.2, "Gigantic creature footstep, deep ground-shaking thud."),
 "sfx_charge": (1.5, "Energy weapon charging up, rising whine, sci-fi."),
 "sfx_blast": (1.2, "Big magical energy cannon blast, boom."),
 "sfx_pod": (1.0, "Magical treasure capsule opening, sparkling chime and whoosh, rewarding."),
 "sfx_rare": (2.0, "Rare legendary item reward, magical shimmering chord and bells."),
 "sfx_crumble": (2.0, "Stone blocks crumbling and falling, rocks breaking."),
 "sfx_blade": (1.5, "Giant stone blade spinning and whooshing past."),
 "sfx_geyser": (1.5, "Geyser erupting, rushing hiss of sand and water."),
 "sfx_hurt": (0.6, "Cartoon impact thud with a short electronic warning buzz."),
}


def music(name, secs, prompt):
    path = os.path.join(OUT, name + ".mp3")
    if os.path.exists(path):
        return f"{name}: exists"
    r = requests.post("https://api.elevenlabs.io/v1/music", headers=H,
                      json={"prompt": prompt + NO, "music_length_ms": secs * 1000, "model_id": "music_v1"}, timeout=600)
    if r.status_code == 200 and len(r.content) > 10000:
        open(path, "wb").write(r.content)
        return f"{name}: music {len(r.content)//1024} KB"
    note = f"music api {r.status_code}: {r.text[:160]}"
    # fallback: a 22 s loop from the sound-generation model
    r2 = requests.post("https://api.elevenlabs.io/v1/sound-generation", headers=H,
                       json={"text": prompt + " Seamless music loop.", "duration_seconds": 22, "prompt_influence": 0.6}, timeout=300)
    if r2.status_code == 200:
        open(path, "wb").write(r2.content)
        return f"{name}: LOOP fallback ({note})"
    return f"{name}: FAILED {note} / sfx {r2.status_code} {r2.text[:120]}"


def sfx(name, secs, prompt):
    path = os.path.join(OUT, name + ".mp3")
    if os.path.exists(path):
        return f"{name}: exists"
    r = requests.post("https://api.elevenlabs.io/v1/sound-generation", headers=H,
                      json={"text": prompt, "duration_seconds": max(0.5, secs), "prompt_influence": 0.55}, timeout=300)
    if r.status_code == 200:
        open(path, "wb").write(r.content)
        return f"{name}: {len(r.content)//1024} KB"
    return f"{name}: FAILED {r.status_code} {r.text[:160]}"


if __name__ == "__main__":
    want = set(sys.argv[1:])
    jobs = []
    with cf.ThreadPoolExecutor(4) as ex:
        for n, (s, p) in MUSIC.items():
            if not want or n in want:
                jobs.append(ex.submit(music, n, s, p))
        for n, (s, p) in SFX.items():
            if not want or n in want:
                jobs.append(ex.submit(sfx, n, s, p))
        for j in jobs:
            print(j.result(), flush=True)
