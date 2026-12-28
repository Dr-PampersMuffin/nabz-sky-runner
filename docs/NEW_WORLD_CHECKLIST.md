# New world checklist (Nabz Sky Runner)

Every new world must carry everything already built and fixed. Go through this list before pushing a world build.

## Wiring
- [ ] `Bootstrap`: world clamp includes the new index; unlock rule (opens after the previous world's boss)
- [ ] `Bootstrap`: statics reset per scene (Rider.SpeedBonus/FlightBonus/Glide/Swim/FlightAccel, Creatures.OnKilled, theme flags)
- [ ] `Bootstrap`: TrackMesh.Style, Creatures/Hazards theme, WorldMood flags
- [ ] `Bootstrap`: Sky, Build, Stage.Gaps (one per launch/gap), Milestones, StageLine, BossName
- [ ] `Bootstrap`: Boss.Create kind + WorldMood; Encounters (+ Gear, SpeedFX); music track
- [ ] `Bootstrap`: portal from the previous world (`World < N`), save stage name, results text ("ENTER WORLD N+1")
- [ ] `NabzMenu`: Open(n), worlds counter, world card subtitle, RESTART LEVEL works (nabz_last_world)
- [ ] `Boss`: Kind added to Title, Key (beaten flag), Build, music, defeat toast, colours, portal stone, model swap
- [ ] Every restart is a fresh stage: boss back, gear back, cloud walls back

## Systems that must work in every world
- [ ] Menus: main, pause (RESTART LEVEL), settings (comfort, FPS METER, upgrades), worlds, load/save
- [ ] Target confirmation (red/amber/locked), weapons, laser pods, gloves level
- [ ] Flying between rides (launch gaps, rings, Zuzu catch, miss judged at the landing start)
- [ ] Gauges: HUD, Mach gauge (SpeedFX), FPS meter + auto quality
- [ ] Gear pieces (wings, boost, gloves, heart), pods, pearls, star cores, drones
- [ ] Creatures and hazards themed for the world; boss weak points and phases
- [ ] Music for ride and boss (tools/audio/synth.py), sound effects
- [ ] Comfort: speed lines and vignette respect the comfort setting

## Tests before delivery
- [ ] Screenshots for every new landmark (`BuildScript.Capture`), clouds face the camera
- [ ] Autopilot playtest rides the new world start to boss (`AutopilotPlaytest`), 0 errors, 0 restarts
- [ ] All previous worlds still pass
