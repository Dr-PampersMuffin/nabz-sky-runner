"""NABZ: SKY RUNNER concept art (OpenAI gpt-image-2), same pipeline as Khazna's concept_v2.py.

Hero images are edits that use Nabil's reference photos (art/ref/), so the stylised hero keeps his real face and hair.
Output: art/concept/v1/<name>.png. Existing files are skipped, so a re-run only makes what is missing.
Usage: python3 tools/art/concept.py [name ...]
Needs OPENAI_API_KEY in the environment (a repository secret in CI).
"""
import base64
import concurrent.futures as cf
import os
import sys

import requests

K = os.environ["OPENAI_API_KEY"]
ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(ROOT, "art/concept/v1")
os.makedirs(OUT, exist_ok=True)
# Nabil's reference photos are never stored in the repo: CI writes them from the NABIL_REF_A / NABIL_REF_B secrets
# (base64 JPEG) into a temporary folder and passes it in NABZ_REF_DIR.
REF_DIR = os.environ.get("NABZ_REF_DIR", os.path.join(ROOT, "art/ref"))
REFS = [os.path.join(REF_DIR, n) for n in ("nabil_ref_a.jpg", "nabil_ref_b.jpg")]
TURN = os.path.join(OUT, "01_nabz_turnaround.png")

ORIGINAL = (" This is an original game with its own original world and characters: do not imitate any existing video game,"
            " character, mascot, logo or level design. No checkered track surfaces, no spiky animal characters. No text,"
            " no logos, no watermark.")
LOOK = (" Nabz is an 11-year-old boy based on the reference photos: the same face, warm smile, light-olive skin and the same"
        " big voluminous dark curly hair. Stylised premium 3D animated-feature look, appealing and recognisable, not photo-real."
        " Outfit, identical in every image: a pearl-white athletic runner suit with thin antique-gold seams, a round glowing"
        " gold Sky Core emblem on the chest, a long flowing coral-red wind scarf, navy fingerless gloves with thin teal light"
        " lines, a navy wrist gauntlet with a small glowing screen on the left forearm, white high-top sneakers with glowing"
        " teal soles, small teal visor goggles pushed up into his curls. Kid-friendly, modest, energetic.")

