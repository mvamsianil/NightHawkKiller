# NightHawkKiller: Game Design Document

Version 3.1.0 · Approved 2026-12-24, updated 2026-12-25 · Developer: Vamsi Anil Modali

All numbers are starting values to be tuned in playtests. They live in data assets, not code.

## 1. Summary

A landscape, offline-capable 3D first-person shooter for Android. The player enters a maze, hunts ten ninjas, then escapes through an exit that opens only when all ten are down.

- **Player promise:** "I am the hunter, but they are hunting me too."
- **Session target:** 5–9 minutes per mission.
- **Audience:** 13+ recommended. Defeated ninjas dissolve into smoke and ash; no blood or gore.

**Pillars**

1. **Tension:** sound, shadow and sightlines matter more than raw reflexes.
2. **Fairness:** every threat is signalled before it hurts the player.
3. **Freshness:** no two missions share a maze, roster and placement.
4. **Respect:** no forced ads, no pay-to-win.

**Core loop:** choose mission and loadout → explore → detect → fight → scavenge → clear 10/10 → escape → earn coins → upgrade → next mission.

## 2. Changes to the original brief

| Issue in the brief | Risk | Design response |
|---|---|---|
| Must find all ten ninjas | Tedious search for the last one | Hunt Pressure (section 4) |
| Limited ammo and a mandatory kill count | Unwinnable missions | Melee, guaranteed ammo budget, emergency cache (section 7) |
| Always ten ninjas | Repetition | Fixed count, varied rosters, placement and modifiers (sections 5, 9) |
| Weapons both found and bought | Unclear ownership | Found weapons last one mission; bought weapons join the permanent loadout |
| No healing specified | Attrition feels unfair | Two medical kits per maze and partial regeneration (section 6) |
| "Checkpoint rules" undefined | Inconsistent respawns | Rules defined in section 6 |
| No tutorial specified | Early player loss | Guided first mission (section 9) |
| Interrupted sessions not covered | Lost progress on phone calls | Auto-pause and mission resume (section 6) |
| Ten themes | Largest art cost | Five built, more in updates (section 10) |
| Ad bonus coins | Economy inflation | One per mission, +50% of that mission's coins |

## 3. Controls

| Zone | Control | Notes |
|---|---|---|
| Left half | Floating joystick | Starts where the thumb lands; full deflection sprints |
| Right half | Drag to look | Separate hip and aim sensitivity |
| Right cluster | Fire, aim and zoom, reload, crouch and jump, silencer, switch gun, heal | Dragging from Fire also turns the camera |
| Top right | Pause, restart, exit | Restart and Exit ask first. Health, lives, level, difficulty and FPS stand beside them |

- Each finger is tracked independently: a touch belongs to the control it started on until lifted, which prevents accidental presses.
- Buttons can be moved, resized and faded. A left-handed preset is provided.
- Aim assist is slowdown plus slight magnetism, never through walls, and can be turned off.
- Gyroscope aiming is optional, and hidden when the device has no gyroscope.
- **Crouch and jump share a button.** One tap crouches or stands at once; a second tap within 0.32 s jumps. A jump rises 0.6 m, which is too low to climb cover (1.2 m) or see over a wall (3.2 m).
- Aiming zooms in by an amount that depends on the weapon. The sniper rifle has a full-screen scope.

| Movement | Speed | Noise radius |
|---|---|---|
| Crouch | 2.2 m/s | 2 m |
| Walk | 4.0 m/s | 7 m |
| Sprint | 5.5 m/s | 14 m |
| Unsuppressed shot | n/a | 30 m |
| Silenced shot | n/a | 5 m |

**Silencer:** fitted or removed at any time with one button. Shots are quieter and show no muzzle flash. One silenced hit defeats a Scout, Ambusher or Hunter that has not noticed the player; Elites are never caught off guard. It has no cost or drawback yet, so its balance needs a decision at the weapons milestone.

## 4. Mission rules

1. Spawn in a safe entrance area with no enemy within sight or 15 m path distance.
2. The counter reads `Ninjas eliminated: 0/10` and updates on every kill.
3. The exit is visible but sealed while any ninja lives. Approaching it shows how many remain.
4. At 10/10 the exit activates with a sound, a light beam and a compass marker.
5. Entering the active exit completes the mission.

