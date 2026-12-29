"""Single-object reference images for Tripo (one clean object, 3/4 front view, plain background).

Each image is an OpenAI edit of the approved concept art (art/concept/approved/), so the 3D models match what was approved.
Output: art/model_refs/<asset>.png (existing files are skipped).
Usage: python3 tools/art/model_refs.py [asset ...]
"""
import base64
import concurrent.futures as cf
import os
import sys

import requests

K = os.environ["OPENAI_API_KEY"]
ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
APPROVED = os.path.join(ROOT, "art/concept/approved")
OUT = os.path.join(ROOT, "art/model_refs")
os.makedirs(OUT, exist_ok=True)

CLEAN = (" Single object only, centred, whole object in frame with margin, three-quarter front view, even soft studio"
         " lighting, no shadows on the floor, plain light grey background, no text, no logo. Original design for the game"
         " NABZ: SKY RUNNER; do not imitate any existing game character or prop.")

# asset: (approved concept to follow, prompt)
A = {
    "nabz": ("01_nabz_turnaround.jpg",
             "Full-body 3D character model reference of Nabz exactly as on the turnaround sheet: same face, big dark curls,"
             " teal goggles on his hair, pearl-white suit with gold seams and gold chest core, coral scarf hanging down"
             " (not flying), navy fingerless gloves, navy wrist gauntlet, white high-tops with teal soles. Standing in a"
             " relaxed A-pose, arms 30 degrees away from the body, legs slightly apart, looking forward."),
    "zuzu": ("07_zuzu_and_drones.jpg",
             "Zuzu the pearl-shaped white helper drone with the thin gold band, small gold antenna and one round teal eye"
             " light, exactly as in the sheet, neutral happy expression."),
    "scout_drone": ("07_zuzu_and_drones.jpg",
                    "One grey Scout Drone from the sheet: rounded toy-like hovering robot, single coral eye light, small"
                    " side fins."),
    "thornback": ("06_thornback_boss.jpg",
                  "Thornback exactly as in the sheet: giant tortoise-like guardian of mossy sandstone and brass, three"
                  " glowing teal nodes on the shell, standing on all four legs, head forward."),
    "crown_gate": ("08_collectibles_gates.jpg",
                   "The Crown Gate from the sheet: a big gold ring gate with a crown shape on top, seen from the front,"
                   " standing upright, empty centre (no energy film)."),
    "sky_pearl": ("08_collectibles_gates.jpg",
                  "One Sky Pearl from the sheet: glowing cream teardrop gem with an antique-gold rim, standing upright."),
    "star_core": ("08_collectibles_gates.jpg",
                  "One Star Core from the sheet: coral five-point star crystal with an inner glow, standing upright."),
    "sky_key": ("08_collectibles_gates.jpg",
                "One Sky Key from the sheet: teal glowing ornate key, standing upright."),
    "floating_island": ("02_sky_isles_panorama.jpg",
                        "One floating island from the panorama: grassy jungle top with a few palms, layered red-sandstone"
                        " cliffs tapering to a rocky point underneath, small waterfall pouring off one edge, seen from the side."),
    "sandstone_tower": ("02_sky_isles_panorama.jpg",
                        "One carved sandstone tower from the panorama: round ancient tower with arched windows, a teal-tiled"
                        " dome with a small gold spire, ivy on the stone, standing on a square base."),
    "palm_tree": ("02_sky_isles_panorama.jpg",
                  "One tropical palm tree as on the islands: curved trunk, lush bright-green fronds, coconuts, on a small"
                  " grass tuft."),
    "jungle_tree": ("05_rail_rush.jpg",
                    "One big rounded jungle tree as on the floating islands: thick twisting trunk, dense bright-green"
                    " canopy, a few hanging vines, on a small grass tuft."),
    # ---- Worlds 2 to 4 (the reference image is a path under art/concept/)
    "sky_dragon": ("w4/45_w4_cloud_kingdom.jpg",
                   "An original sky dragon creature for the Cloud Kingdom world, in the same painterly style and golden"
                   " palette: slim serpentine body with coral-red and gold scales, cream belly, two huge feathered wings spread"
                   " wide in a gliding pose, long tail, small horns, friendly-fierce face, mouth closed. Side three-quarter view,"
                   " flying pose, wings fully spread."),
    "sky_whale": ("w4/45_w4_cloud_kingdom.jpg",
                  "One sky whale exactly like the ones drifting in this kingdom: a gentle giant whale that swims through the"
                  " sky, soft blue-grey back, cream belly with grooves, long pectoral fins, small glowing teal spots along"
                  " its back, wide tail fluke, calm eye. Side three-quarter view, swimming pose."),
    "leviathan": ("w4/46_w4_boss_chase.jpg",
                  "The storm leviathan boss exactly as in this image: a giant sky serpent made of storm-blue armour plates"
                  " and thundercloud, glowing electric-blue cores along its body, gold horns, glowing eyes, body in a"
                  " gentle S-curve, head raised and looking forward, jaws closed. Side three-quarter view."),
    "cloud_palace": ("w4/45_w4_cloud_kingdom.jpg",
                     "One floating sky palace from this image: white marble palace with tiers, gold domes and slender gold"
                     " spires, arched windows, standing on a small fluffy cloud island base. Three-quarter view."),
    "aurora_warden": ("w3/34_w3_boss.jpg",
                      "The falcon-headed colossus boss exactly as in this image: a giant guardian of living blue glacier ice"
                      " with a falcon head, silver armour bands, glowing cyan star-heart in the chest, tall wings of aurora"
                      " light folded behind the shoulders, standing upright facing forward, arms at its sides."),
    "sand_colossus": ("w2_ref/W2_05_ColossusArena.png",
                      "The falcon-headed sandstone colossus from this arena image: a giant ancient guardian statue of carved"
                      " sandstone with gold bands and turquoise inlays, falcon-shaped head, glowing sun core in its chest,"
                      " standing upright facing forward, arms at its sides."),
    # ---- World 5: Abyssal Kingdom
    "eternal_leviathan": ("w5/57_w5_leviathan_ocean.jpg",
                          "The Eternal Leviathan exactly as in this image: a colossal ancient sea serpent with abyssal blue armour"
                          " plates, glowing cyan energy channels, crystal growths along its spine, huge fins, several glowing eyes,"
                          " long articulated body in a gentle S-curve, head raised, jaws closed. Side three-quarter view."),
    "crystal_ray": ("w5/55_w5_astral_ocean.jpg",
                    "One crystal ray like the manta rays gliding in this image: a large graceful manta ray with translucent"
                    " crystal-blue wings, glowing teal and violet patterns, long thin tail, wings spread wide. Top three-quarter view."),
    "deep_kraken": ("w5/52_w5_drowned_city.jpg",
                    "An original deep-sea kraken guardian for this drowned kingdom: a giant octopus-like creature with dark"
                    " indigo skin, glowing cyan rune markings, ancient gold armour bands on its head, eight long curling"
                    " tentacles spread out, large glowing eyes. Front three-quarter view."),
    "coral_palace": ("w5/52_w5_drowned_city.jpg",
                     "One drowned palace from this image: a tall underwater palace of pale stone with gold domes and slender"
                     " spires, covered in glowing pink, teal and orange coral and sea plants, on a rocky reef base. Three-quarter view."),
    # ---- Worlds 6 to 8 (references are the user's images)
    "era_colossus": ("w5_ref/dream7_fire_dragon.png",
                     "An original giant ancient guardian statue for a fire world where three ages have melted together: a"
                     " colossal bronze Greek warrior body wearing a Japanese samurai helmet and shoulder armour, holding a"
                     " golden Egyptian pharaoh staff, cracks glowing with molten orange light, frost on one shoulder,"
                     " standing upright facing forward."),
    "dream_castle": ("w5_ref/dream3_cosmic_castle.png",
                     "One fantasy castle from this image: white and gold castle with tall slender spires, domes and arched"
                     " windows glowing warmly, standing on a small rocky floating island base. Three-quarter view."),
    "moon_citadel": ("w5_ref/dream8_moon_citadel.png",
                     "The moon citadel from this image: a tall silver-blue gothic citadel of many sharp spires and a great"
                     " glowing arched gate, standing on a circular base ringed by glowing rune roads. Three-quarter view."),
}


def run(name):
    src, prompt = A[name]
    out = os.path.join(OUT, name + ".png")
    if os.path.exists(out):
        return name, "exists"
    path = os.path.join(ROOT, "art/concept", src) if "/" in src else os.path.join(APPROVED, src)
    with open(path, "rb") as fh:
        r = requests.post("https://api.openai.com/v1/images/edits",
                          headers={"Authorization": "Bearer " + K}, timeout=900,
                          data={"model": "gpt-image-2", "prompt": prompt + CLEAN, "size": "1024x1024",
                                "quality": "high", "n": "1"},
                          files=[("image[]", (os.path.basename(src), fh, "image/png" if src.endswith(".png") else "image/jpeg"))])
    if r.status_code != 200:
        return name, f"{r.status_code} {r.text[:300]}"
    with open(out, "wb") as f:
        f.write(base64.b64decode(r.json()["data"][0]["b64_json"]))
    return name, "ok"


if __name__ == "__main__":
    names = sys.argv[1:] or list(A)
    with cf.ThreadPoolExecutor(4) as ex:
        for n, st in ex.map(run, names):
            print(n, st, flush=True)