# name: (uses_hero, reference, size, prompt)
P = {
 "01_nabz_turnaround": (True, "photos", "1536x1024",
  "Character design turnaround sheet of NABZ, the hero of the VR game NABZ: SKY RUNNER. Front view, side view, back view and"
  " three-quarter view in a neutral studio, standing in a confident ready-to-run pose, plus one small close-up of his face"
  " grinning. Exactly the same proportions, outfit and hair in every view. Clean light-grey background, soft studio light."),
 "02_sky_isles_panorama": (False, None, "1536x1024",
  "First-person view from a VR headset: you stand at the start of a smooth pearl-white running track with glowing teal light"
  " strips along both edges and bright gold chevron arrows pointing forward. The track sweeps out over the void and drops into"
  " a giant loop, then corkscrews around a waterfall pouring off a floating island. Lush jungle islands float above a sparkling"
  " turquoise sea, carved sandstone towers and arches on the islands, huge white clouds, a gigantic gold ring gate with a crown"
  " shape on top hanging in the sky ahead. Bright sunny saturated colours, painterly stylised 3D, enormous sense of height and scale."),
 "03_mega_coaster_drop": (True, "turn", "1536x1024",
  "Dynamic action shot: Nabz racing down an almost vertical drop on the pearl-white track with teal edge lights and gold chevrons,"
  " curls blown back, coral scarf streaming, huge grin, teal speed trails from his sneakers. Below him the track bends into a"
  " gigantic loop over the sea and a double corkscrew wraps around a floating island with a waterfall. Motion blur, wind streaks,"
  " sparkling cream teardrop-shaped gem collectibles in a spiral along the track. Stylised 3D game key art, dramatic low camera."),
 "04_sky_dive_crown_gates": (True, "turn", "1536x1024",
  "Nabz free-falling and gliding through a chain of giant gold ring gates topped with crown shapes, each gate the size of a house,"
  " high above a sea of clouds with floating jungle islands below. Arms spread, coral scarf flowing, teal light trails behind him,"
  " sunbeams through clouds. Feeling of pure speed and freedom. Stylised 3D game key art."),
 "05_rail_rush": (True, "turn", "1536x1024",
  "Nabz grinding on a glowing gold energy rail that spirals around an enormous ancient tree growing on a floating island,"
  " sparks flying from his sneakers, two small rounded grey fog-coloured hover drones with coral eye lights chasing him."
  " Other rails branch off to different islands. Bright daylight, stylised 3D action game shot."),
 "06_thornback_boss": (False, None, "1536x1024",
  "Creature design sheet for THORNBACK, the first boss: a giant ancient tortoise-like guardian made of mossy sandstone and brass"
  " machinery, shell of overgrown stone plates with three glowing teal energy nodes, wisps of grey fog leaking from its joints,"
  " heavy and powerful but kid-friendly, not gory or terrifying. Front, side, three-quarter views and a rolling charge pose."
  " Jungle island arena background, stylised 3D."),
 "07_zuzu_and_drones": (False, None, "1536x1024",
  "Prop and character sheet: ZUZU, a small friendly pearl-shaped flying helper drone, glossy white with a thin gold band and one"
  " round teal eye light, tiny thruster glow underneath, cute and expressive, several poses. Also two enemy SCOUT DRONES:"
  " rounded toy-like hovering robots in grey fog colours with a single coral eye light. Clean light background, stylised 3D."),
 "08_collectibles_gates": (False, None, "1536x1024",
  "Game asset sheet: SKY PEARL (glowing cream teardrop gem with an antique-gold rim, the main collectible, shown single, in a"
  " spiral cluster and in a sparkle pickup burst), STAR CORE (coral five-point star crystal with inner glow), SKY KEY (teal glowing"
  " key), CROWN GATE (giant gold ring gate with a crown shape on top and a soft energy film inside), BOOST PAD (pearl track"
  " section with pulsing gold chevrons). Clean dark navy background, premium stylised 3D game assets."),
 "09_vr_first_person_hud": (False, None, "1536x1024",
  "What the player sees inside a VR headset in NABZ: SKY RUNNER, first person. The player's own hands in navy fingerless gloves"
  " with teal light lines are visible at the bottom; the left wrist wears a navy gauntlet with a small glowing screen showing a"
  " gem count. Ahead, the pearl-white track with teal edges and gold chevrons rushes toward a giant gold crown gate, floating"
  " jungle islands and sea below, a coral targeting diamond locked onto a small grey drone. Clean, uncluttered, immersive."),
 "10_key_art_poster": (True, "turn", "1024x1536",
  "Vertical store key art poster for NABZ: SKY RUNNER. Nabz leaping toward the viewer off the end of a pearl-white track, arms"
  " wide, big grin, curls and coral scarf flying, a giant gold crown gate behind him, floating jungle islands, a huge loop of track"
  " curling through the sky, sea and clouds far below. Leave clean empty sky at the top third for the logo. Stylised 3D, epic."),
}

LOGO = ' Premium AAA video game logo, glossy and high-end, rendered like polished metal and crystal with studio lighting, crisp bevelled edges, subtle sparkle highlights, perfectly legible from far away, centred, isolated on a plain flat deep-navy background (#0E2A47) with nothing else on it, no other text, no characters, no mascot. Completely original logo design: do not imitate any existing game logo, no winged banner, no blue-and-yellow badge, no ring around the name.'
P.update({
 "11_logo_a_crown_wind": (False, None, "1536x1024",
  "Logo reading exactly NABZ on the first line in huge chunky italic letters of polished antique gold with a pearl-white inner bevel,"
  " a long coral-red wind ribbon sweeping through and behind the letters, a small gold crown sitting on the Z, teal speed streaks"
  " trailing to the left; second line, smaller, SKY RUNNER in clean pearl-white italic capitals on a slim deep-navy plate with gold trim." + LOGO),
 "12_logo_b_sky_gem": (False, None, "1536x1024",
  "Logo reading exactly NABZ in bold forward-leaning letters made of glowing pearl-white crystal outlined in thick antique gold,"
  " the A shaped like a launch ramp with a teal comet trail shooting off it, the dot-free letters catching sunlight; under it SKY RUNNER"
  " in coral-red chrome italic capitals with a thin gold underline that becomes a speed line." + LOGO),
 "13_logo_c_loop": (False, None, "1536x1024",
  "Logo reading exactly NABZ in heavy dynamic gold-chrome letters with deep-navy outline and coral inner glow, a pearl-white track"
  " ribbon with tiny gold chevrons looping once around the word like a roller coaster loop, a sparkling teardrop gem as an accent;"
  " SKY RUNNER underneath in wide-spaced teal-and-white metallic italic capitals." + LOGO),
})