### Hunt Pressure

Prevents the "where is the last ninja?" problem:

| Trigger | Effect |
|---|---|
| 3 left | A positional audio cue from the nearest ninja every 20 s |
| 2 left | The compass pulses towards the nearest ninja every 15 s |
| 1 left | The last ninja leaves its post and hunts the player |
| 90 s without contact, at any count | One patrol is redirected to the player's general area |

Expert delays the audio and compass cues but keeps the final hunt.

### Mission complete screen

Ninjas eliminated, time, accuracy, ammunition used, lives remaining, score breakdown, coins, rating (S/A/B/C), and an optional bonus-coin ad.

## 5. Enemies

| | Scout | Ambush | Hunter | Elite |
|---|---|---|---|---|
| Role | Patrols, raises alarms | Hides near corners and rooms | Tracks noise and last known position | Guards key locations |
| Health | 60 | 80 | 110 | 180 |
| Patrol / chase speed (m/s) | 2.5 / 5.0 | 0 / 4.2 | 2.2 / 4.6 | 2.0 / 4.4 |
| Vision range / angle | 22 m / 110° | 12 m / 140° | 18 m / 100° | 20 m / 120° |
| Attack | Shuriken, 8 | Dash strike, 30 | 3 shuriken × 8, or katana 20 | Combo 25, smoke step |
| Counterplay | Break line of sight | Listen for cloth and breath cue | Go quiet, relocate | Punish recovery after each combo |
| Kill score | 100 | 150 | 200 | 400 |
| Kill coins | 5 | 8 | 12 | 25 |

Sprinting (5.5 m/s) outruns every archetype, at the cost of noise.

**Fairness rules**

- No detection or attack through walls.
- Detection fills visibly before an alert, with an on-screen direction and a sound.
- Every melee attack has a wind-up of at least 0.45 s. Shuriken are visible, dodgeable projectiles.
- Only a limited number of ninjas attack at once (section 9).
- Off-screen attackers always play a warning sound first.

## 6. Health, lives and respawn

- 100 health. After 6 s without damage, health regenerates up to the next multiple of 25.
- Two medical kits lie in every maze, the second as far from the first as the maze allows. Walking over one puts it in the bag. The Heal button uses one at any time and restores 100%. A kit is never used up at full health.
- Three lives per mission.

**On death with lives remaining**

- Lose one life; short defeat animation.
- Respawn at whichever visited safe point is furthest by path from living ninjas.
- Kills, collected items and weapons are kept. If carrying fewer than 24 pistol rounds, top up to 24.
- Nearby ninjas return to Search.
- 3 s of protection, ending early if the player fires or attacks.

**On last death:** Game Over offers Restart or, once per mission, a rewarded ad for two lives. The continue resumes the same mission with kills intact. If no ad is available, the button says so and Restart stays available.

**Interruption:** the game auto-pauses on focus loss and saves a mission snapshot, so a closed app can resume the mission. Resuming never restores lives.

## 7. Weapons

| Weapon | Damage | Rate (rpm) | Magazine | Reload | Effective range | Ammo | Price |
|---|---|---|---|---|---|---|---|
| Beretta M9 | 25 | 300 | 15 | 1.4 s | 25 m | Light | Free |
| Uzi | 17 | 600 | 32 | 2.0 s | 18 m | Light | 1,200 |
| Pump shotgun | 9 pellets × 12 | 70 | 6 | 2.8 s | 8 m | Shells | 2,200 |
| AK-47 | 28 | 540 | 30 | 2.3 s | 40 m | Heavy | 4,500 |
| Sniper rifle | 130 | 45 | 5 | 3.0 s | 100 m | Precision | 6,500 |

- Headshots deal double damage (shotgun: 1.25×).
- Damage falls to 50% at twice the effective range.
- Melee deals 40 damage, needs no ammo, and defeats unaware Scouts, Ambushers and Hunters in one hit.
- Every mission starts with the M9. Three different weapons out of the other four lie in each maze, and the player keeps all they find until the mission ends.
- An ammunition box gives one magazine for every weapon carried. Only the M9 and the Uzi take the silencer.
- Reloading is interrupted by switching, sprinting or melee; ammo transfers only when the reload completes.
- Auto-reload on an empty magazine is a setting, on by default.
- Weapons in the world show their name and rounds within 6 m, and walking over one takes it.