P.update({
 "14_title_emblem": (True, "turn", "1024x1024",
  "Title-screen emblem for NABZ: SKY RUNNER: Nabz bursting forward out of the centre of a big glossy antique-gold Crown Gate ring"
  " (a thick gold ring with a small gold crown on top), one arm reaching toward the viewer, big grin, coral scarf streaming, teal"
  " light trails from his sneakers, a burst of gold sparkles around the ring. The ring and Nabz are the only things in the image,"
  " centred with margin, isolated on a plain flat deep-navy background (#0E2A47) with nothing else on it. Polished premium 3D render."),
 "15_sky_panorama": (False, None, "1536x1024",
  "Seamless 360-degree equirectangular panorama of the Sky Isles for a VR skybox: horizon exactly across the middle, bright blue sky"
  " with warm sun rays and big soft white clouds in the upper half, a vast sea of clouds below the horizon with many distant floating"
  " jungle islands of red sandstone cliffs, waterfalls pouring into the clouds, small carved sandstone towers with teal domes, a giant"
  " ancient tree on one far island wrapped in thin gold spiral rails. Everything far away (no foreground objects), left and right edges"
  " must match seamlessly, painterly stylised 3D, rich and luminous. No characters, no text."),
 "19_desert_panorama": (False, None, "1536x1024",
  "Seamless 360-degree equirectangular panorama of the Sunken Desert for a VR skybox: horizon exactly across the middle, warm golden"
  " late-afternoon sky with a big low sun, thin high clouds and a pale moon. Below the horizon a vast desert of tall sculpted orange dunes"
  " half flooded by a calm turquoise inland sea, the domes, arches and leaning towers of an ancient sandstone city sinking into the sand and"
  " water, rivers of sand pouring off cliffs like waterfalls, palm oases, a distant swirling sandstorm wall. Everything far away (no"
  " foreground objects), left and right edges must match seamlessly, painterly stylised 3D, rich warm saturated colours. No characters, no text."),
 "20_tex_sand": (False, None, "1024x1024", "Golden desert sand with fine wind ripples and a few tiny pebbles. Seamless tileable texture, edges wrap perfectly left-right and top-bottom, flat even lighting with no shadows or vignette, photographic detail, straight top-down orthographic view, square. No objects, no text."),
 "21_tex_sandstone": (False, None, "1024x1024", "Weathered warm orange sandstone rock face with layered strata, cracks and erosion. Seamless tileable texture, edges wrap perfectly left-right and top-bottom, flat even lighting with no shadows or vignette, photographic detail, straight top-down orthographic view, square. No objects, no text."),
 "22_tex_grass": (False, None, "1024x1024", "Lush green meadow grass seen from above, dense blades, small clover and a few tiny wildflowers, rich natural colour. Seamless tileable texture, edges wrap perfectly left-right and top-bottom, flat even lighting with no shadows or vignette, photographic detail, straight top-down orthographic view, square. No objects, no text."),
 "23_tex_mossrock": (False, None, "1024x1024", "Grey granite rock with patches of green moss and lichen. Seamless tileable texture, edges wrap perfectly left-right and top-bottom, flat even lighting with no shadows or vignette, photographic detail, straight top-down orthographic view, square. No objects, no text."),
 "24_tex_temple": (False, None, "1024x1024", "Ancient carved sandstone temple wall blocks with worn geometric relief patterns and faint gold inlay, original design. Seamless tileable texture, edges wrap perfectly left-right and top-bottom, flat even lighting with no shadows or vignette, photographic detail, straight top-down orthographic view, square. No objects, no text."),
 "25_tex_scales": (False, None, "1024x1024", "Rough reptile skin of large overlapping armoured scales, sandy ochre with darker bands, original creature skin. Seamless tileable texture, edges wrap perfectly left-right and top-bottom, flat even lighting with no shadows or vignette, photographic detail, straight top-down orthographic view, square. No objects, no text."),
 "26_tree_lush": (False, None, "1024x1536", "A tall lush broadleaf tree with a full rounded green canopy and a strong brown trunk. Isolated single object centred, full object visible with a margin, on a perfectly flat solid pure magenta (#FF00FF) background with no shadow, no ground, no gradient, side view at eye level, natural daylight, highly detailed photoreal-stylised game asset. No text."),
 "27_tree_blossom": (False, None, "1024x1536", "A fantasy blossom tree with a wide canopy of pink and coral flowers and a twisting trunk. Isolated single object centred, full object visible with a margin, on a perfectly flat solid pure magenta (#FF00FF) background with no shadow, no ground, no gradient, side view at eye level, natural daylight, highly detailed photoreal-stylised game asset. No text."),
 "28_tree_palm": (False, None, "1024x1536", "A tall desert date palm tree with a curved trunk and a full crown of green fronds. Isolated single object centred, full object visible with a margin, on a perfectly flat solid pure magenta (#FF00FF) background with no shadow, no ground, no gradient, side view at eye level, natural daylight, highly detailed photoreal-stylised game asset. No text."),
 "29_tree_pine": (False, None, "1024x1536", "A tall dense green pine tree, natural shape. Isolated single object centred, full object visible with a margin, on a perfectly flat solid pure magenta (#FF00FF) background with no shadow, no ground, no gradient, side view at eye level, natural daylight, highly detailed photoreal-stylised game asset. No text."),
})

GAME = (" In-game screenshot from inside a VR headset, first-person view at eye height, realistic stylised 3D game graphics"
        " (high-end real-time rendering, rich detail, atmospheric depth, volumetric light), vivid saturated colours.")
P.update({
 "16_preview_drop": (False, None, "1536x1024",
  "Stage 1 FIRST LIGHT, the big drop: you stand at the crest of a pearl-white track with teal glowing edges and gold chevrons that"
  " plunges almost vertically 100 metres down into a lush jungle canyon. Below: a turquoise river, three tall waterfalls with mist"
  " and a rainbow, giant flowering trees in pink, orange and purple, ancient sandstone ruins wrapped in vines, a giant gold Crown"
  " Gate ring over the track far below, Aether Shard crystals glowing cyan along the track, birds flying past, sun rays through"
  " the mist, floating islands in the distance. The rider's own navy fingerless gloves with teal lines grip the air at the bottom"
  " of the view. Heart-in-your-throat height and speed." + GAME),
 "17_preview_loop": (False, None, "1536x1024",
  "Stage 1 FIRST LIGHT, the giant loop: the view from halfway up a huge vertical loop of pearl-white track with teal edge lights,"
  " the world tilting, a massive waterfall pouring right beside the loop from a floating island, spray and mist sparkling in the sun,"
  " rainbow arcs, cyan Aether Shard crystals spiralling through the loop, speed streaks of wind, lush jungle and giant colourful"
  " flowers on the islands, teal light trails from the rider's gloved fingertips." + GAME),
 "18_preview_skydive": (False, None, "1536x1024",
  "Stage 1 FIRST LIGHT, the sky dive: flying with arms spread like wings (the rider's navy fingerless gloves with teal light trails"
  " visible at both sides of the view) toward a chain of six giant glowing gold Crown Gates curving through a canyon of floating"
  " jungle islands, each gate bursting with gold sparkles, golden hour sunlight, sea of clouds far below, flocks of birds, a giant"
  " ancient tree with gold spiral rails ahead, and in the distance the glowing gold Sky Crown on the final island." + GAME),
 "30_w3_entry": (False, None, "1536x1024", "First-person view from a gliding crystal-silver race track with glowing violet and aqua chevrons and gold edge rails, plunging into a vast valley of frozen floating ice spires and crystal mountains under a night sky filled with green, violet and pink aurora curtains, glowing ice temples on the peaks, a crystal gate arch ahead. Painterly stylised 3D game concept art, rich saturated magical colours, cinematic light, high detail, no text, no people."),
 "31_w3_ice_luge": (False, None, "1536x1024", "A twisting ice-luge race track tube carved through a glowing blue glacier canyon, frozen waterfalls hanging like chandeliers, giant ice crystals glowing violet and aqua, aurora light from above, snow sparkles in the air, a corkscrew ahead. Painterly stylised 3D game concept art, rich saturated magical colours, cinematic light, high detail, no text, no people."),
 "32_w3_aurora_flight": (False, None, "1536x1024", "First-person sky dive through rippling aurora curtains and a chain of floating crystal rings above a sea of clouds and snow-capped floating islands, shooting stars, twin moons, glowing chevron guide path of light. Painterly stylised 3D game concept art, rich saturated magical colours, cinematic light, high detail, no text, no people."),
 "33_w3_crystal_cavern": (False, None, "1536x1024", "A gigantic crystal cavern with rotating rings of glowing ice and gold, the race track spiralling up the walls and across the ceiling, bioluminescent crystals in violet, aqua and pink, light shafts from cracks above, floating frozen platforms. Painterly stylised 3D game concept art, rich saturated magical colours, cinematic light, high detail, no text, no people."),
 "34_w3_boss": (False, "art/concept/w2_ref/W2_05_ColossusArena.png", "1536x1024", "Re-imagine this falcon-headed stone colossus guardian as the final boss of an ice and aurora world: carved stone, gold and frost armour, glowing aqua and violet cores in its chest and arms, icy feathers, rising from a frozen circular arena of ice and gold with glowing launch geysers of ice, aurora sky at night, crystal spires around. Painterly stylised 3D game concept art, rich saturated magical colours, cinematic light, high detail, no text, no people."),
 "35_w3_finish": (False, None, "1536x1024", "A frozen sky citadel of ice and gold on a floating mountain under aurora skies, a giant golden crown restored on its top radiating light, a violet and gold portal ring on a stone and ice dais glowing with the next world inside, frozen waterfalls, crystal pines. Painterly stylised 3D game concept art, rich saturated magical colours, cinematic light, high detail, no text, no people."),
 "36_w2_sky_sunset": (False, None, "1536x1024", "Seamless 360-degree equirectangular panorama for a VR skybox, horizon exactly across the middle: a golden-hour desert, warm orange sun low on the horizon with rays, pink and violet clouds, layered red sandstone mesas and buttes on the horizon all around, tall amber dunes, a distant ruined temple city with arches and an aqueduct, a distant turquoise oasis. Everything far away, no foreground, left and right edges must match seamlessly, painterly stylised 3D, rich warm colours, no text."),
 "37_w3_sky": (False, None, "1536x1024", "Seamless 360-degree equirectangular panorama for a VR skybox, horizon exactly across the middle: a magical night sky full of huge green, violet and pink aurora curtains, a starry galaxy band, two moons, shooting stars; below the horizon a sea of soft glowing clouds with distant floating ice mountains, crystal spires and a glowing ice citadel. Everything far away, no foreground, left and right edges must match seamlessly, painterly stylised 3D, rich luminous colours, no text."),
 "38_tex_ice": (False, None, "1024x1024", "Clear blue glacier ice with deep cracks, frozen bubbles and frost, glowing faintly cyan. Seamless tileable texture, edges wrap perfectly left-right and top-bottom, flat even lighting with no shadows or vignette, photographic detail, straight top-down orthographic view, square. No objects, no text."),
 "39_tex_snow": (False, None, "1024x1024", "Fresh sparkling snow surface with soft wind ripples and tiny ice crystals, cool blue-white. Seamless tileable texture, edges wrap perfectly left-right and top-bottom, flat even lighting with no shadows or vignette, photographic detail, straight top-down orthographic view, square. No objects, no text."),
 "40_tex_frostrock": (False, None, "1024x1024", "Dark blue-grey mountain rock covered with frost, ice veins and patches of snow. Seamless tileable texture, edges wrap perfectly left-right and top-bottom, flat even lighting with no shadows or vignette, photographic detail, straight top-down orthographic view, square. No objects, no text."),
 "41_tree_frostpine": (False, None, "1024x1536", "A tall snow-covered pine tree with icy blue needles and glowing frost crystals on the branches. Isolated single object centred, full object visible with a margin, on a perfectly flat solid pure magenta (#FF00FF) background with no shadow, no ground, no gradient, side view at eye level, highly detailed stylised game asset. No text."),
 "42_w4_jetstream": (False, None, "1536x1024", "First-person view surfing a glowing ribbon of living wind, a jetstream of white-gold light with no rails, snaking at enormous speed between towering sunlit cumulus cloud cliffs of a sky kingdom, two more parallel jetstreams above and to the side, white marble cloud palaces with gold domes, intense speed lines and wind streaks rushing past. Painterly stylised 3D game concept art, rich saturated colours, cinematic light, high detail, no text, no people."),
 "43_w4_sound_barrier": (False, None, "1536x1024", "First-person moment of breaking the sound barrier high above a sea of clouds: a white vapour cone shock collar bursting around the viewer, a ring-shaped shockwave blasting a tunnel straight through a giant wall of cloud, golden sunlight pouring through the hole, sky kingdom towers beyond, extreme motion blur at the edges. Painterly stylised 3D game concept art, rich saturated colours, cinematic light, high detail, no text, no people."),
 "44_w4_wingsuit_canyon": (False, None, "1536x1024", "First-person wingsuit proximity flight at extreme speed through a narrow canyon carved in giant storm clouds, walls of cloud lit from inside by lightning, a glowing trail of golden rings threading the canyon, floating stone sky bridges and waterfalls falling into the clouds, rain streaks. Painterly stylised 3D game concept art, rich saturated colours, cinematic light, high detail, no text, no people."),
 "45_w4_cloud_kingdom": (False, None, "1536x1024", "A vast floating Cloud Kingdom at golden hour: white and gold palaces on cloud islands linked by rainbow light bridges, sky whales drifting between them, giant spinning wind turbines and sails, a glowing speed track of light weaving through it all at high speed. Painterly stylised 3D game concept art, rich saturated colours, cinematic light, high detail, no text, no people."),
 "46_w4_boss_chase": (False, None, "1536x1024", "An original giant storm leviathan boss made of thunderclouds and armoured plates with glowing electric-blue cores, flying at full speed through a storm with lightning; the viewer chases it on a glowing jetstream, the leviathan's tail whipping lightning bolts back, a broken sky castle in the background. Painterly stylised 3D game concept art, rich saturated colours, cinematic light, high detail, no text, no people."),
 "47_w4_hyperspeed": (False, None, "1536x1024", "First-person hyperspeed boost run across a mirror-still lake of clouds at sunset, the world stretched into streaks of gold and pink light, a tunnel of glowing rings collapsing toward the viewer, the reflection of the sun racing below, sonic shockwave ripples spreading across the cloud surface. Painterly stylised 3D game concept art, rich saturated colours, cinematic light, high detail, no text, no people."),
 "48_w4_sky": (False, None, "1536x1024", "Seamless 360-degree equirectangular panorama for a VR skybox, horizon exactly across the middle: a radiant golden-hour sky kingdom, a warm low sun, towering sunlit cumulus cloud mountains in gold, rose and white, soft blue sky above with thin high clouds, far floating white marble palaces with gold domes on cloud islands, sky whales drifting far away, a faint rainbow; below the horizon an endless soft sea of clouds glowing gold and pink. Everything far away, no foreground, left and right edges must match seamlessly, painterly stylised 3D, luminous colours, no text."),
 "49_tex_marble": (False, None, "1024x1024", "Polished white marble with soft grey and thin gold veins. Seamless tileable texture, edges wrap perfectly left-right and top-bottom, flat even lighting with no shadows or vignette, photographic detail, straight top-down orthographic view, square. No objects, no text."),
 "50_cloud_sprites": (False, None, "1024x1024", "A 2 by 2 grid of four separate soft fluffy cumulus cloud puffs, each one isolated and centred in its own quarter with a wide empty margin, bright white tops with soft grey-lavender shaded undersides, volumetric and photoreal, on a perfectly pure black background, nothing touching the edges of its quarter, no text."),
 "51_storm_sprites": (False, None, "1024x1024", "A 2 by 2 grid of four separate dark billowing storm cloud masses, each isolated and centred in its own quarter with a wide empty margin, slate-blue and violet-grey with faint inner glow of lightning in two of them, volumetric and photoreal, on a perfectly pure black background, nothing touching the edges of its quarter, no text."),
 "52_w5_drowned_city": (False, "art/concept/w5_ref/dream5_underwater_city.png", "1536x1024", "Re-imagine this as the arrival in the Abyssal Kingdom, first-person view swimming down at speed toward a vast luminous drowned city of domes, spires and coral palaces, a colossal whale gliding overhead through moonlit shafts of light, glowing rivers of light winding between the buildings, schools of fish swirling in spirals, bioluminescent coral in pink, teal and gold. Painterly stylised 3D game concept art for a VR game, rich luminous colours, cinematic light, high detail, original designs, no text, no people except where described."),
 "53_w5_current_ride": (False, "art/concept/w5_ref/dream5_underwater_city.png", "1536x1024", "First-person view riding a fast swirling underwater current, a glowing spiral ribbon of water and tiny fish that carries the viewer like a roller coaster between towering coral palace spires and ancient underwater temples, the current loops and corkscrews ahead, gold rings to swim through, deep sapphire water and turquoise light shafts. Painterly stylised 3D game concept art for a VR game, rich luminous colours, cinematic light, high detail, original designs, no text, no people except where described."),
 "54_w5_waterfall_gate": (False, "art/concept/w5_ref/dream4_purple_falls.png", "1536x1024", "A giant waterfall pouring off a floating island, and halfway down the falling water turns into a starfield and flows into outer space; first-person view diving straight into the falling water, the boundary between ocean and cosmos glowing violet and cyan, planets visible through the water below. This is the doorway between two realms. Painterly stylised 3D game concept art for a VR game, rich luminous colours, cinematic light, high detail, original designs, no text, no people except where described."),
 "55_w5_astral_ocean": (False, "art/concept/w5_ref/dream3_cosmic_castle.png", "1536x1024", "The Astral Ocean: an impossible ocean suspended in space, first-person view swimming through crystal-clear water full of stars, giant ringed planets glowing beneath the transparent water, floating islands with waterfalls, colossal glowing energy rings to swim through, a white and gold celestial palace on a floating rock, nebula clouds in teal and magenta. Painterly stylised 3D game concept art for a VR game, rich luminous colours, cinematic light, high detail, original designs, no text, no people except where described."),
 "56_w5_star_whale_ride": (False, None, "1536x1024", "First-person view riding on the back of an enormous star whale through the Astral Ocean, its skin dark blue filled with constellations and glowing teal spots, flying through a giant ring of light toward a nebula, smaller star whales and luminous crystal rays swimming alongside, planets and floating islands around. Painterly stylised 3D game concept art for a VR game, rich luminous colours, cinematic light, high detail, original designs, no text, no people except where described."),
 "57_w5_leviathan_ocean": (False, "art/concept/w4/46_w4_boss_chase.jpg", "1536x1024", "Re-imagine this storm serpent as its deep-ocean form, the Eternal Leviathan: a colossal ancient sea serpent with abyssal blue armour plates, glowing cyan energy channels, crystal growths along its spine, huge fins, several glowing eyes, rising out of the darkness beneath a sunken temple, its enormous eye opening, tiny figure for scale, light shafts from above, terrifying and majestic. Painterly stylised 3D game concept art for a VR game, rich luminous colours, cinematic light, high detail, original designs, no text, no people except where described."),
 "58_w5_sky_deep": (False, None, "1536x1024", "Seamless 360-degree equirectangular panorama for a VR skybox seen from deep underwater, horizon exactly across the middle: above, the rippling ocean surface far overhead glowing with moonlight and turquoise light shafts slanting down; around the horizon a vast drowned kingdom of distant domes, spires and coral cliffs fading into deep sapphire haze, a giant whale silhouette far away; below the horizon dark blue depths with faint bioluminescent glows. Everything far away, no foreground, left and right edges must match seamlessly, painterly stylised 3D, luminous, no text."),
 "59_w5_sky_astral": (False, None, "1536x1024", "Seamless 360-degree equirectangular panorama for a VR skybox: the Astral Ocean, an ocean suspended in outer space, horizon exactly across the middle; above, a starry galaxy sky with teal and magenta nebulae and a huge ringed planet; around the horizon floating islands with waterfalls and a distant white-gold celestial palace; below the horizon a transparent glowing ocean full of stars with giant planets glowing beneath the water. Everything far away, no foreground, left and right edges must match seamlessly, painterly stylised 3D, luminous colours, no text."),
 "60_tex_seasand": (False, None, "1024x1024", "Pale underwater sea-floor sand with soft ripples, tiny shells and faint blue light caustic patterns. Seamless tileable texture, edges wrap perfectly left-right and top-bottom, flat even lighting with no shadows or vignette, photographic detail, straight top-down orthographic view, square. No objects, no text."),
 "61_tex_coralstone": (False, None, "1024x1024", "Ancient pale sea-worn stone covered in tiny encrusting coral in pink, teal and orange, with small barnacles. Seamless tileable texture, edges wrap perfectly left-right and top-bottom, flat even lighting with no shadows or vignette, photographic detail, straight top-down orthographic view, square. No objects, no text."),
 "62_card_kelp": (False, None, "1024x1536", "One tall swaying kelp and sea-plant cluster with long golden-green fronds and small glowing teal bulbs. Isolated single object centred, full object visible with a margin, on a perfectly flat solid pure magenta (#FF00FF) background with no shadow, no ground, no gradient, side view at eye level, highly detailed stylised game asset. No text."),
 "63_card_coral": (False, None, "1024x1024", "One large branching sea fan and coral cluster in glowing pink, violet and teal with small anemones. Isolated single object centred, full object visible with a margin, on a perfectly flat solid pure magenta (#FF00FF) background with no shadow, no ground, no gradient, side view at eye level, highly detailed stylised game asset. No text."),
 "64_w6_sky_forge": (False, "art/concept/w5_ref/dream2_lava_canyon.png", "1536x1024", "Seamless 360-degree equirectangular panorama for a VR skybox, horizon exactly across the middle: the Forge of Ages, a sky split between fire and ice, one side a burning red-orange sky with volcanic eruptions and ash, the other side an icy blue sky with aurora, where they meet a glowing seam of molten gold light; around the horizon black volcanic mountains with ice crowns, a distant pyramid, a Japanese pagoda and a Greek temple on far cliffs, the ages melted together; below the horizon rivers of lava and glacier. Everything far away, no foreground, left and right edges must match seamlessly, painterly stylised 3D, luminous colours, no text."),
 "65_w7_sky_dream": (False, "art/concept/w5_ref/dream9_crystal_galaxy.png", "1536x1024", "Seamless 360-degree equirectangular panorama for a VR skybox, horizon exactly across the middle: the Fractured Dimension, a surreal dream sky with a galaxy and pastel nebula, upside-down castles hanging from floating islands, floating staircases and giant doors standing in the sky, enormous floating crystal formations refracting rainbow light, a giant clock face among the clouds; below the horizon a vast mirror lake reflecting everything perfectly. Everything far away, no foreground, left and right edges must match seamlessly, painterly stylised 3D, luminous colours, no text."),
 "66_w8_sky_moon": (False, "art/concept/w5_ref/dream8_moon_citadel.png", "1536x1024", "Seamless 360-degree equirectangular panorama for a VR skybox, horizon exactly across the middle: the Null Citadel, a starry night sky dominated by an enormous glowing moon and smaller moons, ringed planets, the milky way; around the horizon a silver-blue moon citadel of spires inside glowing circular rune roads, luminous celestial gardens with giant glowing trees on floating islands, purple waterfalls; below the horizon silver lunar plains and craters with glowing rivers of light. Everything far away, no foreground, left and right edges must match seamlessly, painterly stylised 3D, luminous colours, no text."),
 "67_tex_obsidian": (False, None, "1024x1024", "Black volcanic obsidian rock with thin glowing orange lava cracks and a few frost crystals. Seamless tileable texture, edges wrap perfectly left-right and top-bottom, flat even lighting with no shadows or vignette, photographic detail, straight top-down orthographic view, square. No objects, no text."),
 "68_tex_moonrock": (False, None, "1024x1024", "Pale silver-blue lunar rock with fine dust and tiny glowing blue crystal flecks. Seamless tileable texture, edges wrap perfectly left-right and top-bottom, flat even lighting with no shadows or vignette, photographic detail, straight top-down orthographic view, square. No objects, no text."),
 "69_card_sakura": (False, None, "1024x1536", "One elegant cherry blossom tree with glowing pink-orange blossoms like embers and a dark twisted trunk. Isolated single object centred, full object visible with a margin, on a perfectly flat solid pure magenta (#FF00FF) background with no shadow, no ground, no gradient, side view at eye level, highly detailed stylised game asset. No text."),
 "70_card_glowtree": (False, "art/concept/w5_ref/dream11_floating_trees.png", "1024x1536", "One magical luminous tree from this image with a twisted trunk and a canopy of glowing violet, blue and gold leaves with small glowing crystals. Isolated single object centred, full object visible with a margin, on a perfectly flat solid pure magenta (#FF00FF) background with no shadow, no ground, no gradient, side view at eye level, highly detailed stylised game asset. No text."),
})