### Ammo guarantee

Guaranteed rounds = total enemy health ÷ (25 pistol damage × 40% assumed accuracy) × difficulty factor.

| Difficulty | Enemy health | Factor | Pistol-equivalent rounds |
|---|---|---|---|
| Easy | 710 | 2.0 | 142 |
| Normal | 880 | 1.5 | 132 |
| Hard | 1,000 | 1.2 | 120 |
| Expert | 1,050 | 1.1 | 116 |

At least 60% is Light ammo, so the starting pistol always benefits. If the player runs completely dry, one emergency cache appears at a reachable point out of sight, at most every 60 s.

## 8. Scoring, coins and upgrades

### Score

| Component | Points |
|---|---|
| Kill | 100–400 by archetype, +50% for a headshot kill |
| Mission complete | 1,000 |
| Each life remaining | 250 |
| Accuracy | Up to 500 |
| Time | Up to 500 against the maze's par time |
| Ammo efficiency | Up to 250 |
| Damage taken | −1 per health point, capped at −200 |

The total is multiplied by difficulty: Easy 1.0, Normal 1.25, Hard 1.6, Expert 2.0. Wasting ammo loses the bonus rather than subtracting points. A failed mission keeps its kill score but earns no bonuses. Score never goes below zero.

Rating is the share of the mission's maximum score: S 85%, A 70%, B 55%, C below.

### Coins

Coins = (kill coins + 100 completion + up to 60 bonus) × difficulty. The bonus is accuracy 25, lives 20, time 15. A failed mission pays 50% of kill coins.

| Difficulty | Multiplier | Typical coins (30 bonus) |
|---|---|---|
| Easy | 0.8 | 157 |
| Normal | 1.0 | 223 |
| Hard | 1.3 | 316 |
| Expert | 1.6 | 400 |

### Upgrades

Six tracks, five levels each:

| Track | Per level |
|---|---|
| Damage | +5% |
| Magazine | +10% |
| Reload time | −6% |
| Spread | −8% |
| Recoil | −8% |
| Fire rate (pistol, SMG, assault rifle only) | +3% |

Base costs are 60, 120, 200, 320 and 500 (1,200 per track), multiplied by 1.0 for the pistol, 1.5 for the SMG and shotgun, and 2.2 for the assault rifle and sniper.

**Pacing check at 223 coins per mission**

| Goal | Coins | Missions |
|---|---|---|
| First SMG | 1,200 | about 6 |
| All weapons | 14,400 | about 65 |
| Assault rifle, plus it and the pistol fully upgraded | 27,540 | about 124 |
| Everything | 70,440 | about 316 |

The assault rifle also requires 10 completed missions and the sniper 20. Purchases need confirmation, and the shop shows current and next-level stats side by side.

## 9. Difficulty and progression

| | Easy | Normal | Hard | Expert |
|---|---|---|---|---|
| Scout / Ambush / Hunter / Elite | 6/3/1/0 | 4/3/2/1 | 3/3/2/2 | 2/3/3/2 |
| Maze grid | 10×10 | 12×12 | 14×14 | 16×16 |
| Simultaneous attackers | 1 | 2 | 3 | 3 |
| Time to full detection at mid range | 1.6 s | 1.1 s | 0.8 s | 0.6 s |
| Search coordination | None | Pairs | Squads | Squads and flanking |
| Hazards | None | Few | Some | Many |

Enemy health and speed are the same at every difficulty. Hard unlocks after 5 Normal clears, Expert after 10 Hard clears.

**Campaign:** 40 fixed levels at launch, ten per theme, introducing one new idea at a time. Level 7 is the same maze and the same ninjas every time, so retrying is fair. Levels 1–10 are Easy, 11–22 Normal, 23–32 Hard and 33–40 Expert, and no maze layout repeats. In the campaign the level sets the difficulty; choosing it freely belongs to Endless Hunt.
**Skipping:** a skipped level opens the next one but does not count as completed.
**Endless Hunt:** freshly generated missions, unlocked after mission 5.
**Mission modifiers:** fog, night, thunder that masks noise, paired patrols, low-ammo with bonus coins.
**Tutorial:** mission 1 teaches move, look, stealth, fire, reload and exit in context, on a fixed maze with ten Scouts. It is skippable and is the only mission that bypasses the roster table.

**Balancing targets**

| Metric | Easy | Normal | Hard | Expert |
|---|---|---|---|---|
| Completion without continue | 85% | 65% | 45% | 25% |
| Average lives lost | 0.5 | 1.2 | 1.8 | 2.3 |
| Median time | 5 min | 6.5 min | 8 min | 9 min |

## 10. Themes

The campaign goes round these five, so neighbouring levels never look alike.

| Theme | Built from | Light |
|---|---|---|
| Hedge garden | Tall hedges with loose sprigs and flowers, gravel, planters | Sunlight with shadows, blue sky |
| Grand villa | Plaster, parquet, windows with curtains, paintings, cabinets | Soft daylight through skylights |
| Steel factory | Corrugated walls, girders, pipes, control panels, steel crates | Hanging flood lights |
| Shopping mall | Shop fronts with lit windows, marble, plant boxes | LED panels |
| Night fortress | Brick, cobbles, timber | Moonlight and torches |

Later updates: temple, bamboo forest, snow fortress, desert ruins, cave, village and haunted forest. Hazards and landmarks are still to come.

## 11. Screens and HUD

**Flow:** Splash → Main Menu → Mission Selection → Difficulty → Loadout → Gameplay → Victory or Game Over.
**Home page (built):** Play or Resume, Missions, and a gear for Settings, with the version number beside the title. Behind them, four ninjas stand before a torii gate under a red moon, with drifting mist, embers and a hawk. Android's back button asks before leaving, so there is no Exit button. Still to come: Profile, Weapon Shop, Upgrades, Statistics and Achievements.
**Missions (built):** 40 cards with number, place, and a tick or a lock. The mission in progress is at the top with Resume and Start Over. Starting over, or choosing another mission while one is half played, asks first.
**Settings (built):** a list on the left and the chosen page on the right: Sounds & Vibration, Camera Speed, Aim Help & Sensitivity, Graphics, Game Info, Privacy, Developer Info, Feedback. Changes are saved at once. Opened from Pause, it returns to Pause.
**Camera Speed and Aim Sensitivity:** the first is for looking around, the second for aiming with zoom. A save from before 3.2.0 starts with both at the player's Camera Speed, so nothing feels different.
**Graphics:** Low (60% resolution, no shadows), Medium (80%, shadows; the original picture), High (100%, shadows, smooth edges).
**After a win:** "Mission complete" with the results, then the home page opens by itself after 12 seconds or at a tap.
**Overlays:** Pause, Rewarded Continue.
**Pause:** Continue, Retry, Skip, Settings, and Stop and Play Later. Android's back button always goes one step back: from the game to Pause, and from the main menu to a question before leaving.

**HUD:** map with the player, every living ninja, weapons, medical kits and the exit (top left), ninjas remaining (top centre), FPS, mission, difficulty, health and lives (top right, beside Pause, Restart and Exit), weapon with magazine/reserve (bottom right), reload ring at the crosshair, detection arcs.

**Style:** ink-black surfaces, warm paper text, a single vermilion accent, brush-stroke dividers. Touch targets are at least 48 dp, and layouts respect display cut-outs from 16:9 to 21:9.

**Accessibility:** subtitles for sound cues, colour-blind-safe indicators that also use shape, reduced camera shake, scalable HUD.

## 12. Audio

- Positional 3D audio for footsteps, attacks and detection, muffled by walls.
- Footsteps vary by surface and archetype, so experienced players can identify enemies by ear.
- Music follows tension: explore, suspicious, combat, final hunt.
- At least four variations for frequently repeated sounds.
- Every essential sound cue has a visual equivalent.

## 13. Monetization

- Two optional rewarded ads: the once-per-mission continue, and bonus coins after victory.
- No banners, no interstitials, and nothing during gameplay.
- **No in-app purchases at launch.** They bring purchase validation and support work before retention is proven. If added later, start with cosmetics or a supporter pack, never coins that buy power.

## 14. Achievements (initial set)

First Blood, Clean Sweep (S rating), Untouched (no damage), Ghost (five stealth kills in one mission), Sharpshooter (80% accuracy), One Life, Pistol Purist, Theme Master (one per theme), Shadow Legend (Expert clear), Hunter of 1,000.