def run(name):
    hero, ref, size, prompt = P[name]
    out = os.path.join(OUT, name + ".png")
    if os.path.exists(out):
        return name, "exists"
    full = prompt + (LOOK if hero else "") + ORIGINAL
    H = {"Authorization": "Bearer " + K}
    if not hero and ref and os.path.exists(os.path.join(ROOT, ref)):
        # style reference: an approved concept image from the repo guides the look
        rp = os.path.join(ROOT, ref)
        with open(rp, "rb") as fh:
            r = requests.post("https://api.openai.com/v1/images/edits", headers=H, timeout=900,
                              data={"model": "gpt-image-2", "prompt": full, "size": size, "quality": "high", "n": "1"},
                              files=[("image[]", (os.path.basename(rp), fh, "image/png"))])
    elif hero:
        paths = REFS if ref == "photos" or not os.path.exists(TURN) else [TURN] + REFS[:1]
        files = [("image[]", (os.path.basename(p), open(p, "rb"), "image/jpeg" if p.endswith(".jpg") else "image/png")) for p in paths]
        r = requests.post("https://api.openai.com/v1/images/edits", headers=H, timeout=900,
                          data={"model": "gpt-image-2", "prompt": full, "size": size, "quality": "high", "n": "1"},
                          files=files)
        for _, (_, fh, _) in files:
            fh.close()
    else:
        r = requests.post("https://api.openai.com/v1/images/generations", headers=H, timeout=900,
                          json={"model": "gpt-image-2", "prompt": full, "size": size, "quality": "high", "n": 1})
    if r.status_code != 200:
        return name, f"{r.status_code} {r.text[:300]}"
    with open(out, "wb") as f:
        f.write(base64.b64decode(r.json()["data"][0]["b64_json"]))
    return name, "ok"


if __name__ == "__main__":
    names = sys.argv[1:] or list(P)
    # The turnaround first: the other hero shots use it as their reference so Nabz looks the same everywhere.
    first = [n for n in names if n == "01_nabz_turnaround"]
    rest = [n for n in names if n != "01_nabz_turnaround"]
    for n in first:
        print(*run(n), flush=True)
    with cf.ThreadPoolExecutor(4) as ex:
        for n, st in ex.map(run, rest):
            print(n, st, flush=True)
